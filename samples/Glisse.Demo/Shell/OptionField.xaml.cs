using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;

namespace Glisse.Demo.Shell;

/// <summary>A labelled option in an example's options pane.</summary>
[ContentProperty(Name = nameof(Field))]
public sealed partial class OptionField : UserControl
{
    public OptionField()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(OptionField),
        new PropertyMetadata(string.Empty, (sender, args) => ((OptionField)sender).LabelText.Text = (string)args.NewValue));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public static readonly DependencyProperty FieldProperty = DependencyProperty.Register(
        nameof(Field),
        typeof(object),
        typeof(OptionField),
        new PropertyMetadata(null, (sender, args) => ((OptionField)sender).FieldHost.Content = args.NewValue));

    public object? Field
    {
        get => GetValue(FieldProperty);
        set => SetValue(FieldProperty, value);
    }
}
