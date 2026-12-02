using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Glisse;

/// <summary>Walking the visual tree, which the framework leaves to the caller.</summary>
internal static class VisualTreeWalk
{
    /// <summary>
    /// Every descendant of <paramref name="root"/>, depth first, in the order
    /// they are laid out. Elements that are not in the tree yet are simply not
    /// there to find, so callers walk again after a template is applied.
    /// </summary>
    internal static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);

        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;

            foreach (var further in Descendants(child))
            {
                yield return further;
            }
        }
    }

    /// <summary>The nearest ancestor of the given kind, or null.</summary>
    internal static T? Ancestor<T>(DependencyObject node)
        where T : class
    {
        for (var parent = VisualTreeHelper.GetParent(node);
             parent is not null;
             parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is T found)
            {
                return found;
            }
        }

        return null;
    }
}
