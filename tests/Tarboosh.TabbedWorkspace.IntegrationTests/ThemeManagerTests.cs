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
    public void CreateThemeDictionary_ProvidesModernCoordinatedLightAndDarkPalettes()
    {
        RunOnStaThread(() =>
        {
            var light = ThemeManager.CreateThemeDictionary(WorkspaceTheme.Light);
            Assert.Equal(Color.FromRgb(0xF3, 0xF5, 0xF8),
                Assert.IsType<SolidColorBrush>(light["Workspace.Surface"]).Color);
            Assert.Equal(Color.FromRgb(0xE9, 0xED, 0xF3),
                Assert.IsType<SolidColorBrush>(light["Workspace.TabSurface"]).Color);
            Assert.Equal(Color.FromRgb(0xDD, 0xE4, 0xEE),
                Assert.IsType<SolidColorBrush>(light["Workspace.TabHover"]).Color);
            Assert.Equal(Color.FromRgb(0xD6, 0xDC, 0xE5),
                Assert.IsType<SolidColorBrush>(light["Workspace.Border"]).Color);
            Assert.Equal(Color.FromRgb(0x20, 0x29, 0x38),
                Assert.IsType<SolidColorBrush>(light["Workspace.Foreground"]).Color);
            Assert.Equal(Color.FromRgb(0x66, 0x70, 0x85),
                Assert.IsType<SolidColorBrush>(light["Workspace.Muted"]).Color);
            Assert.Equal(Color.FromRgb(0x25, 0x63, 0xEB),
                Assert.IsType<SolidColorBrush>(light["Workspace.Accent"]).Color);
            Assert.Equal(Colors.White,
                Assert.IsType<SolidColorBrush>(light["Workspace.AccentForeground"]).Color);
            Assert.Equal(Colors.White,
                Assert.IsType<SolidColorBrush>(light["Workspace.InputSurface"]).Color);
            Assert.Equal(Color.FromRgb(0x1D, 0x4E, 0xD8),
                Assert.IsType<SolidColorBrush>(light["Workspace.AccentHover"]).Color);
            Assert.Equal(Color.FromRgb(0xDD, 0xE4, 0xEE),
                Assert.IsType<SolidColorBrush>(light["Workspace.WindowButtonHover"]).Color);
            Assert.Equal(Color.FromRgb(0xFE, 0xE4, 0xE2),
                Assert.IsType<SolidColorBrush>(light["Workspace.WindowCloseHover"]).Color);
            Assert.Equal(Color.FromRgb(0xC6, 0x28, 0x28),
                Assert.IsType<SolidColorBrush>(light["Workspace.WindowCloseHoverForeground"]).Color);

            var dark = ThemeManager.CreateThemeDictionary(WorkspaceTheme.Dark);
            Assert.Equal(Color.FromRgb(0x18, 0x1B, 0x22),
                Assert.IsType<SolidColorBrush>(dark["Workspace.Surface"]).Color);
            Assert.Equal(Color.FromRgb(0x20, 0x25, 0x2E),
                Assert.IsType<SolidColorBrush>(dark["Workspace.TabSurface"]).Color);
            Assert.Equal(Color.FromRgb(0x2D, 0x35, 0x42),
                Assert.IsType<SolidColorBrush>(dark["Workspace.TabHover"]).Color);
            Assert.Equal(Color.FromRgb(0x29, 0x2F, 0x3A),
                Assert.IsType<SolidColorBrush>(dark["Workspace.TabActive"]).Color);
            Assert.Equal(Color.FromRgb(0xE7, 0xEA, 0xF0),
                Assert.IsType<SolidColorBrush>(dark["Workspace.Foreground"]).Color);
            Assert.Equal(Color.FromRgb(0x8A, 0xB4, 0xF8),
                Assert.IsType<SolidColorBrush>(dark["Workspace.Accent"]).Color);
            Assert.Equal(Color.FromRgb(0x18, 0x1B, 0x22),
                Assert.IsType<SolidColorBrush>(dark["Workspace.AccentForeground"]).Color);
            Assert.Equal(Color.FromRgb(0x20, 0x25, 0x2E),
                Assert.IsType<SolidColorBrush>(dark["Workspace.InputSurface"]).Color);
            Assert.Equal(Color.FromRgb(0xA7, 0xC7, 0xFF),
                Assert.IsType<SolidColorBrush>(dark["Workspace.AccentHover"]).Color);
            Assert.Equal(Color.FromRgb(0xF2, 0x8B, 0x82),
                Assert.IsType<SolidColorBrush>(dark["Workspace.Danger"]).Color);
            Assert.Equal(Color.FromRgb(0x4A, 0x24, 0x29),
                Assert.IsType<SolidColorBrush>(dark["Workspace.WindowCloseHover"]).Color);

            var highContrast = ThemeManager.CreateThemeDictionary(WorkspaceTheme.HighContrast);
            Assert.Same(SystemColors.HighlightBrush, highContrast["Workspace.WindowButtonHover"]);
            Assert.Same(SystemColors.HighlightTextBrush, highContrast["Workspace.WindowCloseHoverForeground"]);
            Assert.Same(SystemColors.WindowBrush, highContrast["Workspace.InputSurface"]);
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
