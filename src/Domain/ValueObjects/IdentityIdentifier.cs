namespace DID.Domain.ValueObjects;

public sealed record IdentityIdentifier
{
    private IdentityIdentifier(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static IdentityIdentifier Create(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{name} is required.", name);
        }

        return new IdentityIdentifier(value.Trim());
    }

    public string Masked()
    {
        if (Value.Length <= 4)
        {
            return new string('*', Value.Length);
        }

        return $"{new string('*', Value.Length - 4)}{Value[^4..]}";
    }

    public override string ToString() => Value;
}
