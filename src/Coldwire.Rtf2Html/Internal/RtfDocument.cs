using System;
using System.Collections.Generic;
using System.Linq;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Contient le texte visible récupéré et les diagnostics locaux.
/// </summary>
internal sealed class RtfDocument
{
    /// <summary>
    /// Initialise un document interne à partir de ses diagnostics et de son texte visible.
    /// </summary>
    /// <param name="diagnostics">Anomalies locales observables.</param>
    /// <param name="visibleText">Texte visible récupéré dans l'ordre des jetons.</param>
    internal RtfDocument(
        IReadOnlyList<RtfDiagnostic> diagnostics,
        string visibleText)
    {
        Diagnostics = diagnostics?.ToArray() ?? throw new ArgumentNullException(nameof(diagnostics));
        VisibleText = visibleText;
    }

    /// <summary>Anomalies récupérables collectées pendant l'analyse.</summary>
    internal IReadOnlyList<RtfDiagnostic> Diagnostics { get; }
    /// <summary>Texte visible obtenu après application des règles de récupération.</summary>
    internal string VisibleText { get; }
}
