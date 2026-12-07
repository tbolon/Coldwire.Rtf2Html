using System.Text;

namespace Coldwire.Rtf2Html.Internal;

internal sealed class DirectHtmlFragmentWriter : IHtmlFragmentWriter
{
    private readonly TextWriter _output;
    private readonly StringBuilder _fragment = new();
    private readonly List<HtmlDiagnostic> _diagnostics = new();
    private readonly Stack<string> _openTags = new();
    private readonly Stack<bool> _linkStates = new();
    private bool _documentStarted;

    internal DirectHtmlFragmentWriter(TextWriter output)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
    }

    internal IReadOnlyList<HtmlDiagnostic> Diagnostics =>
        Array.AsReadOnly(_diagnostics.ToArray());

    public HtmlFragmentResult GetResult()
    {
        return new HtmlFragmentResult(_fragment.ToString(), Diagnostics);
    }

    public void WriteDocumentStart()
    {
        _documentStarted = true;
    }

    public void WriteDocumentEnd()
    {
        if (!_documentStarted)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Error,
                HtmlDiagnosticCode.MalformedSemanticTree,
                "Fin de document sans début.",
                "La fin de document est ignorée.",
                HtmlDiagnosticConstruction.SemanticTree);
            return;
        }

        if (_openTags.Count > 0)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Error,
                HtmlDiagnosticCode.MalformedSemanticTree,
                "Le document se termine avec des balises ouvertes.",
                "Les balises ouvertes sont fermées lors de la finalisation.",
                HtmlDiagnosticConstruction.SemanticTree);
        }

        while (_openTags.Count > 0)
        {
            var tag = _openTags.Pop();
            WriteLiteral($"</{tag}>");
        }
    }

    public void WriteParagraphStart()
    {
        PushTag("p");
    }

    public void WriteParagraphEnd()
    {
        PopTag("p");
    }

    public void WriteHeadingStart(int level)
    {
        if (level < 1 || level > 6)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Error,
                HtmlDiagnosticCode.MalformedSemanticTree,
                "Niveau de titre hors limites.",
                "Le titre est omis.",
                HtmlDiagnosticConstruction.Tag);
            return;
        }

        PushTag("h" + level.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    public void WriteHeadingEnd(int level)
    {
        if (level < 1 || level > 6)
        {
            return;
        }

        PopTag("h" + level.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    public void WriteText(string text, HtmlTextCharacteristics characteristics)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        if (_openTags.Count > 0 &&
            (_openTags.Peek() == "table" ||
             _openTags.Peek() == "thead" ||
             _openTags.Peek() == "tbody" ||
             _openTags.Peek() == "tr"))
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Error,
                HtmlDiagnosticCode.MalformedSemanticTree,
                "Texte placé directement sous une structure de tableau.",
                "Le texte est omis.",
                HtmlDiagnosticConstruction.SemanticTree);
            return;
        }

        const HtmlTextCharacteristics allowedCharacteristics =
            HtmlTextCharacteristics.Bold |
            HtmlTextCharacteristics.Italic |
            HtmlTextCharacteristics.Underline;
        if ((characteristics & ~allowedCharacteristics) != 0)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Warning,
                HtmlDiagnosticCode.UnsupportedStyle,
                "Une ou plusieurs caractéristiques de texte sont non prises en charge.",
                "Les caractéristiques non prises en charge sont ignorées.",
                HtmlDiagnosticConstruction.Style);
        }

        var encoded = HtmlEncoders.EncodeText(text, out var invalidCount);
        if (invalidCount > 0)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Warning,
                HtmlDiagnosticCode.InvalidTextCharacter,
                "Un ou plusieurs caractères texte sont invalides.",
                "Les caractères sont remplacés par U+FFFD.",
                HtmlDiagnosticConstruction.Text);
        }

        if (characteristics == HtmlTextCharacteristics.None)
        {
            WriteLiteral(encoded);
            return;
        }

        var wraps = new List<string>();
        if ((characteristics & HtmlTextCharacteristics.Bold) != 0)
        {
            wraps.Add("strong");
        }

        if ((characteristics & HtmlTextCharacteristics.Italic) != 0)
        {
            wraps.Add("em");
        }

        if ((characteristics & HtmlTextCharacteristics.Underline) != 0)
        {
            wraps.Add("u");
        }

        foreach (var tag in wraps)
        {
            WriteLiteral("<" + tag + ">");
        }

        WriteLiteral(encoded);

        for (var index = wraps.Count - 1; index >= 0; index--)
        {
            WriteLiteral("</" + wraps[index] + ">");
        }
    }

    public void WriteLineBreak()
    {
        WriteLiteral("<br />");
    }

    public void WriteLinkStart(HtmlUri uri)
    {
        if (!HtmlUriValidator.TryValidate(uri, out var normalized))
        {
            _linkStates.Push(false);
            AddDiagnostic(
                HtmlDiagnosticSeverity.Warning,
                HtmlDiagnosticCode.UnsafeUri,
                "URI de lien refusée.",
                "Lien rendu sans ancre.",
                HtmlDiagnosticConstruction.Uri);
            return;
        }

        _linkStates.Push(true);
        var attribute = HtmlEncoders.EncodeAttribute(normalized ?? string.Empty, out _);
        _openTags.Push("a");
        WriteLiteral("<a href=\"" + attribute + "\">");
    }

    public void WriteLinkEnd()
    {
        if (_linkStates.Count == 0)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Error,
                HtmlDiagnosticCode.MalformedSemanticTree,
                "Fin de lien inattendue.",
                "La fin de lien est ignorée.",
                HtmlDiagnosticConstruction.SemanticTree);
            return;
        }

        var isRendered = _linkStates.Pop();
        if (isRendered)
        {
            PopTag("a");
        }
    }

    public void WriteListStart(bool isOrdered)
    {
        PushTag(isOrdered ? "ol" : "ul");
    }

    public void WriteListEnd(bool isOrdered)
    {
        PopTag(isOrdered ? "ol" : "ul");
    }

    public void WriteListItemStart()
    {
        PushTag("li");
    }

    public void WriteListItemEnd()
    {
        PopTag("li");
    }

    public void WriteTableStart()
    {
        PushTag("table");
    }

    public void WriteTableEnd()
    {
        PopTag("table");
    }

    public void WriteTableRowStart()
    {
        PushTag("tr");
    }

    public void WriteTableRowEnd()
    {
        PopTag("tr");
    }

    public void WriteTableCellStart(bool isHeader)
    {
        PushTag(isHeader ? "th" : "td");
    }

    public void WriteTableCellEnd(bool isHeader)
    {
        PopTag(isHeader ? "th" : "td");
    }

    public void WriteImage(HtmlImage image)
    {
        if (image is null)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Error,
                HtmlDiagnosticCode.ImageOmitted,
                "Image null.",
                "Image omise.",
                HtmlDiagnosticConstruction.Image);
            return;
        }

        if (!HtmlUriValidator.TryValidate(image.Uri, out var normalized) ||
            image.Uri.Context != HtmlUriContext.Image)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Warning,
                HtmlDiagnosticCode.ImageOmitted,
                "URI d'image refusée.",
                "Image omise.",
                HtmlDiagnosticConstruction.Image);
            return;
        }

        var source = HtmlEncoders.EncodeAttribute(normalized ?? string.Empty, out _);
        var alt = HtmlEncoders.EncodeAttribute(image.AltText ?? string.Empty, out var invalidCount);
        if (invalidCount > 0)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Warning,
                HtmlDiagnosticCode.InvalidTextCharacter,
                "Un ou plusieurs caractères du texte alternatif sont invalides.",
                "Le texte alternatif est encodé avec remplacement ou omission.",
                HtmlDiagnosticConstruction.Attribute);
        }

        WriteLiteral("<img src=\"" + source + "\" alt=\"" + alt + "\" />");
    }

    public void WriteDiagnosticReplacement(string replacement)
    {
        if (replacement is null)
        {
            throw new ArgumentNullException(nameof(replacement));
        }

        var encoded = HtmlEncoders.EncodeText(replacement, out var invalidCount);
        if (invalidCount > 0)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Warning,
                HtmlDiagnosticCode.InvalidTextCharacter,
                "Un remplacement contient des caractères invalides.",
                "Les caractères sont remplacés par U+FFFD.",
                HtmlDiagnosticConstruction.Text);
        }

        WriteLiteral(encoded);
    }

    private void PushTag(string tag)
    {
        _openTags.Push(tag);
        WriteLiteral("<" + tag + ">");
    }

    private void PopTag(string tag)
    {
        if (_openTags.Count == 0)
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Error,
                HtmlDiagnosticCode.MalformedSemanticTree,
                "Fin de balise inattendue.",
                "La fin de balise est ignorée.",
                HtmlDiagnosticConstruction.SemanticTree);
            return;
        }

        var current = _openTags.Peek();
        if (!string.Equals(current, tag, StringComparison.Ordinal))
        {
            AddDiagnostic(
                HtmlDiagnosticSeverity.Error,
                HtmlDiagnosticCode.MalformedSemanticTree,
                "Fin de balise déséquilibrée.",
                "La fermeture précédente est ignorée.",
                HtmlDiagnosticConstruction.SemanticTree);
            return;
        }

        _openTags.Pop();
        WriteLiteral("</" + tag + ">");
    }

    private void WriteLiteral(string value)
    {
        _fragment.Append(value);
        _output.Write(value);
    }

    private void AddDiagnostic(
        HtmlDiagnosticSeverity severity,
        HtmlDiagnosticCode code,
        string message,
        string action,
        HtmlDiagnosticConstruction construction)
    {
        _diagnostics.Add(new HtmlDiagnostic(
            severity,
            code,
            message,
            action,
            construction,
            null));
    }
}
