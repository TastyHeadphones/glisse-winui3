using System.Text.RegularExpressions;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Glisse.Demo.Shell;

internal enum CodeLanguage
{
    Xaml,
    CSharp,
}

/// <summary>
/// Colours a snippet of XAML or C#. It is a handful of patterns, not a parser:
/// enough to tell a tag from an attribute from a string, which is all a
/// snippet a dozen lines long needs to be readable.
/// </summary>
internal static partial class CodeHighlighter
{
    private const string Keywords =
        "var|new|private|public|internal|protected|static|readonly|void|return|if|else|foreach|for|in|is|not|null|"
        + "true|false|this|class|sealed|partial|using|namespace|switch|case|default|async|await|string|double|int|bool|object";

    [GeneratedRegex(
        @"(?<comment><!--[\s\S]*?-->)|(?<tag></?[\w:.]+|/?>)|(?<attribute>[\w:.]+)(?=\s*=)|(?<string>""[^""]*"")",
        RegexOptions.CultureInvariant)]
    private static partial Regex XamlPattern();

    [GeneratedRegex(
        @"(?<comment>//[^\n]*)|(?<string>\$?""(?:[^""\\\n]|\\.)*"")|(?<tag>\b(?:" + Keywords + @")\b)|(?<number>\b\d+(?:\.\d+)?[dfm]?\b)|(?<attribute>\b[A-Z]\w*(?=\s*[({<]|\s+\w+\s*[=;,)]))",
        RegexOptions.CultureInvariant)]
    private static partial Regex CSharpPattern();

    /// <summary>
    /// Takes the blank lines off both ends and the shared indent off every
    /// line, so a snippet written indented inside a method prints flush left.
    /// </summary>
    internal static string Tidy(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return string.Empty;
        }

        var lines = code.Replace("\r\n", "\n").Split('\n').ToList();

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[0]))
        {
            lines.RemoveAt(0);
        }

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
        {
            lines.RemoveAt(lines.Count - 1);
        }

        var indent = lines
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Length - line.TrimStart(' ').Length)
            .DefaultIfEmpty(0)
            .Min();

        return string.Join(
            "\n",
            lines.Select(line => line.Length >= indent ? line[indent..] : line.TrimStart(' ')));
    }

    internal static void Render(TextBlock target, string code, CodeLanguage language, bool dark)
    {
        target.Inlines.Clear();

        if (string.IsNullOrEmpty(code))
        {
            return;
        }

        var pattern = language == CodeLanguage.Xaml ? XamlPattern() : CSharpPattern();
        var palette = dark ? Palette.Dark : Palette.Light;
        var at = 0;

        foreach (Match match in pattern.Matches(code))
        {
            if (match.Index > at)
            {
                target.Inlines.Add(new Run { Text = code[at..match.Index] });
            }

            var colour =
                match.Groups["comment"].Success ? palette.Comment :
                match.Groups["string"].Success ? palette.String :
                match.Groups["tag"].Success ? palette.Tag :
                match.Groups["number"].Success ? palette.Number :
                palette.Attribute;

            target.Inlines.Add(new Run
            {
                Text = match.Value,
                Foreground = new SolidColorBrush(colour),
            });

            at = match.Index + match.Length;
        }

        if (at < code.Length)
        {
            target.Inlines.Add(new Run { Text = code[at..] });
        }
    }

    /// <summary>The colours Xcode ships with, near enough: this is a gallery of Apple's material.</summary>
    private sealed record Palette(Color Comment, Color String, Color Tag, Color Attribute, Color Number)
    {
        internal static readonly Palette Light = new(
            Comment: Color.FromArgb(255, 0x5D, 0x6C, 0x79),
            String: Color.FromArgb(255, 0xC4, 0x1A, 0x16),
            Tag: Color.FromArgb(255, 0x9B, 0x23, 0x93),
            Attribute: Color.FromArgb(255, 0x1C, 0x46, 0x4A),
            Number: Color.FromArgb(255, 0x1C, 0x00, 0xCF));

        internal static readonly Palette Dark = new(
            Comment: Color.FromArgb(255, 0x7F, 0x8C, 0x98),
            String: Color.FromArgb(255, 0xFC, 0x6A, 0x5D),
            Tag: Color.FromArgb(255, 0xFC, 0x5F, 0xA3),
            Attribute: Color.FromArgb(255, 0x67, 0xB7, 0xA4),
            Number: Color.FromArgb(255, 0xD0, 0xBF, 0x69));
    }
}
