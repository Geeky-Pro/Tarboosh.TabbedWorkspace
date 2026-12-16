using System;
using System.Threading;
using System.Windows;
using System.Windows.Media;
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
            Assert.True(resources.MergedDictionaries[0].Contains(ThemeManager.BuiltInThemeMarker));
            Assert.IsType<SolidColorBrush>(resources.MergedDictionaries[0]["Workspace.Accent"]);

            ThemeManager.ApplyTheme(resources, WorkspaceTheme.Dark);
            Assert.Single(resources.MergedDictionaries);
            Assert.True(resources.MergedDictionaries[0].Contains(ThemeManager.BuiltInThemeMarker));
            Assert.Equal(new CornerRadius(8, 8, 0, 0),
                resources.MergedDictionaries[0]["Workspace.TabCornerRadius"]);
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
                ["Workspace.Accent"] = Brushes.Orange
            };

            ThemeManager.ApplyCustomTheme(resources, custom, WorkspaceTheme.Light);

            Assert.Equal(2, resources.MergedDictionaries.Count);
            Assert.True(resources.MergedDictionaries[0].Contains(ThemeManager.BuiltInThemeMarker));
            Assert.True(resources.MergedDictionaries[1].Contains(ThemeManager.CustomThemeMarker));
            Assert.Same(Brushes.Orange,
                resources.MergedDictionaries[1].MergedDictionaries[0]["Workspace.Accent"]);

            ThemeManager.ApplyTheme(resources, WorkspaceTheme.HighContrast);
            Assert.Single(resources.MergedDictionaries);
            Assert.Same(SystemColors.WindowBrush,
                resources.MergedDictionaries[0]["Workspace.Surface"]);
        });
    }

    [Fact]
    public void CreateThemeDictionary_ProvidesTabHeaderTokensAndHonorsReducedMotion()
    {
        RunOnStaThread(() =>
        {
            var expectedDuration = new Duration(SystemParameters.ClientAreaAnimation
                ? TimeSpan.FromMilliseconds(150)
                : TimeSpan.Zero);

            foreach (var theme in new[]
            {
                WorkspaceTheme.Light,
                WorkspaceTheme.Dark,
                WorkspaceTheme.HighContrast
            })
            {
                var resources = ThemeManager.CreateThemeDictionary(theme);

                Assert.True(resources.Contains("Workspace.TabSeparator"));
                Assert.True(resources.Contains("Workspace.TabActionHover"));
                Assert.True(resources.Contains("Workspace.TabActionPressed"));
                Assert.Equal(expectedDuration, Assert.IsType<Duration>(
                    resources["Workspace.TabTransitionDuration"]));
            }
        });
    }

    [Fact]
    public void CreateThemeDictionary_ProvidesCoordinatedWindowChromeHoverColors()
    {
        RunOnStaThread(() =>
        {
            var light = ThemeManager.CreateThemeDictionary(WorkspaceTheme.Light);
            Assert.Equal(Color.FromRgb(0xD2, 0xD5, 0xDA),
                Assert.IsType<SolidColorBrush>(light["Workspace.WindowButtonHover"]).Color);
            Assert.Equal(Color.FromRgb(0xC4, 0xC8, 0xCE),
                Assert.IsType<SolidColorBrush>(light["Workspace.WindowButtonPressed"]).Color);
            Assert.Equal(Color.FromRgb(0xFC, 0xE8, 0xE6),
                Assert.IsType<SolidColorBrush>(light["Workspace.WindowCloseHover"]).Color);
            Assert.Equal(Color.FromRgb(0xC6, 0x28, 0x28),
                Assert.IsType<SolidColorBrush>(light["Workspace.WindowCloseHoverForeground"]).Color);
            Assert.Equal(Color.FromRgb(0xC6, 0x28, 0x28),
                Assert.IsType<SolidColorBrush>(light["Workspace.WindowClosePressed"]).Color);
            Assert.Equal(Colors.White,
                Assert.IsType<SolidColorBrush>(light["Workspace.WindowClosePressedForeground"]).Color);

            var dark = ThemeManager.CreateThemeDictionary(WorkspaceTheme.Dark);
            Assert.Equal(Color.FromRgb(0x5F, 0x21, 0x20),
                Assert.IsType<SolidColorBrush>(dark["Workspace.WindowCloseHover"]).Color);
            Assert.Equal(Color.FromRgb(0xF1, 0x70, 0x7A),
                Assert.IsType<SolidColorBrush>(dark["Workspace.WindowClosePressed"]).Color);

            var highContrast = ThemeManager.CreateThemeDictionary(WorkspaceTheme.HighContrast);
            Assert.Same(SystemColors.HighlightBrush, highContrast["Workspace.WindowButtonHover"]);
            Assert.Same(SystemColors.HighlightTextBrush, highContrast["Workspace.WindowCloseHoverForeground"]);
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
            Assert.True(resources.MergedDictionaries[0].Contains(LocalizationManager.LocalizationMarker));
            Assert.Equal("New tab", resources.MergedDictionaries[0]["Workspace.String.TabNew"]);

            LocalizationManager.ApplyLanguage(resources, WorkspaceLanguage.Arabic);
            Assert.Single(resources.MergedDictionaries);
            Assert.Equal("تبويبة جديدة", resources.MergedDictionaries[0]["Workspace.String.TabNew"]);
            Assert.Equal("إغلاق التبويبة", resources.MergedDictionaries[0]["Workspace.String.TabClose"]);
            Assert.Equal("مثبتة", resources.MergedDictionaries[0]["Workspace.String.TabStatusPinned"]);
            Assert.Equal("تغييرات غير محفوظة", resources.MergedDictionaries[0]["Workspace.String.TabStatusUnsaved"]);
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
