using System;
using System.Collections.Generic;

namespace Coldwire.Rtf2Html.Internal;

internal interface IRtfTokenHandler
{
    void Handle(RtfParserContext context, RtfToken token);
}

internal sealed class RtfTokenHandlerRegistry
{
    private readonly Dictionary<string, IRtfTokenHandler> _controlWords =
        new Dictionary<string, IRtfTokenHandler>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<char, IRtfTokenHandler> _controlSymbols =
        new Dictionary<char, IRtfTokenHandler>();
    private readonly Dictionary<RtfTokenKind, IRtfTokenHandler> _fallbacks =
        new Dictionary<RtfTokenKind, IRtfTokenHandler>();

    internal RtfTokenHandlerRegistry()
    {
    }

    internal void RegisterControlWord(string name, IRtfTokenHandler handler)
    {
        _controlWords[name] = handler ?? throw new ArgumentNullException(nameof(handler));
    }

    internal void RegisterControlSymbol(char symbol, IRtfTokenHandler handler)
    {
        _controlSymbols[symbol] = handler ?? throw new ArgumentNullException(nameof(handler));
    }

    internal void RegisterTokenKind(RtfTokenKind kind, IRtfTokenHandler handler)
    {
        _fallbacks[kind] = handler ?? throw new ArgumentNullException(nameof(handler));
    }

    internal IRtfTokenHandler Resolve(RtfToken token)
    {
        if (token is RtfControlWordToken controlWord &&
            _controlWords.TryGetValue(controlWord.Name, out var controlWordHandler))
        {
            return controlWordHandler;
        }

        if (token is RtfControlSymbolToken controlSymbol &&
            _controlSymbols.TryGetValue(controlSymbol.Symbol, out var controlSymbolHandler))
        {
            return controlSymbolHandler;
        }

        if (_fallbacks.TryGetValue(token.Kind, out var fallbackHandler))
        {
            return fallbackHandler;
        }

        throw new InvalidOperationException(
            "Aucun handler RTF enregistré pour le type de token " + token.Kind + ".");
    }
}
