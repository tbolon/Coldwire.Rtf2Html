namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Représente une erreur globale empêchant l'analyse RTF de continuer.
/// </summary>
/// <remarks>
/// Cette base distingue une entrée globalement invalide ou une lecture impossible d'une anomalie locale.
/// Les anomalies locales restent disponibles dans <see cref="RtfDiagnostic"/>.
/// </remarks>
internal class RtfParseException : Exception
{
    /// <summary>
    /// Crée une erreur globale avec un message ne révélant pas le contenu RTF complet.
    /// </summary>
    /// <param name="message">Description concise de l'erreur globale.</param>
    public RtfParseException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Représente le dépassement d'une limite temporaire de taille, profondeur ou complexité.
/// </summary>
/// <remarks>
/// Les limites actuelles protègent le POC contre des allocations excessives.
/// Elles restent distinctes des limites de données finales qui seront définies avec l'API.
/// </remarks>
internal sealed class RtfLimitException : RtfParseException
{
    /// <summary>
    /// Crée une exception correspondant à une limite temporaire dépassée.
    /// </summary>
    /// <param name="message">Limite dépassée, sans exposer la source complète.</param>
    public RtfLimitException(string message)
        : base(message)
    {
    }
}
