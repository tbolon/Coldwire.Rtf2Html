using System.Text;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Construit les paragraphes et les runs au fil de la lecture RTF, sans AST intermédiaire.
/// </summary>
internal sealed class RtfSemanticBuilder
{
    private readonly List<HtmlBlock> _blocks = [];
    private readonly List<HtmlInline> _inlines = [];
    private readonly StringBuilder _run = new();
    private readonly StringBuilder _visibleText = new();
    private HtmlTextCharacteristics _runCharacteristics;
    private bool _collapsesNextSpace = true;
    private bool _afterCarriageReturn;

    /// <summary>Texte brut ajouté, chaque rupture étant représentée par un saut de ligne.</summary>
    internal string VisibleText => _visibleText.ToString();

    internal void Append(string text, HtmlTextCharacteristics characteristics)
    {
        if (text.Length == 0)
        {
            return;
        }

        if (characteristics != _runCharacteristics)
        {
            FlushRun();
            _runCharacteristics = characteristics;
        }

        foreach (var character in text)
        {
            AppendCharacter(character);
        }

        _visibleText.Append(text);
    }

    internal void AppendLineBreak()
    {
        AddLineBreak();
        _visibleText.Append('\n');
    }

    /// <summary>Ajoute un caractère en gardant visibles les blancs que le HTML réduirait.</summary>
    private void AppendCharacter(char character)
    {
        var afterCarriageReturn = _afterCarriageReturn;
        _afterCarriageReturn = character == '\r';

        switch (character)
        {
            case '\n' when afterCarriageReturn:
                break;
            case '\r':
            case '\n':
                AddLineBreak();
                break;
            case '\t':
                _run.Append('\u00A0', 4);
                _collapsesNextSpace = false;
                break;
            case ' ':
                _run.Append(_collapsesNextSpace ? '\u00A0' : ' ');
                _collapsesNextSpace = true;
                break;
            default:
                _run.Append(character);
                _collapsesNextSpace = false;
                break;
        }
    }

    private void AddLineBreak()
    {
        FlushRun();
        _inlines.Add(new HtmlLineBreak());
        _collapsesNextSpace = true;
    }

    internal void EndParagraph()
    {
        FlushRun();

        // Un paragraphe vide garde sa ligne blanche.
        if (_inlines.Count == 0)
        {
            _inlines.Add(new HtmlLineBreak());
        }

        AddParagraph();
        _collapsesNextSpace = true;
        _visibleText.Append('\n');
    }

    /// <summary>Termine le document sans ajouter de paragraphe vide après le dernier <c>\par</c>.</summary>
    internal HtmlDocument Build()
    {
        FlushRun();
        if (_inlines.Count > 0)
        {
            AddParagraph();
        }

        return new HtmlDocument(_blocks);
    }

    private void AddParagraph()
    {
        _blocks.Add(new HtmlParagraph(_inlines));
        _inlines.Clear();
    }

    private void FlushRun()
    {
        if (_run.Length == 0)
        {
            return;
        }

        var text = new HtmlText(_run.ToString());
        _inlines.Add(_runCharacteristics == HtmlTextCharacteristics.None
            ? text
            : new HtmlRun([text], _runCharacteristics));
        _run.Clear();
    }
}
