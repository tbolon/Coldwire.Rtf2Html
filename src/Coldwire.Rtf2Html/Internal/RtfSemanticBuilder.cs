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

        _run.Append(text);
        _visibleText.Append(text);
    }

    internal void AppendLineBreak()
    {
        FlushRun();
        _inlines.Add(new HtmlLineBreak());
        _visibleText.Append('\n');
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
