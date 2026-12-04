using System;
using System.Threading;
using System.Windows;
using Tarboosh.UI;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class ThemeManagerTests
{
    [Fact]
    public void ApplyTheme_ReplacesPreviousBuiltInThemeDictionary()
    {
        RunOnStaThread(() =>
        {
            var resources = new ResourceDictionary();

            ThemeManager.ApplyTheme(resources, WorkspaceTheme.Light);
            Assert.Single(resources.MergedDictionaries);
            Assert.Contains("Light.xaml", resources.MergedDictionaries[0].Source!.OriginalString);

            ThemeManager.ApplyTheme(resources, WorkspaceTheme.Dark);
            Assert.Single(resources.MergedDictionaries);
            Assert.Contains("Dark.xaml", resources.MergedDictionaries[0].Source!.OriginalString);
        });
    }

    [Fact]
    public void ApplyCustomTheme_AddsConsumerOverridesAfterBuiltInBase()
    {
        RunOnStaThread(() =>
        {
            var resources = new ResourceDictionary();
            var custom = new ResourceDictionary
            {
                ["Workspace.Accent"] = System.Windows.Media.Brushes.Orange
            };

            ThemeManager.ApplyCustomTheme(resources, custom, WorkspaceTheme.Light);

            Assert.Equal(2, resources.MergedDictionaries.Count);
            Assert.Contains("Light.xaml", resources.MergedDictionaries[0].Source!.OriginalString);
            Assert.Same(System.Windows.Media.Brushes.Orange,
                resources.MergedDictionaries[1].MergedDictionaries[0]["Workspace.Accent"]);
        });
    }

    [Fact]
    public void ApplyLanguage_ReplacesEnglishResourcesWithArabicResources()
    {
        RunOnStaThread(() =>
        {
            var resources = new ResourceDictionary();

            LocalizationManager.ApplyLanguage(resources, WorkspaceLanguage.English);
            Assert.Single(resources.MergedDictionaries);
            Assert.Contains("Strings.en.xaml", resources.MergedDictionaries[0].Source!.OriginalString);

            LocalizationManager.ApplyLanguage(resources, WorkspaceLanguage.Arabic);
            Assert.Single(resources.MergedDictionaries);
            Assert.Contains("Strings.ar.xaml", resources.MergedDictionaries[0].Source!.OriginalString);
        });
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception exception) { failure = exception; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
