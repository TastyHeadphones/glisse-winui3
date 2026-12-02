# Glisse for WinUI 3

A WinUI 3 port of [Glisse](https://github.com/0kzh/glisse), Kelvin Zhang's
faithful implementation of Apple's Liquid Glass for the web.

The glass here is real. Every surface samples the live pixels behind it through
a composition backdrop brush and a Win2D effect graph — blur, saturation, tint —
and a lens genuinely magnifies what it sits over. Presses stretch and frost,
thumbs spring, sheets are thrown and settle. The web library's CSS custom
properties are carried across one for one as XAML resources, so a token changed
in one place re-tints, re-frosts or re-shapes the whole set.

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

## The controls

**Material** — `Glass`, and `GlassLayer` for the material on its own.

**Buttons and input** — `Button`, `Switch`, `Checkbox`, `SegmentedControl`,
`RadioGroup` / `RadioOption`, `Slider`, `Stepper`, `Input`, `SearchField`,
`Select` / `ListRow`, `Combobox`.

**Navigation and feedback** — `TabBar` / `TabButton`, `Progress`, `Spinner`,
`Menu` / `ContextMenu` / `MenuRow`, `Toolbar` with `ToolbarTitle`,
`ToolbarGroup`, `ToolbarItem` and `ToolbarSpacer`, `ScrollArea`.

**Overlays** — `Dialog`, `Modal`, `Sheet`. Each roots itself in a `Popup`
declared inside its own template, so you can write one inline in a page and it
still floats above everything, unclipped by its parent.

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

## Building

Needs .NET SDK 8.0.100 or newer and a Windows machine. Visual Studio is not
required.

```
dotnet build Glisse.sln
dotnet run --project samples/Glisse.Demo
```

The sample is the test harness: a page per control group, every variant and
state laid out over a backdrop with enough colour and edges in it to show what
the material is actually doing.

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

### One rule when writing templates

Inside a `ContentControl` or `ButtonBase` template there may be exactly **one**
`ContentPresenter`, the one bound to `Content`. Every other slot — an icon, a
title, a trailing badge, a footer — uses a `ContentControl` with
`GlisseSlotStyle`, `GlisseIconSlotStyle` or `GlisseTextSlotStyle`.

A `ContentPresenter` whose own `Content` is null falls back to presenting the
templated parent's `Content`, which every optional slot is until it is filled.
Two presenters then hold the same element, an element can only have one parent,
and the next measure fails — reported by WinUI, with no stack and no element
named, as a bare `InvalidCastException: No such interface supported` at startup.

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
