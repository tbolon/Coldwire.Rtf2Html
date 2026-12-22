using Xunit;

namespace Coldwire.Rtf2Html;

/// <summary>
/// RTF tel que le contrôle RichTextBox (Riched20 10.0) l'a produit à partir de textes inventés,
/// via l'outil <c>tools/RichTextBoxCorpus</c>.
/// </summary>
public sealed class RichEditOutputTests
{
    /// <summary>Jeux de caractères changeant d'une police à l'autre au milieu d'un mot.</summary>
    private const string Polish =
        @"{\rtf1\ansi\ansicpg1252\deff0\nouicompat\deflang1036{\fonttbl{\f0\fnil Segoe UI;}{\f1\fnil\fcharset238 Segoe UI;}{\f2\fnil\fcharset0 Segoe UI;}}
{\colortbl ;\red0\green0\blue0;}
{\*\generator Riched20 10.0.26100}\viewkind4\uc1 
\pard\cf1\f0\fs18 Za\f1\'bf\f2\'f3\f1\'b3\'e6 g\'ea\'9cl\'b9 ja\'9f\'f1. \'a5\'c6\'ca\'a3\'d1\f2\'d3\f1\'8c\'8f\'af \'b9\'e6\'ea\'b3\'f1\f2\'f3\f1\'9c\'9f\'bf\cf0\f0\par
}";

    /// <summary>Octets doubles (Shift-JIS et GBK) qui alternent avec du texte occidental.</summary>
    private const string Japanese =
        @"{\rtf1\ansi\ansicpg1252\deff0\nouicompat\deflang1036{\fonttbl{\f0\fnil\fcharset128 Yu Gothic;}{\f1\fswiss\fcharset134 Microsoft YaHei;}{\f2\fswiss\fcharset0 Calibri;}{\f3\fnil Segoe UI;}}
{\colortbl ;\red0\green0\blue0;}
{\*\generator Riched20 10.0.26100}\viewkind4\uc1 
\pard\cf1\f0\fs18\'82\'b1\'82\'f1\'82\'c9\'82\'bf\'82\'cd\'90\'a2\'8a\'45\f1\'a1\'a3\'c8\'d5\'b1\'be\'d5\'5a\f0\'82\'cc\'83\'65\'83\'4c\'83\'58\'83\'67\f1\'a1\'a3\f0\'83\'4a\'83\'5e\'83\'4a\'83\'69\f2  \f0\'8a\'bf\'8e\'9a\cf0\f3\par
}";

    /// <summary>Puces natives : le texte de repli <c>\pntext</c> reste visible.</summary>
    private const string Bullets =
        @"{\rtf1\ansi\ansicpg1252\deff0\nouicompat\deflang1036{\fonttbl{\f0\fnil Segoe UI;}{\f1\fnil\fcharset0 Segoe UI;}{\f2\fnil\fcharset2 Symbol;}}
{\colortbl ;\red0\green0\blue0;}
{\*\generator Riched20 10.0.26100}\viewkind4\uc1 
\pard\cf1\f0\fs18 Avant la liste\par

\pard{\pntext\f2\'B7\tab}{\*\pn\pnlvlblt\pnf2\pnindent0{\pntxtb\'B7}}premier point\par
{\pntext\f2\'B7\tab}deuxi\f1\'e8me point\par

\pard\f0 Apr\f1\'e8s la liste\cf0\f0\par
}";

    /// <summary>Liens détectés (champs <c>HYPERLINK</c>) : seul le texte affiché est visible.</summary>
    private const string Links =
        @"{\rtf1\ansi\ansicpg1252\deff0\nouicompat\deflang1036{\fonttbl{\f0\fnil Segoe UI;}}
{\colortbl ;\red0\green0\blue0;\red0\green0\blue255;}
{\*\generator Riched20 10.0.26100}\viewkind4\uc1 
\pard\cf1\f0\fs18 Voir {{\field{\*\fldinst{HYPERLINK https://example.org/chemin?x=1&y=2 }}{\fldrslt{https://example.org/chemin?x=1&y=2\ul0\cf0}}}}\f0\fs18  et {{\field{\*\fldinst{HYPERLINK www.example.org }}{\fldrslt{www.example.org\ul0\cf0}}}}\f0\fs18  ensuite.\par
Lien : {{\field{\*\fldinst{HYPERLINK ""https://example.org/page""}}{\fldrslt{\ul\cf2 texte du lien}}}}\f0\fs18  fin\cf0\par
}";

    /// <summary>Caractères invisibles : marque de sens de lecture, espaces typographiques et sauts divers.</summary>
    private const string SpecialCharacters =
        @"{\rtf1\fbidis\ansi\ansicpg1252\deff0\nouicompat\deflang1036{\fonttbl{\f0\fnil Segoe UI;}{\f1\fnil\fcharset0 Segoe UI;}{\f2\fswiss\fcharset0 Calibri;}{\f3\fnil\fcharset178 Segoe UI;}}
{\colortbl ;\red0\green0\blue0;}
{\*\generator Riched20 10.0.26100}\viewkind4\uc1 
\pard\ltrpar\cf1\f0\fs18 nbsp:a\~b shy:a\f1\-b zwj:a\u8205?b em:a\f0\emspace b nnbsp:a\f2\u8239?b comb:e\u769? rlm:a\f3\rtlch\lang1025\rtlmark\f1\ltrch\lang1036 b ls:a\f0\lang1025\line b vt:a\line b ff:a\page b tab:a\tab b\cf0\lang1036\par
}";

    [Theory]
    [InlineData(Polish, "Zażółć gęślą jaźń. ĄĆĘŁŃÓŚŹŻ ąćęłńóśźż\n")]
    [InlineData(Japanese, "こんにちは世界。日本語のテキスト。カタカナ 漢字\n")]
    [InlineData(Bullets, "Avant la liste\n·    premier point\n·    deuxième point\nAprès la liste\n")]
    [InlineData(Links, "Voir https://example.org/chemin?x=1&y=2 et www.example.org ensuite.\nLien : texte du lien fin\n")]
    [InlineData(
        SpecialCharacters,
        "nbsp:a b shy:a\u00ADb zwj:a\u200Db em:a\u2003b nnbsp:a\u202Fb comb:e\u0301 rlm:a\u200Fb ls:a\nb vt:a\nb ff:a\nb tab:a    b\n")]
    public void RichEditDocumentsKeepTheirText(string rtf, string expected)
    {
        var result = RtfConverter.ToHtml(rtf);

        Assert.Equal(expected.Replace('\u00A0', ' '), HtmlText.Extract(result.Html));
    }
}
