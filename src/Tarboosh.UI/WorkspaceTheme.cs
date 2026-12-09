namespace Tarboosh.UI;

/// <summary>Built-in and consumer-defined workspace theme modes.</summary>
public enum WorkspaceTheme
{
    Light,
    Dark,
    /// <summary>Follows the operating-system appearance and honors High Contrast.</summary>
    System,
    /// <summary>Uses the operating-system High Contrast system colors.</summary>
    HighContrast,
    /// <summary>Use <see cref="ThemeManager.ApplyCustomTheme"/> to supply custom resources.</summary>
    Custom
}
