namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Définit les commandes internes de rendu d'un fragment HTML sans accepter de HTML brut ni CSS arbitraire.
/// </summary>
/// <remarks>
/// Chaque implémentation applique l'allowlist et l'encodage contextuel indépendamment du modèle sémantique RTF.
/// </remarks>
internal interface IHtmlFragmentWriter
{
    HtmlFragmentResult GetResult();
    void WriteDocumentStart();
    void WriteDocumentEnd();
    void WriteParagraphStart();
    void WriteParagraphEnd();
    void WriteHeadingStart(int level);
    void WriteHeadingEnd(int level);
    void WriteText(string text, HtmlTextCharacteristics characteristics);
    void WriteLineBreak();
    void WriteLinkStart(HtmlUri uri);
    void WriteLinkEnd();
    void WriteListStart(bool isOrdered);
    void WriteListEnd(bool isOrdered);
    void WriteListItemStart();
    void WriteListItemEnd();
    void WriteTableStart();
    void WriteTableEnd();
    void WriteTableRowStart();
    void WriteTableRowEnd();
    void WriteTableCellStart(bool isHeader);
    void WriteTableCellEnd(bool isHeader);
    void WriteImage(HtmlImage image);
    void WriteDiagnosticReplacement(string replacement);
}
