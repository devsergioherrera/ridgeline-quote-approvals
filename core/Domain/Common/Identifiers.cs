namespace Ridgeline.Domain.Common;

public readonly record struct DraftId(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct CustomerId(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct PartNumber(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct UserId(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct RuleId(int Value)
{
    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
