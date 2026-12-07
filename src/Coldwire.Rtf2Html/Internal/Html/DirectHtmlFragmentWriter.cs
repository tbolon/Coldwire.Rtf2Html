using System.Text;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Écrit directement un fragment HTML autorisé sur un <see cref="TextWriter"/>.
/// </summary>
/// <remarks>
/// Les piles, diagnostics et buffers appartiennent à l'instance. Une même instance n'est pas destinée aux appels concurrents.
/// Le writer fourni reste ouvert après utilisation.
/// </remarks>
internal sealed class DirectHtmlFragmentWriter : IHtmlFragmentWriter
{
    private readonly TextWriter _output;
    private readonly StringBuilder _fragment = new();
    private readonly List<HtmlDiagnostic> _diagnostics = new();
    private readonly Stack<HtmlTag> _openTags = new();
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
            WriteLiteral(tag.Close);
        }
    }

    public void WriteParagraphStart()
    {
        PushTag(HtmlTags.Paragraph);
    }

    public void WriteParagraphEnd()
    {
        PopTag(HtmlTags.Paragraph);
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

        PushTag(HtmlTags.GetHeading(level));
    }

    public void WriteHeadingEnd(int level)
    {
        if (level < 1 || level > 6)
        {
            return;
        }

        PopTag(HtmlTags.GetHeading(level));
    }

    public void WriteText(string text, HtmlTextCharacteristics characteristics)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        if (_openTags.Count > 0 &&
            (_openTags.Peek().Name is "Table" or "TableHead" or "TableBody" or "TableRow"))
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

        if ((characteristics & HtmlTextCharacteristics.Bold) != 0)
        {
            WriteLiteral(HtmlTags.Strong.Open);
        }

        if ((characteristics & HtmlTextCharacteristics.Italic) != 0)
        {
            WriteLiteral(HtmlTags.Emphasis.Open);
        }

        if ((characteristics & HtmlTextCharacteristics.Underline) != 0)
        {
            WriteLiteral(HtmlTags.Underline.Open);
        }

        WriteLiteral(encoded);

        if ((characteristics & HtmlTextCharacteristics.Underline) != 0)
        {
            WriteLiteral(HtmlTags.Underline.Close);
        }

        if ((characteristics & HtmlTextCharacteristics.Italic) != 0)
        {
            WriteLiteral(HtmlTags.Emphasis.Close);
        }

        if ((characteristics & HtmlTextCharacteristics.Bold) != 0)
        {
            WriteLiteral(HtmlTags.Strong.Close);
        }
    }

    public void WriteLineBreak()
    {
        WriteLiteral(HtmlTags.LineBreak.Empty);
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
        _openTags.Push(HtmlTags.Link);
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
            PopTag(HtmlTags.Link);
        }
    }

    public void WriteListStart(bool isOrdered)
    {
        PushTag(isOrdered ? HtmlTags.OrderedList : HtmlTags.UnorderedList);
    }

    public void WriteListEnd(bool isOrdered)
    {
        PopTag(isOrdered ? HtmlTags.OrderedList : HtmlTags.UnorderedList);
    }

    public void WriteListItemStart()
    {
        PushTag(HtmlTags.ListItem);
    }

    public void WriteListItemEnd()
    {
        PopTag(HtmlTags.ListItem);
    }

    public void WriteTableStart()
    {
        PushTag(HtmlTags.Table);
    }

    public void WriteTableEnd()
    {
        PopTag(HtmlTags.Table);
    }

    public void WriteTableRowStart()
    {
        PushTag(HtmlTags.TableRow);
    }

    public void WriteTableRowEnd()
    {
        PopTag(HtmlTags.TableRow);
    }

    public void WriteTableCellStart(bool isHeader)
    {
        PushTag(isHeader ? HtmlTags.TableHeaderCell : HtmlTags.TableCell);
    }

    public void WriteTableCellEnd(bool isHeader)
    {
        PopTag(isHeader ? HtmlTags.TableHeaderCell : HtmlTags.TableCell);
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

    private void PushTag(HtmlTag tag)
    {
        _openTags.Push(tag);
        WriteLiteral(tag.Open);
    }

    private void PopTag(HtmlTag tag)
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
        if (!string.Equals(current.Name, tag.Name, StringComparison.Ordinal))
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
        WriteLiteral(tag.Close);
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
