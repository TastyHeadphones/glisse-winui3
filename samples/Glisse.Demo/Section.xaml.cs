using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;

namespace Glisse.Demo;

/// <summary>One titled block of a demo page.</summary>
[ContentProperty(Name = nameof(Body))]
public sealed partial class Section : UserControl
{
    public Section()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(Section),
        new PropertyMetadata(string.Empty));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty NoteProperty = DependencyProperty.Register(
        nameof(Note),
        typeof(string),
        typeof(Section),
        new PropertyMetadata(string.Empty, OnNoteChanged));

    public string Note
    {
        get => (string)GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    public static readonly DependencyProperty BodyProperty = DependencyProperty.Register(
        nameof(Body),
        typeof(object),
        typeof(Section),
        new PropertyMetadata(null));

    public object? Body
    {
        get => GetValue(BodyProperty);
        set => SetValue(BodyProperty, value);
    }

    private static void OnNoteChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var section = (Section)sender;
        section.NoteText.Visibility = string.IsNullOrEmpty(section.Note)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }
}
