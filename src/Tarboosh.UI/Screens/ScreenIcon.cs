using System.Windows;
using System.Windows.Media;

namespace Tarboosh.UI;

/// <summary>
/// A shareable icon description. Live UIElement instances are deliberately unsupported because
/// a logical tab can be presented by more than one WPF host over its lifetime.
/// </summary>
public abstract record ScreenIcon
{
    private ScreenIcon() { }

    /// <summary>Uses an image source. The catalog never freezes or otherwise mutates the supplied instance.</summary>
    public static ScreenIcon FromImage(ImageSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var shareableSource = (ImageSource)source.CloneCurrentValue();
        if (!shareableSource.CanFreeze)
            throw new ArgumentException("The image source must be freezable so it can be shared between workspace hosts.", nameof(source));

        shareableSource.Freeze();
        return new ImageScreenIcon(shareableSource);
    }

    /// <summary>Resolves a resource key against the receiving host and then application resources.</summary>
    public static ScreenIcon FromResource(object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        return new ResourceScreenIcon(resourceKey);
    }

    /// <summary>Uses a reusable data template to render the icon in each receiving host.</summary>
    public static ScreenIcon FromTemplate(DataTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);
        return new TemplateScreenIcon(template);
    }

    public sealed record ImageScreenIcon : ScreenIcon
    {
        internal ImageScreenIcon(ImageSource source) => Source = source;
        public ImageSource Source { get; }
    }

    public sealed record ResourceScreenIcon : ScreenIcon
    {
        internal ResourceScreenIcon(object resourceKey) => ResourceKey = resourceKey;
        public object ResourceKey { get; }
    }

    public sealed record TemplateScreenIcon : ScreenIcon
    {
        internal TemplateScreenIcon(DataTemplate template) => Template = template;
        public DataTemplate Template { get; }
    }
}
