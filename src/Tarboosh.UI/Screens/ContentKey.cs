namespace Tarboosh.UI;

/// <summary>Stable content identity persisted on a logical workspace tab.</summary>
public readonly record struct ContentKey
{
    public ContentKey(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }
    public override string ToString() => Value;
    public static implicit operator ContentKey(string value) => new(value);
    public static implicit operator string(ContentKey key) => key.Value;
}
