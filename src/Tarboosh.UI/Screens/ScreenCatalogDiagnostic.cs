namespace Tarboosh.UI;

/// <summary>Non-blocking diagnostic emitted by Screen Catalog integration.</summary>
public sealed class ScreenCatalogDiagnostic : EventArgs
{
    public ScreenCatalogDiagnostic(
        string code,
        string screenKey,
        string? tabKey,
        string message,
        Exception? exception = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(screenKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        Code = code;
        ScreenKey = screenKey;
        TabKey = tabKey;
        Message = message;
        Exception = exception;
    }

    public string Code { get; }
    public string ScreenKey { get; }
    public string? TabKey { get; }
    public string Message { get; }
    public Exception? Exception { get; }
}
