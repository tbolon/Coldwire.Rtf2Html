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

        Root = new RtfGroup(null!);
        Groups = new Stack<RtfGroup>();
        Groups.Push(Root);
        TextEncoding = CreateStrictEncoding(Encoding.GetEncoding("iso-8859-1"));
    }

    internal RtfSource Source { get; }
    internal Stack<RtfScopeFrame> Scopes { get; }
    internal RtfGroup Root { get; }
    internal Stack<RtfGroup> Groups { get; }
    internal Encoding TextEncoding { get; set; }
    internal StringBuilder VisibleText { get; } = new StringBuilder();
    internal List<RtfDiagnostic> Diagnostics { get; } = new List<RtfDiagnostic>();

    internal int UnicodeFallbackCount { get; set; } = 1;
    internal int UnicodeFallback { get; set; }
    internal int? PendingHighSurrogate { get; set; }
    internal int? PendingHighSurrogateOffset { get; set; }
    internal List<byte> PendingHexBytes { get; } = new List<byte>();

    private bool _finalized;

    internal RtfDocument Document
    {
        get
        {
            if (!_finalized)
            {
                FinalizeDocument();
            }

            return new RtfDocument(
                Root.Groups,
                Diagnostics,
                VisibleText.ToString());
        }
    }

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

    internal void FlushPendingHexBytes(int? sourceOffset)
    {
        if (PendingHexBytes.Count == 0)
        {
            return;
        }

        string decoded;
        try
        {
            decoded = TextEncoding.GetString(PendingHexBytes.ToArray());
        }
        catch (DecoderFallbackException)
        {
            decoded = "\uFFFD";
            AddDiagnostic(
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.TextDegradation,
                "Séquence hexadécimale invalide ou incomplète.",
                "La séquence est remplacée par U+FFFD.",
                RtfDiagnosticConstruction.ControlSymbol,
                sourceOffset);
        }

        PendingHexBytes.Clear();
        VisibleText.Append(decoded);
    }

    internal void AddIsolatedHighSurrogateDiagnostic(int? sourceOffset)
    {
        if (!PendingHighSurrogate.HasValue)
        {
            return;
        }

        AddDiagnostic(
            RtfDiagnosticSeverity.Error,
            RtfDiagnosticCode.TextDegradation,
            "Surrogate Unicode isolé dans la séquence \\u.",
            "Le surrogate est remplacé par U+FFFD.",
            RtfDiagnosticConstruction.Unicode,
            PendingHighSurrogateOffset ?? sourceOffset);
        PendingHighSurrogate = null;
        PendingHighSurrogateOffset = null;
    }

    internal void DrainStreamDiagnostics()
    {
        if (Source.Reader is not RtfStreamReader streamReader)
        {
            return;
        }

        foreach (var diagnostic in streamReader.DrainDiagnostics())
        {
            AddDiagnostic(
                diagnostic.Severity,
                diagnostic.Code,
                diagnostic.Message,
                diagnostic.Action,
                diagnostic.Construction,
                diagnostic.SourceOffset);
        }
    }

    private void FinalizeDocument()
    {
        FlushPendingHexBytes(null);
        AddIsolatedHighSurrogateDiagnostic(null);

        DrainStreamDiagnostics();

        var unbalanced = 0;
        var copy = new Stack<RtfGroup>(Groups);
        while (copy.Count > 1)
        {
            unbalanced++;
            copy.Pop();
        }

        if (unbalanced > 0)
        {
            AddDiagnostic(
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.UnbalancedGroup,
                "Le document RTF contient un groupe non fermé.",
                "Les données récupérables ont été conservées.",
                RtfDiagnosticConstruction.Group,
                null);
        }

        _finalized = true;
    }

    private static Encoding CreateStrictEncoding(Encoding encoding)
    {
        return Encoding.GetEncoding(
            encoding.CodePage,
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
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
