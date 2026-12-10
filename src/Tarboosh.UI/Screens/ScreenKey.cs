namespace Tarboosh.UI;

/// <summary>Ordinal, case-sensitive identity of a registered screen.</summary>
public readonly record struct ScreenKey
{
    public ScreenKey(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }
    public override string ToString() => Value;
    public static implicit operator ScreenKey(string value) => new(value);
    public static implicit operator string(ScreenKey key) => key.Value;
}
