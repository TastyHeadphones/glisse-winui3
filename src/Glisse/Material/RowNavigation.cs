using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.System;

namespace Glisse;

/// <summary>
/// Moves the keyboard through the rows of a card that has opened over the page.
/// </summary>
/// <remarks>
/// A menu and a list of options are driven the same way: the arrows step from
/// row to row and wrap at the ends, Home and End jump to them, and a row that
/// is disabled is stepped over. It is written once so the two cannot drift.
/// </remarks>
internal static class RowNavigation
{
    /// <summary>The rows a key can land on, in order.</summary>
    internal static List<Control> Rows(Panel? panel)
    {
        return panel is null
            ? new List<Control>()
            : panel.Children
                .OfType<Control>()
                .Where(row => row.IsEnabled && row.Visibility == Visibility.Visible)
                .ToList();
    }

    /// <summary>
    /// Where <paramref name="key"/> leads from <paramref name="current"/>, or
    /// -1 when the key is not one that moves between rows.
    /// </summary>
    /// <param name="current">The row the keyboard is on, or -1 for none.</param>
    /// <param name="count">How many rows there are.</param>
    /// <param name="key">The key that was pressed.</param>
    internal static int Step(int current, int count, VirtualKey key)
    {
        if (count == 0)
        {
            return -1;
        }

        return key switch
        {
            VirtualKey.Down => current < 0 ? 0 : (current + 1) % count,
            VirtualKey.Up => current < 0 ? count - 1 : (current - 1 + count) % count,
            VirtualKey.Home => 0,
            VirtualKey.End => count - 1,
            _ => -1,
        };
    }

    /// <summary>
    /// Moves keyboard focus between the rows. True when the key was taken.
    /// </summary>
    internal static bool MoveFocus(Panel? panel, VirtualKey key)
    {
        var rows = Rows(panel);
        var current = rows.FindIndex(row => row.FocusState != FocusState.Unfocused);
        var next = Step(current, rows.Count, key);

        if (next < 0)
        {
            return false;
        }

        rows[next].Focus(FocusState.Keyboard);
        rows[next].StartBringIntoView();
        return true;
    }
}
