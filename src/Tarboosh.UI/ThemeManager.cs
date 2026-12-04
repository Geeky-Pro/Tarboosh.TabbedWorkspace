using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Tarboosh.UI;

/// <summary>Applies built-in or consumer-defined themes to WPF resource dictionaries.</summary>
public static class ThemeManager
{
    private const string CustomThemeMarker = "Tarboosh.UI.CustomThemeMarker";

    public static void ApplyTheme(ResourceDictionary resources, WorkspaceTheme theme)
    {
        ArgumentNullException.ThrowIfNull(resources);

        var effectiveTheme = theme == WorkspaceTheme.System
            ? ResolveSystemTheme()
            : theme;

        var fileName = effectiveTheme switch
        {
            WorkspaceTheme.Light => "Light.xaml",
            WorkspaceTheme.Dark => "Dark.xaml",
            WorkspaceTheme.HighContrast => "HighContrast.xaml",
            WorkspaceTheme.Custom => throw new ArgumentException(
                "Use ApplyCustomTheme to provide a custom ResourceDictionary.", nameof(theme)),
            _ => throw new ArgumentOutOfRangeException(nameof(theme))
        };

        RemoveWorkspaceThemeDictionaries(resources);
        resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Tarboosh.UI;component/Themes/{fileName}", UriKind.Absolute)
        });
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

    private static WorkspaceTheme ResolveSystemTheme()
    {
        if (SystemParameters.HighContrast)
            return WorkspaceTheme.HighContrast;

        var color = SystemParameters.WindowColor;
        var luminance = (0.2126 * color.R) + (0.7152 * color.G) + (0.0722 * color.B);
        return luminance < 128 ? WorkspaceTheme.Dark : WorkspaceTheme.Light;
    }

    private static void RemoveWorkspaceThemeDictionaries(ResourceDictionary resources)
    {
        var dictionaries = resources.MergedDictionaries;
        for (var index = dictionaries.Count - 1; index >= 0; index--)
        {
            var source = dictionaries[index].Source?.OriginalString;
            var isBuiltIn = source?.Contains("/Themes/Light.xaml", StringComparison.OrdinalIgnoreCase) == true ||
                source?.Contains("/Themes/Dark.xaml", StringComparison.OrdinalIgnoreCase) == true ||
                source?.Contains("/Themes/HighContrast.xaml", StringComparison.OrdinalIgnoreCase) == true;
            var isCustom = dictionaries[index].Contains(CustomThemeMarker);
            if (isBuiltIn || isCustom)
                dictionaries.RemoveAt(index);
        }
    }
}
