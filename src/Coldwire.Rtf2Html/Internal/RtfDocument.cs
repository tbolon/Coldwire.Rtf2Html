namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Contient le contenu sémantique, le texte visible récupéré et les diagnostics locaux.
/// </summary>
internal sealed class RtfDocument
{
    /// <summary>
    /// Initialise un document interne à partir de ses diagnostics et de son texte visible.
    /// </summary>
    /// <param name="diagnostics">Anomalies locales observables.</param>
    /// <param name="visibleText">Texte visible récupéré dans l'ordre des jetons.</param>
    /// <param name="content">Paragraphes et styles destinés au writer HTML.</param>
    internal RtfDocument(
        IReadOnlyList<RtfDiagnostic> diagnostics,
        string visibleText,
        HtmlDocument content)
    {
        Diagnostics = diagnostics?.ToArray() ?? throw new ArgumentNullException(nameof(diagnostics));
        VisibleText = visibleText;
        Content = content ?? throw new ArgumentNullException(nameof(content));
    }

    /// <summary>Anomalies récupérables collectées pendant l'analyse.</summary>
    internal IReadOnlyList<RtfDiagnostic> Diagnostics { get; }
    /// <summary>Texte visible obtenu après application des règles de récupération.</summary>
    internal string VisibleText { get; }
    /// <summary>Modèle sémantique du document.</summary>
    internal HtmlDocument Content { get; }
}
