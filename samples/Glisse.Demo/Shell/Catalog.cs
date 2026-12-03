using Glisse.Controls;
using Glisse.Demo.Pages;
using Microsoft.UI.Xaml;

namespace Glisse.Demo.Shell;

/// <summary>What a page may ask of the window it is shown in.</summary>
public interface IShell
{
    /// <summary>Goes to a page by its id: a control's, "home" or "settings".</summary>
    void Navigate(string id);

    /// <summary>The window's own sidebar layout, for the page that demonstrates it.</summary>
    SidebarProvider Layout { get; }

    /// <summary>The window's own sidebar.</summary>
    Sidebar Navigation { get; }
}

/// <summary>One entry in the gallery: a control and the page that shows it.</summary>
internal sealed record ControlInfo(
    string Id,
    string Title,
    string Glyph,
    string Category,
    string Summary,
    string Api,
    string Source,
    Func<IShell, UIElement> Create);

/// <summary>
/// Everything the gallery shows, in one list. The sidebar, the home page's
/// tiles, search and navigation are all read from it, so adding a control to
/// the gallery is adding one line here and one page.
/// </summary>
internal static class Catalog
{
    internal const string Home = "home";
    internal const string Settings = "settings";

    internal const string Repository = "https://github.com/TastyHeadphones/glisse-winui3";
    internal const string Original = "https://github.com/0kzh/glisse";

    internal static readonly IReadOnlyList<ControlInfo> All =
    [
        new("glass", "Glass", "", "Material",
            "The surface everything else is made of: frosted, tinted, rim-lit, and able to magnify what is behind it.",
            "Glisse.Controls.Glass", "Controls/Glass.cs", _ => new GlassPage()),

        new("button", "Button", "", "Basic input",
            "A capsule of glass, or of the accent colour, that stretches under a press and springs back.",
            "Glisse.Controls.Button", "Controls/Button.cs", _ => new ButtonPage()),
        new("checkbox", "Checkbox", "", "Basic input",
            "On, off, or neither. For a choice that stands on its own.",
            "Glisse.Controls.Checkbox", "Controls/Checkbox.cs", _ => new CheckboxPage()),
        new("radio-group", "RadioGroup", "", "Basic input",
            "One choice out of a few, all of them visible at once.",
            "Glisse.Controls.RadioGroup", "Controls/RadioGroup.cs", _ => new RadioGroupPage()),
        new("switch", "Switch", "", "Basic input",
            "A setting that takes effect the moment it is flipped.",
            "Glisse.Controls.Switch", "Controls/Switch.cs", _ => new SwitchPage()),
        new("slider", "Slider", "", "Basic input",
            "A value picked from a range by dragging a knob along a rail.",
            "Glisse.Controls.Slider", "Controls/Slider.cs", _ => new SliderPage()),
        new("stepper", "Stepper", "", "Basic input",
            "A number nudged up or down one step at a time.",
            "Glisse.Controls.Stepper", "Controls/Stepper.cs", _ => new StepperPage()),
        new("segmented-control", "SegmentedControl", "", "Basic input",
            "A few views or modes, with a thumb that slides to the one chosen.",
            "Glisse.Controls.SegmentedControl", "Controls/SegmentedControl.cs", _ => new SegmentedControlPage()),

        new("input", "Input", "", "Text",
            "A line of text, with room for an icon in front and a control behind.",
            "Glisse.Controls.Input", "Controls/Input.cs", _ => new InputPage()),
        new("search-field", "SearchField", "", "Text",
            "An input that arrives with its magnifier and its clear button.",
            "Glisse.Controls.SearchField", "Controls/Input.cs", _ => new SearchFieldPage()),
        new("combobox", "Combobox", "", "Text",
            "Type to narrow a list, then pick from what is left.",
            "Glisse.Controls.Combobox", "Controls/Combobox.cs", _ => new ComboboxPage()),
        new("select", "Select", "", "Text",
            "One value from a list that opens out of the control.",
            "Glisse.Controls.Select", "Controls/Select.cs", _ => new SelectPage()),

        new("sidebar", "Sidebar", "", "Navigation",
            "A floating panel of navigation that folds to a rail of icons, or away entirely.",
            "Glisse.Controls.Sidebar", "Controls/Sidebar.cs", shell => new SidebarPage(shell)),
        new("tab-bar", "TabBar", "", "Navigation",
            "The handful of places an app has, each an icon over a label.",
            "Glisse.Controls.TabBar", "Controls/TabBar.cs", _ => new TabBarPage()),
        new("toolbar", "Toolbar", "", "Navigation",
            "Actions in floating clusters of glass, with a title beside them.",
            "Glisse.Controls.Toolbar", "Controls/Toolbar.cs", _ => new ToolbarPage()),

        new("menu", "Menu", "", "Menus",
            "A card of actions that unfolds out of the button that opened it.",
            "Glisse.Controls.Menu", "Controls/Menu.cs", _ => new MenuPage()),

        new("dialog", "Dialog", "", "Dialogs and sheets",
            "A question that has to be answered before anything else happens.",
            "Glisse.Controls.Dialog", "Controls/Dialog.cs", _ => new DialogPage()),
        new("modal", "Modal", "", "Dialogs and sheets",
            "A task in a window of its own, with a header, a body that scrolls and a footer.",
            "Glisse.Controls.Modal", "Controls/Modal.cs", _ => new ModalPage()),
        new("sheet", "Sheet", "", "Dialogs and sheets",
            "A panel that rises from the bottom edge and rests at the heights you give it.",
            "Glisse.Controls.Sheet", "Controls/Sheet.cs", _ => new SheetPage()),

        new("progress", "Progress", "", "Status",
            "How far along something is, or simply that it is under way.",
            "Glisse.Controls.Progress", "Controls/Progress.cs", _ => new ProgressPage()),
        new("spinner", "Spinner", "", "Status",
            "Twelve spokes going round: something is happening, and there is no telling how long it will take.",
            "Glisse.Controls.Spinner", "Controls/Spinner.cs", _ => new SpinnerPage()),

        new("scroll-area", "ScrollArea", "", "Scrolling",
            "A scrolling region whose content dissolves under a bar instead of sliding beneath a hard edge.",
            "Glisse.Controls.ScrollArea", "Controls/ScrollArea.cs", _ => new ScrollAreaPage()),

        new("theming", "Theming", "", "Fundamentals",
            "Every colour, radius and measure is a token. Change one for the whole app, or for one corner of it.",
            "Glisse/Themes/Tokens.xaml", "Themes/Tokens.xaml", _ => new ThemingPage()),
        new("accessibility", "Accessibility", "", "Fundamentals",
            "What the library does when the system asks for less transparency, less motion or more contrast.",
            "Glisse.SystemPreferences", "Material/SystemPreferences.cs", _ => new AccessibilityPage()),
    ];

    /// <summary>The categories, in the order they are first listed.</summary>
    internal static IEnumerable<IGrouping<string, ControlInfo>> ByCategory => All.GroupBy(info => info.Category);

    internal static ControlInfo? Find(string? id)
    {
        return All.FirstOrDefault(info => string.Equals(info.Id, id, StringComparison.OrdinalIgnoreCase));
    }
}
