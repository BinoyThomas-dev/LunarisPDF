using System.IO;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.AcroForms;
using PdfSharpCore.Pdf.IO;

namespace LunarisPDF.Services;

public enum FormFieldKind { Text, CheckBox, Choice }

public sealed class PdfFormFieldItem
{
    public string Name { get; init; } = string.Empty;
    public FormFieldKind Kind { get; init; } = FormFieldKind.Text;
    public string TextValue { get; set; } = string.Empty;
    public bool BoolValue { get; set; }
    public List<string> Options { get; init; } = new();
    public bool IsReadOnly { get; init; }
}

/// <summary>
/// Reads and fills interactive AcroForm PDF fields 100% locally without executing PDF JavaScript or XFA.
/// Supports atomic saving and read-only form flattening.
/// </summary>
public static class PdfFormService
{
    public static List<PdfFormFieldItem> ReadFields(string pdfPath)
    {
        var items = new List<PdfFormFieldItem>();
        try
        {
            if (string.IsNullOrWhiteSpace(pdfPath) || !File.Exists(pdfPath)) return items;
            using var doc = PdfReader.Open(pdfPath, PdfDocumentOpenMode.ReadOnly);
            if (doc.AcroForm == null || doc.AcroForm.Fields == null) return items;

            int fieldCount = doc.AcroForm.Fields.Count();
            for (int i = 0; i < fieldCount; i++)
            {
                var field = doc.AcroForm.Fields[i];
                if (field == null || string.IsNullOrWhiteSpace(field.Name)) continue;

                if (field is PdfCheckBoxField cb)
                {
                    items.Add(new PdfFormFieldItem
                    {
                        Name = cb.Name,
                        Kind = FormFieldKind.CheckBox,
                        BoolValue = cb.Checked,
                        IsReadOnly = cb.ReadOnly
                    });
                }
                else if (field is PdfComboBoxField combo)
                {
                    items.Add(new PdfFormFieldItem
                    {
                        Name = combo.Name,
                        Kind = FormFieldKind.Choice,
                        TextValue = combo.Value?.ToString()?.Trim('(', ')') ?? string.Empty,
                        IsReadOnly = combo.ReadOnly
                    });
                }
                else if (field is PdfTextField tf)
                {
                    items.Add(new PdfFormFieldItem
                    {
                        Name = tf.Name,
                        Kind = FormFieldKind.Text,
                        TextValue = tf.Text ?? string.Empty,
                        IsReadOnly = tf.ReadOnly
                    });
                }
            }
        }
        catch { }
        return items;
    }

    public static void SaveFilledForm(string inputPdfPath, string outputPdfPath, IEnumerable<PdfFormFieldItem> fields, bool flattenReadOnly)
    {
        var map = fields.ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase);
        using var doc = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.Modify);
        if (doc.AcroForm == null)
            throw new InvalidOperationException("This PDF does not contain fillable AcroForm fields.");

        if (doc.AcroForm.Elements.ContainsKey("/NeedAppearances"))
            doc.AcroForm.Elements["/NeedAppearances"] = new PdfBoolean(true);
        else
            doc.AcroForm.Elements.Add("/NeedAppearances", new PdfBoolean(true));

        int fieldCount = doc.AcroForm.Fields.Count();
        for (int i = 0; i < fieldCount; i++)
        {
            var field = doc.AcroForm.Fields[i];
            if (field == null || string.IsNullOrWhiteSpace(field.Name)) continue;
            if (!map.TryGetValue(field.Name, out var edited)) continue;

            if (!field.ReadOnly)
            {
                if (field is PdfCheckBoxField cb)
                    cb.Checked = edited.BoolValue;
                else if (field is PdfTextField tf)
                    tf.Text = edited.TextValue ?? string.Empty;
                else if (field is PdfComboBoxField combo)
                    combo.Value = new PdfString(edited.TextValue ?? string.Empty);
            }

            if (flattenReadOnly)
                field.ReadOnly = true;
        }

        string tmp = SecurityService.CreatePrivateTempPdfPath();
        try
        {
            doc.Save(tmp);
            SecurityService.AtomicReplaceFile(tmp, outputPdfPath);
        }
        finally
        {
            SecurityService.SafeDeleteFile(tmp);
        }
    }
}
