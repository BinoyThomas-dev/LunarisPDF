using System;
using System.Collections.Generic;
using System.Linq;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;

namespace LunarisPDF.Services;

public enum DesignerFieldType
{
    TextBox,
    MultilineText,
    CheckBox,
    ComboBox,
    SignatureBox
}

public sealed class DesignedFormField
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "field_1";
    public DesignerFieldType FieldType { get; set; } = DesignerFieldType.TextBox;
    public int PageIndexZeroBased { get; set; }
    public double NormX { get; set; }
    public double NormY { get; set; }
    public double NormWidth { get; set; } = 0.25;
    public double NormHeight { get; set; } = 0.045;
    public string DefaultValue { get; set; } = "";
    public string Tooltip { get; set; } = "";
    public string OptionsCsv { get; set; } = "Option 1, Option 2, Option 3";
    public double FontSize { get; set; } = 10;
    public bool Required { get; set; }

    public string SummaryLine => $"P{PageIndexZeroBased + 1} | {Name} ({FieldType})";
}

public sealed class PdfFormDesignerService
{
    public void SaveDesignedFields(
        string inputPdfPath,
        string outputPdfPath,
        IReadOnlyList<DesignedFormField> fields)
    {
        if (fields.Count == 0)
            throw new InvalidOperationException("Add at least one form field before saving.");

        using var doc = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.Modify);
        if (doc.PageCount == 0)
            throw new InvalidOperationException("PDF has no pages.");

        var catalog = doc.Internals.Catalog;
        var acroForm = catalog.Elements.GetDictionary("/AcroForm");
        if (acroForm == null)
        {
            acroForm = new PdfDictionary(doc);
            doc.Internals.AddObject(acroForm);
            catalog.Elements["/AcroForm"] = acroForm.Reference!;
        }

        acroForm.Elements["/NeedAppearances"] = new PdfBoolean(true);
        acroForm.Elements["/DA"] = new PdfString("/Helv 10 Tf 0 g");

        // Ensure default font resources (/DR /Font /Helv and /ZaDb)
        EnsureDefaultFontResources(doc, acroForm);

        var acroFields = acroForm.Elements.GetArray("/Fields");
        if (acroFields == null)
        {
            acroFields = new PdfArray(doc);
            acroForm.Elements["/Fields"] = acroFields;
        }

        // Track unique field names so widgets do not collide
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var field in fields)
        {
            if (field.PageIndexZeroBased < 0 || field.PageIndexZeroBased >= doc.PageCount)
                continue;

            var page = doc.Pages[field.PageIndexZeroBased];
            double pw = page.Width.Point;
            double ph = page.Height.Point;

            double llx = Math.Clamp(field.NormX, 0.0, 0.98) * pw;
            double urx = Math.Clamp(field.NormX + Math.Max(0.015, field.NormWidth), 0.02, 1.0) * pw;
            // PDF origin is bottom-left; canvas origin is top-left
            double ury = (1.0 - Math.Clamp(field.NormY, 0.0, 0.98)) * ph;
            double lly = (1.0 - Math.Clamp(field.NormY + Math.Max(0.015, field.NormHeight), 0.02, 1.0)) * ph;

            if (urx <= llx + 4) urx = llx + 24;
            if (ury <= lly + 4) lly = Math.Max(0, ury - 16);

            string uniqueName = MakeUniqueName(string.IsNullOrWhiteSpace(field.Name) ? "field" : field.Name.Trim(), usedNames);

            var widget = new PdfDictionary(doc);
            widget.Elements["/Type"] = new PdfName("/Annot");
            widget.Elements["/Subtype"] = new PdfName("/Widget");
            widget.Elements["/T"] = new PdfString(uniqueName);
            if (!string.IsNullOrWhiteSpace(field.Tooltip))
                widget.Elements["/TU"] = new PdfString(field.Tooltip.Trim());

            widget.Elements["/F"] = new PdfInteger(4); // Printable

            var rect = new PdfArray(doc);
            rect.Elements.Add(new PdfReal(Math.Round(llx, 2)));
            rect.Elements.Add(new PdfReal(Math.Round(lly, 2)));
            rect.Elements.Add(new PdfReal(Math.Round(urx, 2)));
            rect.Elements.Add(new PdfReal(Math.Round(ury, 2)));
            widget.Elements["/Rect"] = rect;

            if (page.Reference != null)
                widget.Elements["/P"] = page.Reference;

            // Subtle sapphire border & soft tint background (/MK)
            var mk = new PdfDictionary(doc);
            var bc = new PdfArray(doc);
            bc.Elements.Add(new PdfReal(0.15));
            bc.Elements.Add(new PdfReal(0.39));
            bc.Elements.Add(new PdfReal(0.92));
            mk.Elements["/BC"] = bc;

            var bg = new PdfArray(doc);
            bg.Elements.Add(new PdfReal(0.95));
            bg.Elements.Add(new PdfReal(0.97));
            bg.Elements.Add(new PdfReal(1.0));
            mk.Elements["/BG"] = bg;

            if (field.FieldType == DesignerFieldType.CheckBox)
                mk.Elements["/CA"] = new PdfString("4"); // ZapfDingbats checkmark
            widget.Elements["/MK"] = mk;

            var bs = new PdfDictionary(doc);
            bs.Elements["/W"] = new PdfInteger(1);
            bs.Elements["/S"] = new PdfName("/S");
            widget.Elements["/BS"] = bs;

            int ff = field.Required ? 2 : 0; // Bit 2 = Required
            double fontSz = Math.Clamp(field.FontSize, 6, 36);

            switch (field.FieldType)
            {
                case DesignerFieldType.TextBox:
                    widget.Elements["/FT"] = new PdfName("/Tx");
                    widget.Elements["/DA"] = new PdfString($"/Helv {fontSz:0.#} Tf 0 g");
                    if (!string.IsNullOrEmpty(field.DefaultValue))
                    {
                        widget.Elements["/V"] = new PdfString(field.DefaultValue);
                        widget.Elements["/DV"] = new PdfString(field.DefaultValue);
                    }
                    break;

                case DesignerFieldType.MultilineText:
                    ff |= 4096; // Bit 13 = Multiline
                    widget.Elements["/FT"] = new PdfName("/Tx");
                    widget.Elements["/DA"] = new PdfString($"/Helv {fontSz:0.#} Tf 0 g");
                    if (!string.IsNullOrEmpty(field.DefaultValue))
                    {
                        widget.Elements["/V"] = new PdfString(field.DefaultValue);
                        widget.Elements["/DV"] = new PdfString(field.DefaultValue);
                    }
                    break;

                case DesignerFieldType.CheckBox:
                    widget.Elements["/FT"] = new PdfName("/Btn");
                    bool isChecked = field.DefaultValue.Equals("true", StringComparison.OrdinalIgnoreCase)
                                     || field.DefaultValue.Equals("yes", StringComparison.OrdinalIgnoreCase)
                                     || field.DefaultValue == "1";
                    widget.Elements["/V"] = new PdfName(isChecked ? "/Yes" : "/Off");
                    widget.Elements["/AS"] = new PdfName(isChecked ? "/Yes" : "/Off");
                    break;

                case DesignerFieldType.ComboBox:
                    ff |= 131072; // Bit 18 = Combo
                    widget.Elements["/FT"] = new PdfName("/Ch");
                    widget.Elements["/DA"] = new PdfString($"/Helv {fontSz:0.#} Tf 0 g");
                    var opts = (field.OptionsCsv ?? "")
                        .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(o => o.Trim())
                        .Where(o => o.Length > 0)
                        .ToList();
                    if (opts.Count == 0) opts.Add("Option 1");
                    var optArr = new PdfArray(doc);
                    foreach (var opt in opts)
                        optArr.Elements.Add(new PdfString(opt));
                    widget.Elements["/Opt"] = optArr;
                    string defOpt = !string.IsNullOrWhiteSpace(field.DefaultValue) ? field.DefaultValue.Trim() : opts[0];
                    widget.Elements["/V"] = new PdfString(defOpt);
                    widget.Elements["/DV"] = new PdfString(defOpt);
                    break;

                case DesignerFieldType.SignatureBox:
                    widget.Elements["/FT"] = new PdfName("/Sig");
                    widget.Elements["/DA"] = new PdfString("/Helv 9 Tf 0 g");
                    break;
            }

            if (ff != 0)
                widget.Elements["/Ff"] = new PdfInteger(ff);

            doc.Internals.AddObject(widget);

            var annots = page.Elements.GetArray("/Annots");
            if (annots == null)
            {
                annots = new PdfArray(doc);
                page.Elements["/Annots"] = annots;
            }
            annots.Elements.Add(widget.Reference!);
            acroFields.Elements.Add(widget.Reference!);
        }

        doc.Save(outputPdfPath);
    }

    private static void EnsureDefaultFontResources(PdfDocument doc, PdfDictionary acroForm)
    {
        var dr = acroForm.Elements.GetDictionary("/DR");
        if (dr == null)
        {
            dr = new PdfDictionary(doc);
            acroForm.Elements["/DR"] = dr;
        }
        var fonts = dr.Elements.GetDictionary("/Font");
        if (fonts == null)
        {
            fonts = new PdfDictionary(doc);
            dr.Elements["/Font"] = fonts;
        }
        if (!fonts.Elements.ContainsKey("/Helv"))
        {
            var helv = new PdfDictionary(doc);
            helv.Elements["/Type"] = new PdfName("/Font");
            helv.Elements["/Subtype"] = new PdfName("/Type1");
            helv.Elements["/BaseFont"] = new PdfName("/Helvetica");
            helv.Elements["/Encoding"] = new PdfName("/WinAnsiEncoding");
            doc.Internals.AddObject(helv);
            fonts.Elements["/Helv"] = helv.Reference!;
        }
        if (!fonts.Elements.ContainsKey("/ZaDb"))
        {
            var zadb = new PdfDictionary(doc);
            zadb.Elements["/Type"] = new PdfName("/Font");
            zadb.Elements["/Subtype"] = new PdfName("/Type1");
            zadb.Elements["/BaseFont"] = new PdfName("/ZapfDingbats");
            doc.Internals.AddObject(zadb);
            fonts.Elements["/ZaDb"] = zadb.Reference!;
        }
    }

    private static string MakeUniqueName(string baseName, HashSet<string> used)
    {
        string clean = new string(baseName.Where(c => char.IsLetterOrDigit(c) || c is '_' or '-' or ' ').ToArray()).Trim();
        if (string.IsNullOrEmpty(clean)) clean = "field";
        string candidate = clean;
        int suffix = 2;
        while (!used.Add(candidate))
        {
            candidate = $"{clean}_{suffix++}";
        }
        return candidate;
    }
}
