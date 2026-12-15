using System.Windows;
using System.Windows.Controls;
using LunarisPDF.Helpers;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class FormFillerDialog : Window
{
    private readonly List<PdfFormFieldItem> _fields;
    private readonly List<Action> _commitActions = new();

    public bool ShouldSaveInPlace { get; private set; }
    public bool ShouldFlattenCopy { get; private set; }
    public IReadOnlyList<PdfFormFieldItem> UpdatedFields => _fields;

    public FormFillerDialog(List<PdfFormFieldItem> fields)
    {
        InitializeComponent();
        _fields = fields;
        SourceInitialized += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.CurrentTheme == Models.AppThemeMode.Dark);
        FieldCountText.Text = $"{_fields.Count} interactive field(s) detected \u2022 Safe offline filling (Ctrl+Z undo backup kept).";
        BuildFieldControls();
    }

    private void BuildFieldControls()
    {
        FieldsPanel.Children.Clear();
        _commitActions.Clear();

        foreach (var field in _fields)
        {
            var container = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var label = new TextBlock
            {
                Text = field.IsReadOnly ? $"{field.Name} (Read-only)" : field.Name,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 4)
            };
            container.Children.Add(label);

            if (field.Kind == FormFieldKind.CheckBox)
            {
                var cb = new System.Windows.Controls.CheckBox
                {
                    Content = "Checked",
                    IsChecked = field.BoolValue,
                    IsEnabled = !field.IsReadOnly
                };
                container.Children.Add(cb);
                _commitActions.Add(() => field.BoolValue = cb.IsChecked == true);
            }
            else
            {
                var tb = new System.Windows.Controls.TextBox
                {
                    Text = field.TextValue,
                    IsReadOnly = field.IsReadOnly,
                    Padding = new Thickness(8, 6, 8, 6)
                };
                container.Children.Add(tb);
                _commitActions.Add(() => field.TextValue = tb.Text);
            }

            FieldsPanel.Children.Add(container);
        }
    }

    private void CommitAll()
    {
        foreach (var act in _commitActions) act();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        CommitAll();
        ShouldSaveInPlace = true;
        DialogResult = true;
        Close();
    }

    private void FlattenSave_Click(object sender, RoutedEventArgs e)
    {
        CommitAll();
        ShouldFlattenCopy = true;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}
