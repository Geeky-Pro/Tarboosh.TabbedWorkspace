using System;
using System.Windows;

namespace Tarboosh.UI;

/// <summary>Applies built-in localization resources to a WPF resource dictionary.</summary>
public static class LocalizationManager
{
    public static void ApplyLanguage(ResourceDictionary resources, WorkspaceLanguage language)
    {
        ArgumentNullException.ThrowIfNull(resources);

        var fileName = language switch
        {
            WorkspaceLanguage.English => "Strings.en.xaml",
            WorkspaceLanguage.Arabic => "Strings.ar.xaml",
            _ => throw new ArgumentOutOfRangeException(nameof(language))
        };

        var source = new Uri($"pack://application:,,,/Tarboosh.UI;component/Themes/{fileName}", UriKind.Absolute);
        var dictionaries = resources.MergedDictionaries;

        for (var index = dictionaries.Count - 1; index >= 0; index--)
        {
            var existing = dictionaries[index].Source?.OriginalString;
            if (existing?.Contains("/Themes/Strings.", StringComparison.OrdinalIgnoreCase) == true)
                dictionaries.RemoveAt(index);
        }

        dictionaries.Add(new ResourceDictionary { Source = source });
    }
}
