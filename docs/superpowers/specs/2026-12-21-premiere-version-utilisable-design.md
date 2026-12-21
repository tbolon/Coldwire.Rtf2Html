# Conception — première version utilisable

**Statut :** approuvé le 2026-12-21, avec la décision 1 modifiée
**Dépendances :** lecture/encodage, diagnostics/récupération, writer HTML sécurisé, éléments sémantiques

## Intent et pourquoi

La conversion de bout en bout existe, mais elle reste interne : aucune application ne peut l'appeler.

Le premier consommateur visé est une application WinForms qui édite du RTF avec le contrôle natif et une barre d'outils volontairement réduite.
Le HTML est généré à la volée, puis transmis tel quel à un générateur de PDF et à un site web existants.
L'ancien HTML n'est pas migré.

La conversion doit être tolérante : une construction non gérée garde son texte, donne un affichage acceptable et ne bloque pas.

## Périmètre

1. une API publique minimale : RTF en entrée, fragment HTML et diagnostics en sortie, tolérante par défaut ;
2. des tests garantissant qu'aucun texte visible n'est perdu quelle que soit la mise en forme, exécutés sur `net8.0` et `net472` ;
3. la correction des pertes de texte et des affichages inacceptables que ces tests révèlent.

## Non-objectifs

- réimprimer ou réafficher à l'identique de l'éditeur ;
- migrer l'ancien HTML ;
- entrées `Stream` et `TextReader` publiques (elles restent internes) ;
- mode strict public, handlers, images, objets ;
- rendu des couleurs, polices, tailles et alignement ;
- titres, listes, tableaux, liens et champs structurés ;
- publication NuGet.

## Écarts constatés sur le code actuel

Observés le 2026-12-21 en appelant la façade interne avec une chaîne.

| Entrée RTF | Résultat actuel | Problème |
| --- | --- | --- |
| `a\bin3 xyz fin` | `<p>a fin</p>` | texte perdu, contraire à la spécification de lecture |
| police `\fcharset238`, `\'b9` | `¹` au lieu de `ą`, aucun diagnostic | texte altéré en silence |
| `a\column b\softline c\nestcell d` | `<p>abcd</p>` | mots collés |
| `a\cell b\row c` | saut de ligne brut dans `<p>` | lignes de tableau fusionnées à l'affichage |
| `a   b\tab c` | espaces et tabulation bruts | réduits à un seul espace à l'affichage |
| document RichEdit contenant seulement `Bonjour` | 9 diagnostics | les diagnostics utiles sont noyés |
| `\li99999999999` | `RtfLimitException` | une valeur de mise en page bloque la conversion |

## API publique

```csharp
namespace Coldwire.Rtf2Html;

public static class RtfConverter
{
    public static RtfConversionResult ToHtml(string rtf);
}

public sealed class RtfConversionResult
{
    public string Html { get; }
    public IReadOnlyList<RtfDiagnostic> Diagnostics { get; }
}

public sealed class RtfDiagnostic
{
    public RtfDiagnosticSeverity Severity { get; }
    public RtfDiagnosticCode Code { get; }
    public string Message { get; }
    public string Action { get; }
    public RtfDiagnosticConstruction Construction { get; }
    public int? SourceOffset { get; }
}

public enum RtfDiagnosticSeverity { Warning, Error }

public enum RtfDiagnosticCode { UnsupportedConstruction, TextDegradation, UnbalancedGroup, UnknownCodePage }

public enum RtfDiagnosticConstruction { ControlWord, ControlSymbol, Group, Binary, Unicode, CodePage, Stream, Text }

public class RtfConversionException : Exception;
```

Règles :

- aucun autre type n'est public et le modèle RTF reste interne ;
- les constructeurs ne sont pas publics ;
- pas de `record` ni de dépendance nouvelle, pour `net472` ;
- les appels simultanés sont sûrs : aucun état mutable partagé ;
- `SourceOffset` est compté en caractères depuis le début de la chaîne et reste indicatif ;
- les libellés `Message` et `Action` ne font pas partie du contrat stable.

### Entrées et erreurs

| Entrée | Comportement |
| --- | --- |
| `null` | `ArgumentNullException` |
| chaîne vide | fragment vide, aucun diagnostic |
| texte sans aucun groupe RTF | `RtfConversionException` |
| anomalie locale | texte conservé, diagnostic, pas d'exception |
| limite de protection dépassée (taille, profondeur, jetons) | `RtfConversionException` |

`RtfConversionException` est la seule exception de conversion publique.
Les exceptions internes en dérivent.
Une valeur numérique trop grande devient une anomalie locale : le control word est ignoré avec un diagnostic.
La valeur de `\binN` reste soumise à la limite globale.

## Contrat du fragment HTML

- balises émises : `p`, `br`, `strong`, `em`, `u` ;
- aucun wrapper, attribut ni style ;
- texte encodé ; les caractères non ASCII restent tels quels, le consommateur doit lire le fragment en Unicode (UTF-8) ;
- une construction non gérée produit son texte dans le paragraphe courant.

L'espacement entre paragraphes dépend de la feuille de style du consommateur.

## Règles d'affichage acceptable

- `\row`, `\nestrow`, `\column` et `\softline` produisent `<br />` ;
- `\cell` et `\nestcell` séparent les cellules comme une tabulation ;
- une suite d'espaces reste visible : en début de paragraphe et après un autre espace, l'espace devient insécable (`U+00A0`) ;
- une tabulation devient quatre espaces insécables ;
- une liste RichEdit reste une suite de paragraphes portant la puce ou le numéro fourni par `\pntext`.

## Règles de préservation

Le **texte visible** est le texte du corps du document, y compris les résultats de champs et le texte de repli des puces et des objets.
En sont exclus : les destinations `\*`, les tables de métadonnées et les données d'image ou binaires.

- Aucun control word inconnu ne supprime de texte.
- Sur une entrée `string`, `\binN` est ignoré avec un diagnostic et tout le texte suivant reste visible.
- Les `\'hh` sont décodés selon le jeu de caractères de la police courante (voir ci-dessous).
- Les caractères écrits avec `\uN` ne dépendent pas de la police et restent exacts.

## Jeux de caractères et pages de code

La table `\fonttbl` est lue en interne : `\fN`, `\fcharsetN` et `\cpgN`.
La police courante suit les groupes ; `\plain` revient à la police `\deffN`.

La page de code d'un `\'hh` est, dans l'ordre : le `\cpg` de la police, puis son `\fcharset`, puis celle du document.

| `\fcharset` | Page de code |
| --- | --- |
| absent, 1 (défaut) | document |
| 0 (ANSI) | 1252, ou 65001 si le document est en UTF-8 |
| 2 (Symbol) | 1252, pour que les puces restent lisibles |
| 77 (Mac) | 10000 |
| 128, 129, 130, 134, 136 (japonais, coréen, Johab, chinois) | 932, 949, 1361, 936, 950 |
| 161, 162, 163 (grec, turc, vietnamien) | 1253, 1254, 1258 |
| 177, 178, 186 (hébreu, arabe, baltique) | 1255, 1256, 1257 |
| 204, 222, 238 (cyrillique, thaï, Europe centrale) | 1251, 874, 1250 |
| 254 (PC 437) | 437 |

`\ansicpg` et `\cpg` acceptent les mêmes pages, ainsi que 437, 850 (`\pc`, `\pca`) et 65001.

Tout autre jeu reste non décodé : la page du document est utilisée et un `\'hh` de valeur `80` ou plus produit un diagnostic `UnknownCodePage`.
Une séquence invalide est remplacée par `U+FFFD` avec un diagnostic, sans retirer les caractères voisins.
Le second octet d'un caractère asiatique est reconnu qu'il soit écrit en `\'hh`, en ASCII ou en symbole échappé.

Les pages de code viennent du package Microsoft `System.Text.Encoding.CodePages`.
Il est inclus dans .NET 8, et .NET Framework 4.7.2 fournit ces pages nativement : aucune référence de package n'est donc ajoutée, ni table maison.
Le fournisseur est appelé directement, sans enregistrement global dans le processus de l'appelant.

## Diagnostics et bruit

Les control words de mise en page sans effet sur le texte sont ignorés sans diagnostic.
La liste est explicite, interne et testée ; elle couvre au minimum l'en-tête et les paragraphes écrits par `RichTextBox` sans mise en forme (`\viewkind`, `\deflang`, `\nouicompat`, `\lang`, `\fs`, `\sa`, `\sl`, `\slmult`, `\f`, le groupe `\*\generator`).

Une mise en forme visible mais non rendue (couleur, barré, alignement) conserve son diagnostic.

Un document simple doit donner zéro diagnostic.

## Tests

### Règle de comparaison du texte

Le texte est extrait du fragment : `<br />` et `</p>` deviennent un saut de ligne, les autres balises sont retirées, les entités sont décodées et `U+00A0` devient un espace.
Il est comparé exactement au texte attendu, sans autre normalisation.

### Couverture de « aucun texte perdu »

Des fixtures RTF écrites à la main entourent des mots témoins avec :

- chaque mise en forme de caractère et de paragraphe courante, prise en charge ou non, y compris imbriquée et non refermée ;
- des control words inconnus, avec et sans paramètre ;
- tableaux, listes, champs, image et objet ;
- accents en `\'hh`, caractères en `\uN`, paires de substitution, symboles échappés ;
- entrées dégradées : groupe non fermé, accolade en trop, `\binN`, valeur numérique énorme.

Chaque fixture vérifie le texte extrait, les balises émises et l'absence d'exception.

### API

- la liste des types exportés est exactement celle ci-dessus ;
- chaque ligne du tableau « Entrées et erreurs » est testée ;
- les tests de l'API n'utilisent que les types publics.

### Deux frameworks

- le projet de tests cible `net8.0` et `net472` ;
- les tests existants sont adaptés sans affaiblir leurs assertions (un premier essai échoue à la compilation sur `net472` : `string.Contains` à deux arguments, `Enum.GetValues<T>`, `System.Index`, règle d'analyseur xUnit2017) ;
- la CI exécute `net472` sur un runner Windows et conserve l'exécution Linux pour `net8.0`.

## Limites connues

- les zones de texte dessinées (`\*\shpinst`) sont perdues ;
- en-têtes, pieds de page et notes d'un RTF externe apparaissent dans le texte ;
- les polices associées de Word (`\loch`, `\hich`, `\dbch`) ne sont pas distinguées ;
- les octets non ASCII bruts d'un `Stream` suivent la page du document, pas la police ;
- les fixtures sont écrites à la main tant que le corpus `RichTextBox` n'existe pas.

## Décisions approuvées

1. **Jeux de caractères par police** — décodés dès cette version ; ce qui reste non décodé est signalé.
2. **Espaces et tabulations** — espaces insécables, qui fonctionnent sans CSS.
3. **Diagnostics** — la mise en page sans effet sur le texte est tue.
4. **Texte non RTF** — exception.
5. **Exigences reportées** — ni comptage séparé des données non rendues, ni mode strict, ni `Stream` public dans cette version.

## Critères de sortie

- une application `net472` et une application `net8.0` convertissent la valeur de `RichTextBox.Rtf` par un seul appel public ;
- les écarts du tableau sont corrigés ;
- tous les tests passent sur les deux frameworks ;
- `README.md` donne un exemple d'appel.

## Suite, hors spécification

1. RTF d'essai produits avec `RichTextBox` ;
2. listes HTML, si la barre d'outils en prévoit (la liste des outils reste à fournir).
