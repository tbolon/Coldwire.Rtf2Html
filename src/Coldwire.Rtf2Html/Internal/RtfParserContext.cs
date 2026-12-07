using System;
using System.Collections.Generic;
using System.Text;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Contexte partagé et borné pour une conversion RTF en cours.
/// </summary>
internal sealed class RtfParserContext
{
    private readonly ISet<RtfDiagnosticCode> _strictCodes;

    internal RtfParserContext(RtfSource source, ISet<RtfDiagnosticCode> strictCodes)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        _strictCodes = strictCodes ?? throw new ArgumentNullException(nameof(strictCodes));

        Scopes = new Stack<RtfScopeFrame>();
        Scopes.Push(new RtfScopeFrame(null));
    }

    internal RtfSource Source { get; }
    internal Stack<RtfScopeFrame> Scopes { get; }
    internal StringBuilder VisibleText { get; } = new StringBuilder();
    internal List<RtfDiagnostic> Diagnostics { get; } = new List<RtfDiagnostic>();

    internal int UnicodeFallbackCount { get; set; } = 1;
    internal int UnicodeFallback { get; set; }
    internal int? PendingHighSurrogate { get; set; }
    internal int? PendingHighSurrogateOffset { get; set; }
    internal List<byte> PendingHexBytes { get; } = new List<byte>();

    internal RtfDocument Document =>
        new RtfDocument(
            Array.Empty<RtfGroup>(),
            Diagnostics,
            VisibleText.ToString());

    internal RtfDiagnostic AddDiagnostic(
        RtfDiagnosticSeverity severity,
        RtfDiagnosticCode code,
        string message,
        string action,
        RtfDiagnosticConstruction construction,
        int? sourceOffset)
    {
        var diagnostic = new RtfDiagnostic(
            severity,
            code,
            message,
            action,
            construction,
            sourceOffset);

        Diagnostics.Add(diagnostic);

        if (_strictCodes.Contains(code))
        {
            throw new RtfStrictModeException(diagnostic);
        }

        return diagnostic;
    }

    internal void PushScope()
    {
        var parent = Scopes.Peek();
        var frame = new RtfScopeFrame(parent)
        {
            IsIgnored = parent.IsIgnored,
        };
        Scopes.Push(frame);
    }

    internal void PopScope()
    {
        if (Scopes.Count > 1)
        {
            Scopes.Pop();
        }
    }

    internal bool IsCurrentScopeIgnored =>
        Scopes.Count > 0 && Scopes.Peek().IsIgnored;
}
