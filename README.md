# Glisse for WinUI 3

A WinUI 3 port of [Glisse](https://github.com/0kzh/glisse), Kelvin Zhang's
faithful implementation of Apple's Liquid Glass for the web.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/home-dark.png">
  <img src="docs/images/home-light.png" alt="The Glisse Gallery demo app. A sidebar lists every control; the home page opens on a colourful banner carrying a segmented control, a search field, a switch, a slider and buttons, all made of glass.">
</picture>

The glass here is real. Every surface samples the live pixels behind it through
a composition backdrop brush and a Win2D effect graph — blur, saturation, tint —
and a lens genuinely magnifies what it sits over. Presses stretch and frost,
thumbs spring, sheets are thrown and settle. The web library's CSS custom
properties are carried across one for one as XAML resources, so a token changed
in one place re-tints, re-frosts or re-shapes the whole set.

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/glass.png" alt="The Glass page in the light theme: a frosted pane over a colourful picture, with options for variant, blur, corner radius and tint beside it.">
      <br><b>Glass</b> — frosted, tinted and lit along its rim, by whatever is behind it.
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/modal.png" alt="A modal in the dark theme: a New event form with a text field, a select, a segmented control, a stepper, a checkbox and two buttons.">
      <br><b>Modal</b> — a whole form of glass controls, floating over the page.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/menu.png" alt="A menu in the dark theme: a card of actions - Rename, Duplicate, Move to, Delete - opened out of a round button.">
      <br><b>Menu</b> — a card that unfolds out of the button that opened it.
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/dialog.png" alt="A dialog in the light theme asking Delete this project, with Cancel and a red Delete button.">
      <br><b>Dialog</b> — a question that waits for its answer.
    </td>
  </tr>
</table>

The pictures are of the demo app in this repository, in its light and dark
themes. [Run it yourself](#the-demo) to see what they cannot show: the presses,
the springs and the sheets.

```xml
xmlns:glisse="using:Glisse.Controls"

<glisse:Glass Variant="Regular" Padding="16" IsInteractive="True">
    <TextBlock Text="Press and drag me" />
</glisse:Glass>

<glisse:Button Size="Large">Continue</glisse:Button>
<glisse:Switch IsOn="True" />
<glisse:Slider Value="0.4" />
```

## Getting started

```xml
<!-- App.xaml -->
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <XamlControlsResources xmlns="using:Microsoft.UI.Xaml.Controls" />
            <ResourceDictionary Source="ms-appx:///Glisse/Themes/Tokens.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

Merging `Tokens.xaml` is what gives your own markup access to the brushes and
sizes (`GlisseForegroundBrush`, `GlisseControlHeightMedium`, and the rest). The
control styles themselves come from `Themes/Generic.xaml` and need no merging.

Glass has to have something to refract. A window with a flat fill shows almost
nothing; give it a gradient, an image, or content that scrolls underneath.

Glass takes the theme of the element it is in, not the app's. Over a dark
picture in a light app, set `RequestedTheme="Dark"` on the container and
everything inside it — tints, labels, the cards its menus open — follows.

## The controls

**Material** — `Glass`, `GlassLayer` for the material on its own, and
`GlassShadow` for the shadow a floating surface casts. Glass is see-through,
so a shadow drawn behind it would be sampled by the material and grey its
middle; `GlassShadow` paints only the part that falls outside the surface's
outline, as a CSS `box-shadow` does. Put it first among the children of the
element that moves, and never inside a panel that has a `CornerRadius` — such
a panel clips to its own outline, which is exactly where a shadow is not.

**Buttons and input** — `Button`, `Switch`, `Checkbox`, `SegmentedControl`,
`RadioGroup` / `RadioOption`, `Slider`, `Stepper`, `Input`, `SearchField`,
`Select` / `ListRow`, `Combobox`. A `SegmentedControl` left to its own size
makes every segment as wide as its widest label; stretched, it shares the
width it is given equally between them.

**Navigation and feedback** — `TabBar` / `TabButton`, `Progress`, `Spinner`,
`Menu` / `ContextMenu` / `MenuRow`, `Toolbar` with `ToolbarTitle`,
`ToolbarGroup`, `ToolbarItem` and `ToolbarSpacer`, `ScrollArea`.

**Overlays** — `Dialog`, `Modal`, `Sheet`. Each roots itself in a `Popup`
declared inside its own template, so you can write one inline in a page and it
still covers the whole window, wherever in the page it was declared.

Everything that pops up — overlays, menus, the lists of a `Select` and a
`Combobox` — stays inside the window. A popup allowed past the window's edge
is given a window of its own, and glass in a window of its own has nothing
behind it to sample. Cards flip above their trigger and clamp to the window
instead.

**Sidebar** — `SidebarProvider`, `Sidebar`, `SidebarInset`, `SidebarTrigger`,
`SidebarHeader` / `SidebarContent` / `SidebarFooter`, `SidebarSeparator`,
`SidebarGroup`, `SidebarMenu` / `SidebarMenuItem` / `SidebarMenuButton` /
`SidebarMenuAction` / `SidebarMenuBadge`, and the `SidebarMenuSub` family.
Ctrl+B toggles it; below the breakpoint it becomes an overlay.

## Tokens

The resources in `Themes/Tokens.xaml` mirror the web library's `--lg-*`
custom properties, with light, dark and high-contrast dictionaries. Colours are
declared twice, once as a `Color` for the composition layer to sample and once
as a `SolidColorBrush` for XAML, because the two cannot share a value.

Whatever a control resolves in code it resolves against the theme it is
actually drawn in, and resolves again when that theme changes — so switching
between light and dark at run time, or nesting a dark region inside a light
page, needs nothing from you.

Override one in your own resources and everything downstream follows:

```xml
<Application.Resources>
    <x:Double x:Key="GlisseBlur">30</x:Double>
    <CornerRadius x:Key="GlisseControlCornerRadius">12</CornerRadius>
</Application.Resources>
```

## Magnification

`Zoom` on a `Glass` or a `GlassLayer` is real magnification, not gloss. It needs
one thing from you: something to magnify.

```xml
<Grid xmlns:material="using:Glisse">
    <local:Scenery material:GlassBackdrop.IsSource="True" />
    <glisse:Glass Width="130" Height="130" Variant="Clear" Zoom="1.6" />
</Grid>
```

The compositor refuses to transform a backdrop brush — it is sampled against
the screen's own pixels and cannot be scaled — so a lens instead captures the
marked element through a `CompositionVisualSurface` and stretches the slice it
sits over. The web library needs the same thing for the same reason: CSS
`backdrop-filter` cannot magnify either, which is why Glisse asks for an element
marked `data-glisse-backdrop`. `GlassBackdrop.IsSource` is that attribute in
WinUI spelling. Mark the scenery, never an ancestor of the glass. Without a
marked element the glass still frosts; it simply does not lens.

## Accessibility

The library reads the system's own settings and answers them, the way the web
library answers `prefers-reduced-transparency`, `prefers-reduced-motion` and
`prefers-contrast`. With transparency off, every surface falls back to an
opaque fill of its own tint; with animations off, everything moves straight to
its final state; under high contrast the glass is opaque and the rim is a
definite edge. Every control reports a role and a value, and nothing needs a
pointer — arrows move within a segmented control, a radio group, a tab bar, a
select and the sidebar; Escape closes any overlay that says it can be
dismissed.

**Focus.** Keyboard focus is drawn as the web library draws it: one ring,
`GlisseRingBrush` (`--lg-ring`), two pixels wide and two clear of the control,
following its corners. Rows in a sidebar draw it inside their own edge.

**Popped-up cards.** A `Select` or a `Menu` takes the keyboard when it opens:
Up and Down step through the rows and wrap, Home and End jump, Enter chooses,
Escape closes and gives focus back to what opened it. A `Combobox` works the
other way round — focus never leaves the field, so typing goes on narrowing
the list while Up and Down move a highlight through it and Enter takes the
highlighted row.

**Automation.** `Button` and the button-like parts — toolbar buttons, menu
rows, the sidebar's trigger and actions — sit on the platform's own button
peer, so a screen reader announces and presses them with no pattern of ours in
between. Segments, tabs, list rows, radio options and sidebar rows also report
whether they are selected. A sidebar scrolls its own list to the current row
when the selection is made somewhere else.

## The demo

`samples/Glisse.Demo` is laid out the way the WinUI 3 Gallery is, and built
from the library it shows: the navigation is a `Sidebar`, and the title bar
holds a `SidebarTrigger`, a back button, a `Combobox` that searches every page
and a light/dark switch.

- **Home** — a tile per control, grouped as the sidebar is: Material, Basic
  input, Text, Navigation, Menus, Dialogs and sheets, Status, Scrolling,
  Fundamentals.
- **A page per control** — a column of examples. Each one is the control live
  on a stage, the options that change it beside it, and the XAML and C# that
  made it underneath, highlighted and copyable.
- **Stages** — every example sits over scenery with enough colour and edges in
  it to show what the material is doing. The swatches in a stage's corner
  change that stage; Settings changes the default. The scenes are Aurora, Dusk,
  Lagoon, Meadow (a light one) and Plain (which follows the app's theme).
- **Settings** — theme and default backdrop.

It takes a few arguments, so that any state can be opened directly — which is
also how it is screenshotted:

```
Glisse.Demo.exe --page combobox --theme dark --scene lagoon --source
```

| Argument | |
| --- | --- |
| `--page <id>` | The page to open: `home`, `settings`, or a control's id — `button`, `segmented-control`, `tab-bar`, … |
| `--theme light\|dark` | The app's theme. Left out, the system's. |
| `--scene <name>` | The default backdrop. |
| `--scroll <px>` | How far down the page to start. |
| `--width <px>` `--height <px>` | The window's size. |
| `--source` | Open every example's source pane. |

## Building

Needs .NET SDK 8.0.100 or newer and a Windows machine. Visual Studio is not
required.

```
dotnet build Glisse.sln
dotnet run --project samples/Glisse.Demo
```

### Cutting a release

Pushing a `v`-prefixed tag publishes a GitHub release:

```
git tag v0.1.0
git push origin v0.1.0
```

The release carries the demo zipped for `win-x64` and `win-arm64`, and the
library's `.nupkg`. The demo's `.exe` is not attached on its own and cannot be
run on its own: self-contained means the Windows App SDK, Win2D and the app's
`resources.pri` all sit beside it, so the folder is the deliverable. Unzip it
anywhere and run `Glisse.Demo.exe` — no runtime install, no MSIX, nothing
signed. A tag with a hyphen in it, such as `v0.2.0-rc1`, is published as a
pre-release.

### Two build settings that are not optional

`EnableMsixTooling` is set to `true` in **both** projects even though nothing
here is packaged as MSIX. It is the gate that turns on the Windows App SDK's own
resource pipeline, and that pipeline is what writes `resources.pri` and
`Glisse.pri`. Without it, an app cannot resolve
`ms-appx:///Microsoft.UI.Xaml/Themes/themeresources.xaml` or
`ms-appx:///Glisse/Themes/Tokens.xaml` and dies at startup with no message.

`EnablePriGenTooling` and `EnableCoreMrtTooling` are set to `false` in
`Directory.Build.props`. Left alone they default to `true` and select the legacy
MrtCore PRI path, whose MSBuild tasks ship only with Visual Studio's Appx
tooling — so a plain `dotnet build` fails with MSB4062. Setting them false picks
the self-contained pipeline inside the `Microsoft.WindowsAppSDK` package
instead.

### Rules when writing templates

Inside a `ContentControl` or `ButtonBase` template there may be exactly **one**
`ContentPresenter`, the one bound to `Content`. Every other slot — an icon, a
title, a trailing badge, a footer — uses a `ContentControl` with
`GlisseSlotStyle`, `GlisseIconSlotStyle` or `GlisseTextSlotStyle`.

A `ContentPresenter` whose own `Content` is null falls back to presenting the
templated parent's `Content`, which every optional slot is until it is filled.
Two presenters then hold the same element, an element can only have one parent,
and the next measure fails — reported by WinUI, with no stack and no element
named, as a bare `InvalidCastException: No such interface supported` at startup.

Two smaller ones, both found the hard way:

- A `StaticResource` alias inside a template — `<StaticResource
  x:Key="TextControlForeground" ResourceKey="GlisseForegroundBrush" />` — is
  resolved once, in the app's theme, and never again. A text field on a dark
  stage in a light app then types black on dark. `Input` instead gives each
  field its own brushes and paints them from the tokens.
- A light-dismiss `Popup` takes keyboard focus the moment it opens. A card
  that is driven from its trigger, as a combobox's list is driven from its
  field, cannot be one; `GlassPopupHost` closes such a card itself — on a press
  anywhere else, when focus leaves the field, and when the field moves away
  from under it.

## Deviations from the web library

Two, both deliberate and both noted in the source:

- **`ScrollArea`'s fade.** The web library masks the scroller's own alpha at its
  top and bottom edges. WinUI has no equivalent for a composition-backed
  surface, so the fade is drawn as a veil in the theme's background colour.
  Over a strongly patterned backdrop the difference is visible.
- **A sheet's drag.** On the web the whole sheet body is the grip. Here the
  body's own scrolling takes the gesture first, so the drag lives on the sheet's
  bar and handle.

## Licence

MIT, as Glisse is. The original is by Kelvin Zhang.
