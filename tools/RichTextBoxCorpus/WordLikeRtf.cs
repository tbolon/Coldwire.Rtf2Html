namespace RichTextBoxCorpus;

/// <summary>RTF inventé qui imite la forme de ce qu'un traitement de texte place dans le presse-papiers.</summary>
internal static class WordLikeRtf
{
    private const string Header =
        @"{\rtf1\ansi\ansicpg1252\deff0\nouicompat\deflang1036" +
        @"{\fonttbl{\f0\fswiss\fprq2\fcharset0 Calibri;}{\f1\froman\fprq2\fcharset0 Times New Roman;}{\f2\fmodern\fcharset0 Courier New;}{\f3\fnil\fcharset2 Symbol;}}" +
        @"{\colortbl ;\red255\green0\blue0;\red0\green112\blue192;}" +
        @"{\stylesheet{\s0 Normal;}{\s1\sbasedon0\snext0 heading 1;}{\*\cs10 Default Paragraph Font;}}" +
        @"{\info{\title Document inventé}{\author Auteur fictif}}";

    internal static readonly (string Name, string Rtf, string Expected)[] Samples =
    [
        ("titres-styles", Header +
            @"\pard\s1\sb240\sa120\keepn\f0\fs32\b Titre principal\b0\par" +
            @"\pard\s0\sa200\sl276\slmult1\f0\fs22 Un paragraphe avec du \b gras\b0 , de l'\i italique\i0  et du \cf1 rouge\cf0 .\par" +
            @"\pard\qj\f1 Texte justifi\'e9 avec accents : \'e9\'e8\'e0\'e7\u339?\u8364?.\par}",
         "Titre principal\nUn paragraphe avec du gras, de l'italique et du rouge.\nTexte justifié avec accents : éèàçœ€."),

        ("liste-word", Header +
            @"{\*\listtable{\list\listtemplateid1\listsimple1{\listlevel\levelnfc23\leveljc0\levelstartat1{\leveltext\'01\u-3913 ?;}{\levelnumbers;}\f3\fi-360\li720}\listid1}}" +
            @"{\*\listoverridetable{\listoverride\listid1\listoverridecount0\ls1}}" +
            @"\pard\f0 Avant\par" +
            @"\pard{\listtext\f3\'b7\tab}\ls1\ilvl0\fi-360\li720 premier élément\par" +
            @"{\listtext\f3\'b7\tab}\ls1\ilvl0\fi-360\li720 deuxième élément\par" +
            @"\pard Après\par}",
         "Avant\n·\tpremier élément\n·\tdeuxième élément\nAprès"),

        ("liste-numerotee", Header +
            @"\pard{\pntext\f0 1.\tab}{\*\pn\pnlvlbody\pnf0\pnindent0\pnstart1\pndec{\pntxta.}}\fi-360\li720 un\par" +
            @"{\pntext\f0 2.\tab}\fi-360\li720 deux\par\pard fin\par}",
         "1.\tun\n2.\tdeux\nfin"),

        ("tableau", Header +
            @"\trowd\trgaph108\trleft-108\clbrdrt\brdrs\clbrdrl\brdrs\clbrdrb\brdrs\clbrdrr\brdrs\cellx3000\clbrdrt\brdrs\cellx6000" +
            @"\pard\intbl Cellule A1\cell Cellule B1\cell\row" +
            @"\trowd\trgaph108\trleft-108\cellx3000\cellx6000" +
            @"\pard\intbl\b A2\b0\cell B2 avec \i italique\i0\cell\row" +
            @"\pard Après le tableau\par}",
         "Cellule A1\tCellule B1\t\nA2\tB2 avec italique\t\nAprès le tableau"),

        ("lien-champ", Header +
            @"\pard Voir {\field{\*\fldinst{HYPERLINK ""https://example.org/doc""}}{\fldrslt{\cs10\ul\cf2 le document}}}\f0  puis fin.\par}",
         "Voir le document puis fin."),

        ("champs-pages", Header +
            @"\pard Page {\field{\*\fldinst PAGE}{\fldrslt 1}} sur {\field{\*\fldinst NUMPAGES}{\fldrslt 3}}.\par}",
         "Page 1 sur 3."),

        ("note-bas-page", Header +
            @"\pard Texte{\super\chftn{\footnote\pard\plain\s0 {\super\chftn} Note de bas de page inventée.}} suite.\par}",
         // La note est un contenu séparé ; on exige au moins que le texte du corps reste intact.
         "Texte Note de bas de page inventée. suite."),

        ("image-et-texte", Header +
            @"\pard Avant {\pict\pngblip\picw1\pich1\picwgoal15\pichgoal15 " +
            @"89504e470d0a1a0a0000000d49484452000000010000000108060000001f15c4890000000d49444154789c6360f8cfc0f01f0005000201e221bc330000000049454e44ae426082}" +
            @" après.\par}",
         "Avant  après."),

        ("police-unicode-ucn", @"{\rtf1\ansi\ansicpg1252\uc1\deff0{\fonttbl{\f0\fnil Arial;}}\pard " +
            @"Polonais \u322?\u243?d\u378? ; grec \u949?\u955?\u955?\u940?\u948?\u945?; emoji \u-10179?\u-8704?; ja \u26085?\u26412?.\par}",
         "Polonais łódź ; grec ελλάδα; emoji 😀; ja 日本."),

        ("uc-variantes", @"{\rtf1\ansi\ansicpg1252\uc2\deff0{\fonttbl{\f0\fnil Arial;}}\pard " +
            @"a\u233??b \uc0\u233c \uc1\u233?d \'e9 \u-10179 ?\u-8704 ?e\par}",
         "aéb éc éd é 😀e"),

        ("jeux-de-caracteres-ansi", @"{\rtf1\ansi\ansicpg1252\deff0{\fonttbl{\f0\fnil\fcharset0 Arial;}{\f1\fnil\fcharset128 MS Gothic;}" +
            @"{\f2\fnil\fcharset204 Arial;}{\f3\fnil\fcharset161 Arial;}{\f4\fnil\fcharset162 Arial;}{\f5\fnil\fcharset238 Arial;}{\f6\fnil\fcharset2 Wingdings;}}\pard " +
            @"\f1\'82\'b1\'82\'f1\'82\'c9\'82\'bf\'82\'cd\f0  / \f2\'cf\'f0\'e8\'e2\'e5\'f2\f0  / \f3\'c3\'e5\'e9\'dc\f0  / \f4\'dd\'f0\f0  / \f5\'a3\'f3\'bf\f0  fin\par}",
         "こんにちは / Привет / Γειά / İğ / Łóż fin"),

        ("page-de-code-1250", @"{\rtf1\ansi\ansicpg1250\deff0{\fonttbl{\f0\fnil Arial;}}\pard " +
            @"za\'bf\'f3\'b3\'e6 g\'ea\'9cl\'b9\par}",
         "zażółć gęślą"),
    ];
}
