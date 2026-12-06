using System.Text;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Normalise les trois formes d'entrée prises en charge avant l'analyse RTF.
/// </summary>
/// <remarks>
/// Un <see cref="TextReader"/> représente du texte déjà décodé.
/// Les informations binaires qui exigeraient les octets originaux ne sont pas reconstituables.
///
/// Un <see cref="Stream"/> conserve les pages de code, les apostrophes hexadécimales et les payloads <c>\binN</c>.
/// La source fournie n'est jamais disposée.
/// </remarks>
internal sealed class RtfSource
{
    /// <summary>
    /// Construit une source RTF à partir d'une chaîne déjà disponible en mémoire.
    /// </summary>
    /// <param name="rtf">Contenu RTF textuel. La chaîne doit être non null.</param>
    /// <exception cref="ArgumentNullException"><paramref name="rtf"/> est null.</exception>
    public RtfSource(string rtf)
    {
        if (rtf is null)
        {
            throw new ArgumentNullException(nameof(rtf));
        }
        Reader = new StringReader(rtf);
    }

    /// <summary>
    /// Construit une source à partir d'un texte déjà décodé.
    /// </summary>
    /// <param name="reader">Lecteur exposant le texte RTF. Il reste ouvert.</param>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> est null.</exception>
    public RtfSource(TextReader reader)
    {
        if (reader is null)
        {
            throw new ArgumentNullException(nameof(reader));
        }
        Reader = reader;
    }

    /// <summary>
    /// Construit une source binaire à partir d'un flux.
    /// </summary>
    /// <param name="stream">Flux contenant les octets RTF. Il reste ouvert.</param>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> est null.</exception>
    /// <remarks>
    /// Ce constructeur choisit <see cref="RtfStreamReader"/> au lieu de lire directement le flux en chaîne.
    /// Cette séparation conserve les frontières multioctets et les changements d'encodage.
    /// </remarks>
    public RtfSource(Stream stream)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }
        Reader = new RtfStreamReader(stream);
    }

    /// <summary>
    /// Fournit le lecteur normalisé utilisé par le lexer.
    /// </summary>
    /// <remarks>
    /// Pour un flux, il s'agit d'un adaptateur qui conserve les octets bruts.
    /// Pour une chaîne ou un <see cref="TextReader"/>, il s'agit du texte déjà décodé.
    /// </remarks>
    internal TextReader Reader { get; }
}
