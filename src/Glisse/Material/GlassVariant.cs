namespace Glisse;

/// <summary>
/// Which kind of Liquid Glass a surface is made of. Mirrors Glisse's
/// <c>variant</c> prop on <c>&lt;Glass&gt;</c>.
/// </summary>
public enum GlassVariant
{
    /// <summary>
    /// The glass every Glisse control is made of: frosted enough that labels
    /// read over anything, but thinner than <see cref="Regular"/>. This is what
    /// you get when Glisse's <c>variant</c> prop is left out.
    /// </summary>
    Control,

    /// <summary>
    /// Frosts its backdrop, so any content reads over it. The default for
    /// free-standing panels.
    /// </summary>
    Regular,

    /// <summary>
    /// Lets the backdrop through — bent at the rim but hardly softened. For use
    /// over pictures and video, with bold content on it.
    /// </summary>
    Clear,
}

/// <summary>
/// Control height, matching Glisse's shared <c>size</c> prop: 28 / 32 / 40 px.
/// </summary>
public enum GlisseSize
{
    /// <summary>Inherit from the nearest ancestor that sets one, else <see cref="Medium"/>.</summary>
    Inherit,

    /// <summary>28 px.</summary>
    Small,

    /// <summary>32 px.</summary>
    Medium,

    /// <summary>40 px.</summary>
    Large,
}

/// <summary>How pressed glass answers a drag. Mirrors <c>--lg-press-stretch</c>.</summary>
public enum PressStretch
{
    /// <summary>A drag stretches along itself and squashes across itself.</summary>
    Normal,

    /// <summary>Pressed glass keeps its shape and place; it still lights and grows.</summary>
    None,
}
