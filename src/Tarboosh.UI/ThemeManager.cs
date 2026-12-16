using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Markup;

namespace Tarboosh.UI;

/// <summary>Applies built-in or consumer-defined themes to WPF resource dictionaries.</summary>
public static class ThemeManager
{
    internal const string BuiltInThemeMarker = "Tarboosh.UI.BuiltInThemeMarker";
    internal const string CustomThemeMarker = "Tarboosh.UI.CustomThemeMarker";

    public static void ApplyTheme(ResourceDictionary resources, WorkspaceTheme theme)
    {
        ArgumentNullException.ThrowIfNull(resources);

        var effectiveTheme = theme == WorkspaceTheme.System
            ? ResolveSystemTheme()
            : theme;
        if (effectiveTheme == WorkspaceTheme.Custom)
            throw new ArgumentException(
                "Use ApplyCustomTheme to provide a custom ResourceDictionary.", nameof(theme));

        RemoveWorkspaceThemeDictionaries(resources);
        resources.MergedDictionaries.Add(CreateThemeDictionary(effectiveTheme));
    }

    /// <summary>Applies a built-in base theme followed by consumer resources that override its tokens.</summary>
    public static void ApplyCustomTheme(
        ResourceDictionary resources,
        ResourceDictionary customTheme,
        WorkspaceTheme baseTheme = WorkspaceTheme.System)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(customTheme);
        if (ReferenceEquals(resources, customTheme))
            throw new ArgumentException("The custom theme cannot be the target resource dictionary.", nameof(customTheme));
        if (baseTheme == WorkspaceTheme.Custom)
            throw new ArgumentException("A custom theme requires a built-in base theme.", nameof(baseTheme));

        ApplyTheme(resources, baseTheme);
        var wrapper = new ResourceDictionary
        {
            [CustomThemeMarker] = true
        };
        wrapper.MergedDictionaries.Add(customTheme);
        resources.MergedDictionaries.Add(wrapper);
    }


    private static ResourceDictionary LoadChromeMenus()
    {
        try
        {
            var uri = new Uri(
                "pack://application:,,,/Tarboosh.UI;component/Themes/ChromeMenus.xaml",
                UriKind.Absolute);
            return new ResourceDictionary { Source = uri };
        }
        catch (Exception exception) when (exception is NotSupportedException or UriFormatException)
        {
            // No WPF Application exists yet (e.g. unit tests), so the pack
            // scheme is unregistered; load the compiled BAML directly.
            var assembly = typeof(ThemeManager).Assembly;
            foreach (var resourceName in assembly.GetManifestResourceNames())
            {
                if (!resourceName.EndsWith(".g.resources", StringComparison.OrdinalIgnoreCase))
                    continue;
                using var resourcesStream = assembly.GetManifestResourceStream(resourceName);
                if (resourcesStream is null)
                    continue;
                using var resourceReader = new System.Resources.ResourceReader(resourcesStream);
                foreach (System.Collections.DictionaryEntry entry in resourceReader)
                {
                    if (entry.Key is string key &&
                        key.EndsWith("themes/chromemenus.baml", StringComparison.OrdinalIgnoreCase) &&
                        entry.Value is System.IO.Stream bamlStream)
                    {
                        using var reader = new System.Windows.Baml2006.Baml2006Reader(bamlStream);
                        return (ResourceDictionary)XamlReader.Load(reader);
                    }
                }
            }
            throw new InvalidOperationException("ChromeMenus.xaml resource not found.");
        }
    }

    internal static ResourceDictionary CreateThemeDictionary(WorkspaceTheme theme)
    {
        var dictionary = new ResourceDictionary
        {
            [BuiltInThemeMarker] = true
        };
        dictionary.MergedDictionaries.Add(LoadChromeMenus());

        switch (theme)
        {
            case WorkspaceTheme.Light:
                // Chrome-like light strip: mid-grey surface, transparent inactive
                // tabs, soft hover, white active tab merging into the content.
                AddPalette(dictionary,
                    "#FFDEE1E6", "#00000000", "#FFE8EAED", "#FFFFFFFF",
                    "#FFBDC1C6", "#FF202124", "#FF5F6368", "#FF1A73E8", "#FFFCE8E6",
                    "#FF1A73E8", "#FFBDC1C6", "#FF16834A", "#FFB76A00", "#FFC62828");
                AddWindowChromeTokens(dictionary,
                    "#FFD2D5DA", "#FFC4C8CE", "#FFFCE8E6", "#FFC62828", "#FFC62828", "#FFFFFFFF");
                AddGeometry(dictionary, 8);
                break;
            case WorkspaceTheme.Dark:
                // Chrome dark: #202124 frame/strip, transparent inactive tabs,
                // #35363A toolbar/active tab, #E8EAED text.
                AddPalette(dictionary,
                    "#FF202124", "#00000000", "#FF3C4043", "#FF35363A",
                    "#FF5F6368", "#FFE8EAED", "#FF9AA0A6", "#FF8AB4F8", "#FF5F2120",
                    "#FF8AB4F8", "#FF5F6368", "#FF81C995", "#FFFDD663", "#FFF28B82");
                AddWindowChromeTokens(dictionary,
                    "#FF3C4043", "#FF5F6368", "#FF5F2120", "#FFFFFFFF", "#FFF1707A", "#FFFFFFFF");
                AddGeometry(dictionary, 8);
                break;
            case WorkspaceTheme.HighContrast:
                dictionary["Workspace.Surface"] = SystemColors.WindowBrush;
                dictionary["Workspace.TabSurface"] = SystemColors.ControlBrush;
                dictionary["Workspace.TabHover"] = SystemColors.HighlightBrush;
                dictionary["Workspace.TabActive"] = SystemColors.WindowBrush;
                dictionary["Workspace.TabActiveForeground"] = SystemColors.WindowTextBrush;
                dictionary["Workspace.Border"] = SystemColors.WindowTextBrush;
                dictionary["Workspace.Foreground"] = SystemColors.WindowTextBrush;
                dictionary["Workspace.Muted"] = SystemColors.GrayTextBrush;
                dictionary["Workspace.Accent"] = SystemColors.HighlightBrush;
                dictionary["Workspace.DangerHover"] = SystemColors.HighlightBrush;
                dictionary["Workspace.Focus"] = SystemColors.HighlightBrush;
                dictionary["Workspace.Disabled"] = SystemColors.GrayTextBrush;
                dictionary["Workspace.Success"] = SystemColors.HighlightBrush;
                dictionary["Workspace.Warning"] = SystemColors.HighlightBrush;
                dictionary["Workspace.Danger"] = SystemColors.HighlightBrush;
                AddWindowChromeTokens(dictionary,
                    SystemColors.HighlightBrush, SystemColors.ControlDarkBrush,
                    SystemColors.HighlightBrush, SystemColors.HighlightTextBrush,
                    SystemColors.ControlDarkBrush, SystemColors.HighlightTextBrush);
                AddGeometry(dictionary, 4);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(theme));
        }

        AddTabHeaderTokens(dictionary);
        return dictionary;
    }

    private static void AddWindowChromeTokens(
        ResourceDictionary dictionary,
        object buttonHover,
        object buttonPressed,
        object closeHover,
        object closeHoverForeground,
        object closePressed,
        object closePressedForeground)
    {
        dictionary["Workspace.WindowButtonHover"] = WindowChromeBrush(buttonHover);
        dictionary["Workspace.WindowButtonPressed"] = WindowChromeBrush(buttonPressed);
        dictionary["Workspace.WindowCloseHover"] = WindowChromeBrush(closeHover);
        dictionary["Workspace.WindowCloseHoverForeground"] = WindowChromeBrush(closeHoverForeground);
        dictionary["Workspace.WindowClosePressed"] = WindowChromeBrush(closePressed);
        dictionary["Workspace.WindowClosePressedForeground"] = WindowChromeBrush(closePressedForeground);
    }

    private static object WindowChromeBrush(object value) =>
        value is string color ? Brush(color) : value;

    private static void AddTabHeaderTokens(ResourceDictionary dictionary)
    {
        // These keys are stable DynamicResource hooks used by the shared tab-header template.
        dictionary["Workspace.TabSeparator"] = dictionary["Workspace.Border"];
        dictionary["Workspace.TabActionHover"] = dictionary["Workspace.TabHover"];
        dictionary["Workspace.TabActionPressed"] = dictionary["Workspace.Border"];
        dictionary["Workspace.TabTransitionDuration"] = new Duration(
            SystemParameters.ClientAreaAnimation
                ? TimeSpan.FromMilliseconds(150)
                : TimeSpan.Zero);
    }

    private static void AddPalette(
        ResourceDictionary dictionary,
        string surface,
        string tabSurface,
        string tabHover,
        string tabActive,
        string border,
        string foreground,
        string muted,
        string accent,
        string dangerHover,
        string focus,
        string disabled,
        string success,
        string warning,
        string danger)
    {
        dictionary["Workspace.Surface"] = Brush(surface);
        dictionary["Workspace.TabSurface"] = Brush(tabSurface);
        dictionary["Workspace.TabHover"] = Brush(tabHover);
        dictionary["Workspace.TabActive"] = Brush(tabActive);
        dictionary["Workspace.TabActiveForeground"] = Brush(foreground);
        dictionary["Workspace.Border"] = Brush(border);
        dictionary["Workspace.Foreground"] = Brush(foreground);
        dictionary["Workspace.Muted"] = Brush(muted);
        dictionary["Workspace.Accent"] = Brush(accent);
        dictionary["Workspace.DangerHover"] = Brush(dangerHover);
        dictionary["Workspace.Focus"] = Brush(focus);
        dictionary["Workspace.Disabled"] = Brush(disabled);
        dictionary["Workspace.Success"] = Brush(success);
        dictionary["Workspace.Warning"] = Brush(warning);
        dictionary["Workspace.Danger"] = Brush(danger);
    }

    private static SolidColorBrush Brush(string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static void AddGeometry(ResourceDictionary dictionary, double radius)
    {
        dictionary["Workspace.TabCornerRadius"] = new CornerRadius(radius, radius, 0, 0);
        dictionary["Workspace.TabHeaderMargin"] = new Thickness(0, 6, 2, 0);
        dictionary["Workspace.TabHeaderPadding"] = new Thickness(12, 7, 12, 7);
        dictionary["Workspace.TabHeaderMinWidth"] = 110d;
        dictionary["Workspace.TabHeaderMaxWidth"] = 230d;
        // Chrome-like caption metrics; consumers may override any of these
        // after ApplyTheme to resize the strip and its controls.
        dictionary["Workspace.CaptionHeight"] = 40d;
        dictionary["Workspace.WindowButtonWidth"] = 46d;
        dictionary["Workspace.WindowButtonHeight"] = 32d;
        dictionary["Workspace.TabIconSize"] = 16d;
        dictionary["Workspace.TabPinIconSize"] = 12d;
        dictionary["Workspace.TabCloseButtonSize"] = 22d;
    }

    private static WorkspaceTheme ResolveSystemTheme()
    {
        if (SystemParameters.HighContrast)
            return WorkspaceTheme.HighContrast;

        var color = SystemColors.WindowColor;
        var luminance = (0.2126 * color.R) + (0.7152 * color.G) + (0.0722 * color.B);
        return luminance < 128 ? WorkspaceTheme.Dark : WorkspaceTheme.Light;
    }

    private static void RemoveWorkspaceThemeDictionaries(ResourceDictionary resources)
    {
        var dictionaries = resources.MergedDictionaries;
        for (var index = dictionaries.Count - 1; index >= 0; index--)
        {
            if (dictionaries[index].Contains(BuiltInThemeMarker) ||
                dictionaries[index].Contains(CustomThemeMarker))
                dictionaries.RemoveAt(index);
        }
    }
}
