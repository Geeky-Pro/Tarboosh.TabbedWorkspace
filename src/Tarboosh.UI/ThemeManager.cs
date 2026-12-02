using System;
using System.Windows;

namespace Tarboosh.UI;

/// <summary>Applies a built-in theme to the supplied WPF resource dictionary.</summary>
public static class ThemeManager
{
    public static void ApplyTheme(ResourceDictionary resources, WorkspaceTheme theme)
    {
        ArgumentNullException.ThrowIfNull(resources);

        var source = theme switch
        {
            WorkspaceTheme.Light => new Uri("pack://application:,,,/Tarboosh.UI;component/Themes/Light.xaml", UriKind.Absolute),
            WorkspaceTheme.Dark => new Uri("pack://application:,,,/Tarboosh.UI;component/Themes/Dark.xaml", UriKind.Absolute),
            _ => throw new ArgumentOutOfRangeException(nameof(theme))
        };

        var dictionaries = resources.MergedDictionaries;
        for (var index = dictionaries.Count - 1; index >= 0; index--)
        {
            var existing = dictionaries[index].Source?.OriginalString;
            if (existing?.Contains("/Themes/Light.xaml", StringComparison.OrdinalIgnoreCase) == true ||
                existing?.Contains("/Themes/Dark.xaml", StringComparison.OrdinalIgnoreCase) == true)
                dictionaries.RemoveAt(index);
        }

        dictionaries.Add(new ResourceDictionary { Source = source });
    }
}