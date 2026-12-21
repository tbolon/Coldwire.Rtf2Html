namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Représente une erreur globale empêchant l'analyse RTF de continuer.
/// </summary>
/// <remarks>
/// Cette base distingue une entrée globalement invalide ou une lecture impossible d'une anomalie locale.
/// Les anomalies locales restent disponibles dans <see cref="RtfDiagnostic"/>.
/// </remarks>
/// <remarks>
/// Crée une erreur globale avec un message ne révélant pas le contenu RTF complet.
/// </remarks>
/// <param name="message">Description concise de l'erreur globale.</param>
/// <param name="innerException">Erreur d'origine, le cas échéant.</param>
internal class RtfParseException(string message, Exception? innerException = null) : RtfConversionException(message, innerException)
{
}

/// <summary>
/// Représente une erreur d'entrée/sortie pendant la lecture de la source.
/// </summary>
/// <param name="message">Description concise de l'erreur.</param>
/// <param name="innerException">Erreur d'entrée/sortie d'origine.</param>
internal sealed class RtfIoException(string message, Exception innerException) : RtfParseException(message, innerException)
{
}

/// <summary>
/// Représente le dépassement d'une limite temporaire de taille, profondeur ou complexité.
/// </summary>
/// <remarks>
/// Les limites actuelles protègent le POC contre des allocations excessives.
/// Elles restent distinctes des limites de données finales qui seront définies avec l'API.
/// </remarks>
/// <remarks>
/// Crée une exception correspondant à une limite temporaire dépassée.
/// </remarks>
/// <param name="message">Limite dépassée, sans exposer la source complète.</param>
internal sealed class RtfLimitException(string message) : RtfParseException(message)
{
}

/// <summary>
/// Représente un diagnostic strict sélectionné qui stoppe immédiatement la conversion.
/// </summary>
/// <remarks>
/// Initialise une exception stricte à partir du diagnostic sélectionné.
/// </remarks>
/// <param name="diagnostic">Diagnostic ayant provoqué l'arrêt.</param>
internal sealed class RtfStrictModeException(RtfDiagnostic diagnostic) : RtfParseException("Une anomalie RTF sélectionnée en mode strict a été détectée.")
{

    /// <summary>Diagnostic strict ayant provoqué l'arrêt.</summary>
    internal RtfDiagnostic Diagnostic { get; } = diagnostic;
}
