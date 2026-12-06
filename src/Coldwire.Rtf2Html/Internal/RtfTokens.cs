namespace Coldwire.Rtf2Html.Internal;

internal enum RtfTokenKind
{
    GroupStart,
    GroupEnd,
    ControlWord,
    ControlSymbol,
    Text,
    Binary
}

internal abstract class RtfToken
{
    protected RtfToken(RtfTokenKind kind, int sourceOffset)
    {
        Kind = kind;
        SourceOffset = sourceOffset;
    }

    internal RtfTokenKind Kind { get; }
    internal int SourceOffset { get; }
}

internal sealed class RtfGroupStartToken : RtfToken
{
    public RtfGroupStartToken(int sourceOffset)
        : base(RtfTokenKind.GroupStart, sourceOffset)
    {
    }
}

internal sealed class RtfGroupEndToken : RtfToken
{
    public RtfGroupEndToken(int sourceOffset)
        : base(RtfTokenKind.GroupEnd, sourceOffset)
    {
    }
}

internal sealed class RtfControlWordToken : RtfToken
{
    public RtfControlWordToken(string name, int? value, int sourceOffset)
        : base(RtfTokenKind.ControlWord, sourceOffset)
    {
        Name = name;
        Value = value;
    }

    internal string Name { get; }
    internal int? Value { get; }
}

internal sealed class RtfControlSymbolToken : RtfToken
{
    public RtfControlSymbolToken(char symbol, int? hexValue, int sourceOffset)
        : base(RtfTokenKind.ControlSymbol, sourceOffset)
    {
        Symbol = symbol;
        HexValue = hexValue;
    }

    internal char Symbol { get; }
    internal int? HexValue { get; }
}

internal sealed class RtfTextToken : RtfToken
{
    public RtfTextToken(string text, int sourceOffset)
        : base(RtfTokenKind.Text, sourceOffset)
    {
        Text = text;
    }

    internal string Text { get; }
}

internal sealed class RtfBinaryToken : RtfToken
{
    public RtfBinaryToken(byte[] data, int sourceOffset)
        : base(RtfTokenKind.Binary, sourceOffset)
    {
        Data = data;
    }

    internal byte[] Data { get; }
}
