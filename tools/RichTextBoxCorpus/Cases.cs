using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace RichTextBoxCorpus;

/// <summary>Un document à fabriquer et le texte visible attendu (\n entre paragraphes).</summary>
internal sealed record Case(string Name, Action<RichTextBox>? Build, string Expected, Func<string>? Source = null);

internal static class Cases
{
    // Contenu entièrement inventé.
    private const string Lorem = "Le renard brun saute par-dessus le chien paresseux. ";

    internal static string RenderWithControl(Case testCase)
    {
        // Un contrôle neuf par cas : pas de contamination entre documents.
        using var box = new RichTextBox { DetectUrls = true };
        box.CreateControl();
        testCase.Build!(box);
        return box.Rtf ?? string.Empty;
    }

    private static void Add(RichTextBox box, string text, FontStyle? style = null, string? family = null,
        float? size = null, Color? color = null, HorizontalAlignment? align = null)
    {
        box.Select(box.TextLength, 0);
        var baseFont = box.Font;
        box.SelectionFont = new Font(family ?? baseFont.FontFamily.Name, size ?? baseFont.Size, style ?? FontStyle.Regular);
        box.SelectionColor = color ?? Color.Black;
        if (align != null) box.SelectionAlignment = align.Value;
        box.SelectedText = text;
    }

    private static Case Simple(string name, string text, Action<RichTextBox>? build = null) =>
        new(name, box => { if (build != null) build(box); else Add(box, text); }, text);

    internal static IEnumerable<Case> All()
    {
        yield return Simple("texte-simple", "Bonjour le monde");

        yield return new("styles-combines", box =>
        {
            Add(box, "gras", FontStyle.Bold); Add(box, " ");
            Add(box, "italique", FontStyle.Italic); Add(box, " ");
            Add(box, "souligné", FontStyle.Underline); Add(box, " ");
            Add(box, "barré", FontStyle.Strikeout); Add(box, " ");
            Add(box, "gras-italique", FontStyle.Bold | FontStyle.Italic); Add(box, " ");
            Add(box, "tout", FontStyle.Bold | FontStyle.Italic | FontStyle.Underline | FontStyle.Strikeout);
            Add(box, "\nsuite normale");
        }, "gras italique souligné barré gras-italique tout\nsuite normale");

        yield return new("tailles-polices", box =>
        {
            Add(box, "petit", size: 8); Add(box, " ");
            Add(box, "grand", size: 28); Add(box, " ");
            Add(box, "Times", family: "Times New Roman"); Add(box, " ");
            Add(box, "Courier", family: "Courier New", size: 11.5f); Add(box, " ");
            Add(box, "Segoe", family: "Segoe UI", size: 14, style: FontStyle.Bold);
        }, "petit grand Times Courier Segoe");

        yield return new("couleurs", box =>
        {
            Add(box, "rouge ", color: Color.Red);
            Add(box, "vert ", color: Color.FromArgb(0, 128, 0));
            Add(box, "bleu", color: Color.FromArgb(12, 34, 200));
            box.Select(0, 5);
            box.SelectionBackColor = Color.Yellow;
        }, "rouge vert bleu");

        yield return new("alignements", box =>
        {
            Add(box, "gauche", align: HorizontalAlignment.Left); Add(box, "\n");
            Add(box, "centre", align: HorizontalAlignment.Center); Add(box, "\n");
            Add(box, "droite", align: HorizontalAlignment.Right);
        }, "gauche\ncentre\ndroite");

        yield return new("puces", box =>
        {
            Add(box, "Avant la liste\n");
            box.SelectionBullet = true;
            Add(box, "premier point\ndeuxième point\ntroisième point\n");
            box.SelectionBullet = false;
            Add(box, "Après la liste");
        }, "Avant la liste\n·\tpremier point\n·\tdeuxième point\n·\ttroisième point\nAprès la liste");

        yield return new("puces-indent-formats", box =>
        {
            box.BulletIndent = 30;
            box.SelectionBullet = true;
            Add(box, "gras ", FontStyle.Bold); Add(box, "puis italique", FontStyle.Italic);
            Add(box, "\nsecond\n", color: Color.Red);
            box.SelectionBullet = false;
        }, "·\tgras puis italique\n·\tsecond\n");

        yield return new("retraits", box =>
        {
            box.SelectionIndent = 40; Add(box, "retrait gauche\n");
            box.SelectionHangingIndent = 30; Add(box, "retrait suspendu\n");
            box.SelectionIndent = 0; box.SelectionHangingIndent = 0; box.SelectionRightIndent = 60;
            Add(box, "retrait droit\n");
            box.SelectionRightIndent = 0; Add(box, "normal");
        }, "retrait gauche\nretrait suspendu\nretrait droit\nnormal");

        yield return new("tabulations", box =>
        {
            box.SelectionTabs = new[] { 100, 200, 300 };
            Add(box, "a\tb\tc\td\n\tdébut tab\nfin tab\t");
        }, "a\tb\tc\td\n\tdébut tab\nfin tab\t");

        yield return Simple("espaces-multiples", "a  b   c    d\n   début\nfin   \n  \n x");

        yield return Simple("sauts-paragraphes-vides", "un\n\n\ndeux\n\n", null);

        yield return new("paragraphes-vides-finals", box => Add(box, "texte\n\n\n"), "texte\n\n\n");

        yield return Simple("accents-francais",
            "Élève à l'école : « cœur », où ça ? Être ou ne pas être — ñ ç ü ï ÿ æ Œ € ™ © ® ° … ‘x’ “y”");

        yield return Simple("polonais", "Zażółć gęślą jaźń. ĄĆĘŁŃÓŚŹŻ ąćęłńóśźż");
        yield return Simple("tcheque", "Příliš žluťoučký kůň úpěl ďábelské ódy. ĚŠČŘŽÝÁÍÉ ŤŇ");
        yield return Simple("grec", "Γειά σου κόσμε. Ελληνικά ΑΒΓΔ αβγδ ά έ ή ί ό ύ ώ");
        yield return Simple("cyrillique", "Привет, мир. Съешь ещё этих мягких французских булок. ЁЖЩЮЯ");
        yield return Simple("turc", "Çok güzel İstanbul. ığ şŞ ğĞ öÖ üÜ çÇ İıIi");
        yield return Simple("japonais", "こんにちは世界。日本語のテキスト。カタカナ 漢字");
        yield return Simple("hebreu-arabe", "שלום עולם مرحبا بالعالم");
        yield return Simple("langues-melangees", "Fr é, Pl ł, Cs ř, Gr ω, Ru Ж, Tr ş, Ja 語, fin.");

        yield return new("langues-formats", box =>
        {
            Add(box, "Gras Ł", FontStyle.Bold, "Arial"); Add(box, " ");
            Add(box, "Ж italique", FontStyle.Italic, "Times New Roman"); Add(box, " ");
            Add(box, "語", family: "MS Gothic"); Add(box, " ");
            Add(box, "ω", color: Color.Blue);
        }, "Gras Ł Ж italique 語 ω");

        yield return new("emoji-hors-bmp", box =>
            Add(box, "😀 👍🏽 🇫🇷 texte 𝔘𝔫𝔦 𠮷 fin", family: "Segoe UI Emoji"), "😀 👍🏽 🇫🇷 texte 𝔘𝔫𝔦 𠮷 fin");

        yield return Simple("emoji-police-defaut", "😀 ça va ? 👍 𠮷");

        yield return Simple("symboles-rtf", @"{ } \ \\ {\rtf1\ansi} \par \b gras \'e9 \u1234? 100%");

        // RichEdit transforme U+2028, U+000B et U+000C en sauts de ligne ou de page : le texte attendu les suit.
        yield return new("caracteres-speciaux", box =>
            Add(box, "nbsp:a\u00A0b shy:a\u00ADb zwj:a\u200Db em:a\u2003b nnbsp:a\u202Fb comb:e\u0301 rlm:a\u200Fb ls:a\u2028b vt:a\u000Bb ff:a\u000Cb tab:a\tb"),
            "nbsp:a\u00A0b shy:a\u00ADb zwj:a\u200Db em:a\u2003b nnbsp:a\u202Fb comb:e\u0301 rlm:a\u200Fb ls:a\nb vt:a\nb ff:a\nb tab:a\tb");

        yield return new("liens", box =>
        {
            Add(box, "Voir https://example.org/chemin?x=1&y=2 et www.example.org ensuite.\nLien : ");
            box.SelectedRtf = @"{\rtf1\ansi{\field{\*\fldinst{HYPERLINK ""https://example.org/page""}}{\fldrslt{texte du lien}}}}";
            Add(box, " fin");
        }, "Voir https://example.org/chemin?x=1&y=2 et www.example.org ensuite.\nLien : texte du lien fin");

        yield return Simple("html-dans-texte", "<b>pas gras</b> & <script>alert(1)</script> &amp; \"q\" 'a'");

        yield return new("exposant-indice", box =>
        {
            Add(box, "x");
            box.Select(box.TextLength, 0); box.SelectionCharOffset = 6; Add(box, "2");
            box.SelectionCharOffset = 0; Add(box, " H");
            box.SelectionCharOffset = -6; Add(box, "2");
            box.SelectionCharOffset = 0; Add(box, "O");
        }, "x2 H2O");

        yield return new("police-symbol", box =>
            Add(box, "α→β ≤ ≥ ∑ ∞ ♥ ☺ ✓", family: "Segoe UI Symbol"), "α→β ≤ ≥ ∑ ∞ ♥ ☺ ✓");

        yield return new("mixte-complet", box =>
        {
            Add(box, "Titre du compte rendu\n", FontStyle.Bold, "Arial", 18, Color.DarkBlue, HorizontalAlignment.Center);
            Add(box, "Réunion n° 3 — Łódź, 12 mars. ", align: HorizontalAlignment.Left);
            Add(box, "Important", FontStyle.Bold | FontStyle.Underline, color: Color.Red);
            Add(box, " : ça marche.\n");
            box.SelectionBullet = true;
            Add(box, "premier\tavec tab\nsecond   avec espaces\n");
            box.SelectionBullet = false;
            Add(box, "\nfin 😀 {accolades} \\ слово");
        }, "Titre du compte rendu\nRéunion n° 3 — Łódź, 12 mars. Important : ça marche.\n·\tpremier\tavec tab\n·\tsecond   avec espaces\n\nfin 😀 {accolades} \\ слово");

        var longCase = LongText("long-texte", 1500);
        yield return longCase;
        yield return LongText("long-texte-xl", 8000);
        yield return Repeated("long-texte-xxl", longCase, 20); // ~6 Mio : assez pour atteindre la limite de jetons

        foreach (var c in Pasted()) yield return c;
    }

    /// <summary>Répète le corps d'un document déjà fabriqué : bien plus rapide que de le saisir dans le contrôle.</summary>
    private static Case Repeated(string name, Case source, int times)
    {
        // Génération différée : rien n'est construit si le cas est filtré.
        string Generate()
        {
            var rtf = RenderWithControl(source);
            var start = rtf.IndexOf(@"\pard", StringComparison.Ordinal);
            var end = rtf.LastIndexOf('}');
            var body = rtf.Substring(start, end - start);
            var builder = new StringBuilder(rtf.Substring(0, start));
            for (var i = 0; i < times; i++) builder.Append(body.TrimEnd());
            builder.Append(rtf, end, rtf.Length - end);
            return builder.ToString();
        }

        return new(name, null, string.Join("\n", Enumerable.Repeat(source.Expected, times)), Generate);
    }

    private static Case LongText(string name, int count)
    {
        var expected = new StringBuilder();
        for (var i = 0; i < count; i++)
        {
            expected.Append($"Paragraphe {i} : ").Append(Lorem).Append("Éléphant à l'œuvre, Łódź, слово. ").Append("fin\n");
        }

        var text = expected.ToString();
        return new(name, box =>
        {
            // Mise en forme alternée, comme un document réellement édité.
            for (var i = 0; i < count; i++)
            {
                Add(box, $"Paragraphe {i} : ", i % 3 == 0 ? FontStyle.Bold : FontStyle.Regular);
                Add(box, Lorem, i % 5 == 0 ? FontStyle.Italic : FontStyle.Regular, color: i % 7 == 0 ? Color.Red : Color.Black);
                Add(box, "Éléphant à l'œuvre, Łódź, слово. ", FontStyle.Underline);
                Add(box, i == count - 1 ? "fin" : "fin\n");
            }
        }, text.TrimEnd('\n'));
    }

    /// <summary>Contenu riche « collé » : RTF de type Word fabriqué, injecté via SelectedRtf, puis relu via Rtf.</summary>
    private static IEnumerable<Case> Pasted()
    {
        foreach (var (name, rtf, expected) in WordLikeRtf.Samples)
        {
            // RichEdit ne gère ni les notes de bas de page, ni les pages de code absentes : seul le RTF direct est pertinent.
            if (name is not ("note-bas-page" or "page-de-code-1250" or "uc-variantes"))
            {
                yield return new("collage-" + name, box =>
                {
                    box.Select(box.TextLength, 0);
                    box.SelectedRtf = rtf;
                }, expected + "\n"); // le \par final du collage ajoute un paragraphe après le paragraphe vide initial
            }

            // Le même RTF fourni directement, sans passer par le contrôle.
            yield return new("direct-" + name, null, expected, () => rtf);
        }
    }
}
