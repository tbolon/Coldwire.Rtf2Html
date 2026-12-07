# Centralisation des balises HTML Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Centraliser les balises HTML fréquentes, documenter le writer interne et préserver exactement les sorties actuelles sans ajouter de dépendance ni d'API publique.

**Architecture:** Ajouter une classe interne statique `HtmlTags` portant les constantes ouvrantes, fermantes et vides utilisées par `DirectHtmlFragmentWriter`. Remplacer ses constructions répétées par ces constantes, préserver les encodages dynamiques et les titres `h1`-`h6`, puis documenter le contrat HTML dans un document utilisateur.

**Tech Stack:** C# 12, `net8.0`, `net472`, xUnit v3, Microsoft.Testing.Platform, `TextWriter`, `StringBuilder`.

**Spec:** [docs/superpowers/specs/2026-12-07-html-tags-documentation-design.md](../specs/2026-12-07-html-tags-documentation-design.md)

## Global Constraints

- Ne modifier aucune API publique et ne pas exposer `HtmlTags`, le modèle sémantique HTML ou l'AST RTF.
- Ne pas ajouter de dépendance runtime à AngleSharp, QuestPDF, HTML-to-PDF, WinForms, WPF ou `System.Drawing`.
- Conserver exactement les sorties HTML du writer direct pour les données valides et les diagnostics existants.
- Utiliser uniquement des API disponibles sur `net8.0` et `net472` ; ne pas utiliser `Span<T>`, `ReadOnlySpan<T>` ou une API absente de `net472` dans le chemin partagé.
- Préconstituire les balises fixes ; réserver les écritures dynamiques aux niveaux `h1`-`h6` et aux attributs encodés.
- Garder les écritures constantes sans allocation répétée ; ne pas exposer de tableau, dictionnaire ou liste mutable depuis `HtmlTags`.
- Conserver un `TextWriter` fourni ouvert et ne pas modifier les diagnostics existants.
- Garder `thead` et `tbody` hors de l'interface active : ils restent réservés jusqu'à une spécification ultérieure, sans émission approchante ni ajout implicite.
- La documentation Markdown reste en français.

## Review Focus

- **Une instance writer est-elle appelée en concurrence ?** Le plan garde les piles, le buffer et les diagnostics sur l'instance ; l'existence d'une instance writer concurrente n'est pas prise en charge. Test : `DirectHtmlFragmentWriter` possède des collections locales vérifiées par les tests existants.
- **Le tag centralisé possède-t-il exactement son couple ouvrant/fermant ?** Toute divergence doit casser un test de structure. Test : le test `HtmlTags_AllFixedTagsPairOpenAndClose` de la tâche 1.
- **Les titres sont-ils limités à `h1`-`h6` ?** Aucun niveau hors limites ne doit produire une balise. Test : le test `DirectHtmlFragmentWriter_RejectsHeadingLevelsOutsideOneThroughSix` de la tâche 3.
- **La centralisation change-t-elle un attribut encodé ou une URI ?** Elle ne doit affecter ni `href`, ni `src`, ni `alt`. Tests : `DirectHtmlFragmentWriter_AcceptsSafeLinkUris`, `DirectHtmlFragmentWriter_RejectsUnsafeUris` et `DirectHtmlFragmentWriter_EncodesImageAltTextAndListsTables`.
- **Une structure tableau reçoit-elle du texte direct ?** Le writer doit continuer à le diagnostiquer et l'omettre. Test : le test `HtmlSemanticSafetyTests` existant ou son complément ciblé dans la tâche 3.

---

### Task 1: Add failing tests for centralized fixed tags

**Files:**
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/HtmlTagsTests.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/HtmlWriterArchitectureTests.cs`
- Create: `src/Coldwire.Rtf2Html/Internal/Html/HtmlTags.cs` only in the implementation step

**Interfaces:**
- Consumes: no neighbor.
- Produces: internal sealed `readonly struct HtmlTag` with properties `Name`, `Open`, `Close`; internal static `HtmlTags` with static properties for fixed tags and heading pair lookup.

- [ ] **Step 1: Write `HtmlTagsTests` with exact fixed-tag values**

Ajouter les données suivantes dans un test théorique :

```text
Name=Paragraph, Open="<p>", Close="</p>"
Name=Heading1, Open="<h1>", Close="</h1>"
...
Name=Heading6, Open="<h6>", Close="</h6>"
Name=LineBreak, Open="", Close="", Empty="<br />"
Name=Strong, Open="<strong>", Close="</strong>"
Name=Emphasis, Open="<em>", Close="</em>"
Name=Underline, Open="<u>", Close="</u>"
Name=Link, Open="<a>", Close="</a>"
Name=OrderedList, Open="<ol>", Close="</ol>"
Name=UnorderedList, Open="<ul>", Close="</ul>"
Name=ListItem, Open="<li>", Close="</li>"
Name=Table, Open="<table>", Close="</table>"
Name=TableRow, Open="<tr>", Close="</tr>"
Name=TableHeaderCell, Open="<th>", Close="</th>"
Name=TableCell, Open="<td>", Close="</td>"
```

L'assertion doit comparer `tag.Name`, `tag.Open`, `tag.Close`, plus `HtmlTags.LineBreak.Empty == "<br />"` pour la forme vide.

- [ ] **Step 2: Write pair consistency and heading tests**

Ajouter `HtmlTags_AllFixedTagsPairOpenAndClose` pour vérifier qu'aucun tag fixe n'a un fermant vide sans être une forme vide autorisée. Ajouter `HtmlTags_GetHeading_ReturnsOnlyLevelsOneThroughSix` pour vérifier les six couples avec les niveaux 1 à 6 et une exception `ArgumentOutOfRangeException` pour les niveaux 0 et 7.

- [ ] **Step 3: Add architecture test for internal/static immutability**

Ajouter à `HtmlWriterArchitectureTests` une assertion vérifiant que `typeof(HtmlTags).IsNotPublic`, que les méthodes et propriétés publiques de `HtmlTags` sont absentes ou que les membres exposés restent internes, et qu'aucun champ de type `Dictionary<,>`, `IList<>` ou `List<>` n'est déclaré sur `HtmlTags`.

Ajouter une assertion vérifiant que `IHtmlFragmentWriter` ne contient aucune méthode `WriteTheadStart`, `WriteTheadEnd`, `WriteTbodyStart` ou `WriteTbodyEnd`. Assert que `HtmlSemanticRenderer` n'émet aucune balise `thead`/`tbody` en ajoutant `HtmlTags` à l'architecture.

- [ ] **Step 4: Run the focused test to verify red**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --filter "FullyQualifiedName~HtmlTagsTests|FullyQualifiedName~HtmlWriterArchitectureTests"`

Expected: compile failure or test failure because `HtmlTags` and `HtmlTag` do not exist yet.

- [ ] **Step 5: Implement minimal `HtmlTag` and `HtmlTags`**

Créer `src/Coldwire.Rtf2Html/Internal/Html/HtmlTags.cs`.

Définir :

- `internal readonly struct HtmlTag` avec constructeur `HtmlTag(string name, string open, string close)` et propriétés en lecture seule.
- `internal static class HtmlTags` avec les propriétés static readonly internes listées dans l'étape 1.
- `internal static HtmlTag GetHeading(int level)` ; retourner les constantes précalculées pour 1 à 6 et lever `ArgumentOutOfRangeException(nameof(level))` autrement.

Ne pas déclarer de dictionnaire. Conserver `LineBreak.Empty` comme chaîne constante `<br />`; ne pas utiliser un tableau mutable accessible.

- [ ] **Step 6: Run the focused test to verify green**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --filter "FullyQualifiedName~HtmlTagsTests|FullyQualifiedName~HtmlWriterArchitectureTests"`

Expected: `HtmlTagsTests` and `HtmlWriterArchitectureTests` pass.

### Task 2: Replace frequent fixed-tag writes without changing output

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/DirectHtmlFragmentWriter.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/DirectHtmlFragmentWriterTextTests.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/DirectHtmlFragmentWriterSecurityTests.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/HtmlWriterArchitectureTests.cs`

**Interfaces:**
- Consumes: `HtmlTag`, `HtmlTags`, `HtmlTags.GetHeading(int)`.
- Produces: unchanged `IHtmlFragmentWriter` methods and unchanged HTML output.

- [ ] **Step 1: Add failing source-structure test for no frequent tag interpolation**

Ajouter à `HtmlWriterArchitectureTests` un test nommé `DirectHtmlFragmentWriter_DoesNotUseFrequentTagConcatenations` qui lit uniquement le fichier source `src/Coldwire.Rtf2Html/Internal/Html/DirectHtmlFragmentWriter.cs` depuis la racine déterminée en remontant jusqu'à trouver `Coldwire.Rtf2Html.slnx`, puis vérifie l'absence des quatre motifs exacts :

```text
"<" + tag + ">"
"</" + tag + ">"
"h" + level.ToString(
"new List<string>"
```

Ne pas lire l'HTML généré comme oracle ni ajouter une dépendance. Le test échoue avant refactor et passe après centralisation.

- [ ] **Step 2: Run the focused source/behavior tests to verify red**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --filter "FullyQualifiedName~DirectHtmlFragmentWriter|FullyQualifiedName~HtmlWriterArchitectureTests"`

Expected: the new source-structure assertion fails while existing writer behavior tests remain green.

- [ ] **Step 3: Replace document scope finalization**

Dans `WriteDocumentEnd`, remplacer l'interpolation `"</" + tag + ">"` par la fermeture préconstituée associée à la pile vérifiée. Ne pas changer le diagnostic ni l'ordre inverse des fermetures.

- [ ] **Step 4: Replace paragraph, list and table fixed tags**

Remplacer les méthodes suivantes par les constantes `HtmlTags` :

- `PushTag("p")` / `PopTag("p")`
- `PushTag(isOrdered ? "ol" : "ul")` / fermeture correspondante
- `PushTag("li")`, `table`, `tr`, `th` et `td`

Conserver les décisions booléennes pour la liste ordonnée et les cellules d'en-tête. Ne pas ajouter `thead`/`tbody`.

- [ ] **Step 5: Replace heading fixed construction**

Dans `WriteHeadingStart(int level)` et `WriteHeadingEnd(int level)`, appeler `HtmlTags.GetHeading(level)` après validation et utiliser `tag.Open` / `tag.Close`. Conserver le diagnostic actuel pour les niveaux hors limites.

- [ ] **Step 6: Replace text-style wrapping**

Remplacer la `List<string>` temporaire par les quatre embranchements fixes `strong`, `em`, `u` dans l'ordre Bold, Italic, Underline. Écrire `HtmlTags.Strong.Open`, puis `HtmlTags.Emphasis.Open`, puis `HtmlTags.Underline.Open`; fermer dans l'ordre inverse avec les fermants correspondants.

- [ ] **Step 7: Replace line break and fixed dynamic containers**

Utiliser `HtmlTags.LineBreak.Empty` dans `WriteLineBreak`. Utiliser les formes ouvertes/fermées constantes pour les balises fixes de la pile. Conserver les `href`, `src` et `alt` construits dynamiquement après encodage.

- [ ] **Step 8: Run focused writer tests**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --filter "FullyQualifiedName~DirectHtmlFragmentWriter|FullyQualifiedName~HtmlWriterArchitectureTests"`

Expected: all focused writer and architecture tests pass; existing exact HTML strings remain unchanged.

### Task 3: Add red-green coverage for heading and scope edge cases

**Files:**
- Modify: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/DirectHtmlFragmentWriterTextTests.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/DirectHtmlFragmentWriterSecurityTests.cs`

**Interfaces:**
- Consumes: `HtmlTags.GetHeading(int)` and `DirectHtmlFragmentWriter`.
- Produces: no new public interface.

- [ ] **Step 1: Add heading edge test**

Ajouter `DirectHtmlFragmentWriter_RejectsHeadingLevelsOutsideOneThroughSix` avec les niveaux 0 et 7, un texte, puis `WriteDocumentEnd`; assert `<` absent du texte non autorisé, aucun `<h0>`/`<h7>` et un seul diagnostic `MalformedSemanticTree` avec `Construction == HtmlDiagnosticConstruction.Tag`.

- [ ] **Step 2: Add exact six-heading theory**

Conserver le `[Theory]` existant pour les niveaux 1 à 6. Assert qu'il produit exactement `<hN>...<br /></hN>` et aucun niveau intermédiaire.

- [ ] **Step 3: Add nested style exactness test**

Ajouter ou confirmer `DirectHtmlFragmentWriter_RendersAllowedStylesInStableOrder` avec Bold|Italic|Underline. Assert exactement `<strong><em><u>texte</u></em></strong>` et aucun `style=`.

- [ ] **Step 4: Add table direct-text diagnostic test**

Si absent, ajouter un test où `WriteTableStart()`, `WriteTableRowStart()`, puis `WriteText("direct")`, puis closures. Assert `"direct"` absent du fragment et un diagnostic `MalformedSemanticTree`.

- [ ] **Step 5: Run focused edge tests**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --filter "FullyQualifiedName~DirectHtmlFragmentWriterTextTests|FullyQualifiedName~DirectHtmlFragmentWriterSecurityTests"`

Expected: before implementation, the heading edge test may fail; after the task is green, all exact strings and diagnostics pass unchanged.

- [ ] **Step 6: Implement or adjust only invariants required by failing tests**

Ne modifier que les appels centralisés nécessaires. Ne pas élargir l'allowlist. Ne pas ajouter `thead`/`tbody`, du CSS, du HTML brut ou des URI nouvelles.

- [ ] **Step 7: Run the focused edge tests green**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --filter "FullyQualifiedName~DirectHtmlFragmentWriterTextTests|FullyQualifiedName~DirectHtmlFragmentWriterSecurityTests"`

Expected: PASS.

### Task 4: Document the HTML types and writer contract

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/IHtmlFragmentWriter.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/DirectHtmlFragmentWriter.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/HtmlSemanticModel.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/HtmlTags.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/HtmlEncoders.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/HtmlUriValidator.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/HtmlDiagnostics.cs`
- Test: build warning scan

**Interfaces:**
- Consumes: no new runtime API.
- Produces: XML documentation for internal HTML types and members, generated in the library documentation file because `GenerateDocumentationFile=true`.

- [ ] **Step 1: Add failing documentation architecture test**

Ajouter à `HtmlWriterArchitectureTests` un test nommé `HtmlWriterTypes_AreDocumentedInXml` qui construit le chemin du fichier XML `Coldwire.Rtf2Html.xml` depuis `AppContext.BaseDirectory`, remonte jusqu'à la racine de solution, puis localise le fichier sous `src/Coldwire.Rtf2Html/bin/Release/net8.0/`.

Avant l'ajout des XML docs, ajouter les noms d'éléments attendus pour `IHtmlFragmentWriter`, `DirectHtmlFragmentWriter`, `HtmlEncoders`, `HtmlUriValidator`, `HtmlDiagnostic`, `HtmlFragmentResult`, `HtmlTags` et `HtmlTag`, puis exiger que chaque chaîne existe dans le fichier XML.

Expected: avant le build documentaire, le test échoue si le fichier ou les membres XML sont absents. Cette vérification doit utiliser les fichiers générés réels, pas une introspection reflection portant uniquement sur les membres publics.

- [ ] **Step 2: Add XML summaries to HTML types and central tags**

Documenter chaque type HTML interne touché avec `/// <summary>`, `/// <remarks>` lorsque le comportement de sécurité ou l'état local doit être expliqué, `/// <param>` pour les paramètres non évidents et `/// <exception>` pour les cas exacts déjà existants.

Minimum obligatoire :

- `IHtmlFragmentWriter` : contrat interne, aucun HTML brut, aucun CSS libre ;
- `DirectHtmlFragmentWriter` : état local, writer fourni non disposé, aucune concurrence sur une même instance ;
- `HtmlTags` : constantes internes immuables, aucun dictionnaire mutable ;
- `HtmlTag` : nom logique, chaîne ouvrante, chaîne fermante ;
- `HtmlEncoders` : séparation encodage texte/attribut ;
- `HtmlUriValidator` : contextes Link/Image et schémas autorisés ;
- `HtmlDiagnostic` : code stable et action appliquée ;
- `HtmlFragmentResult` : HTML materialisé et diagnostics immuables.
- `HtmlDocument`, `HtmlParagraph`, `HtmlHeading`, `HtmlText`, `HtmlRun`, `HtmlLink`, `HtmlList`, `HtmlListItem`, `HtmlTable`, `HtmlTableRow`, `HtmlTableHeaderCell` et `HtmlTableCell` : intention sémantique, invariants de portée et absence de chaîne HTML pré-sérialisée.

Ne pas documenter `HtmlTag.Open` comme API publique. Les XML docs ne créent aucune API publique.

- [ ] **Step 3: Build the library**

Run: `dotnet build src/Coldwire.Rtf2Html/Coldwire.Rtf2Html.csproj --configuration Release --no-restore`

Expected: build succeeds for both targets; no new warning 1591 for public/internal HTML members if `NoWarn` is not disabled.

- [ ] **Step 4: Inspect generated XML documentation**

Run: `Get-ChildItem src/Coldwire.Rtf2Html/bin/Release -Recurse -Filter "Coldwire.Rtf2Html.xml" | Select-Object FullName,Length`

Expected: an XML file exists under both `net8.0` and `net472`, and it contains entries for `IHtmlFragmentWriter`, `DirectHtmlFragmentWriter`, `HtmlTags`, `HtmlTag`, `HtmlEncoders`, `HtmlUriValidator`, `HtmlDiagnostic` and `HtmlFragmentResult`.

### Task 5: Add user documentation for the HTML writer

**Files:**
- Create: `docs/html-writer.md`
- Modify: `README.md`

**Interfaces:**
- Consumes: approved writer and tag specifications.
- Produces: one user-facing French document and a README link.

- [ ] **Step 1: Write the failing documentation check**

Si une convention de test de documentation existe, ajouter une assertion au test d'architecture. Sinon, effectuer une vérification manuelle à l'étape 4 : le document doit exister, être français, et contenir tous les titres ci-dessous.

- [ ] **Step 2: Create `docs/html-writer.md`**

Créer le document avec les sections exactes suivantes :

```text
# Writer HTML interne
## Modèle sémantique
## Contrat IHtmlFragmentWriter
## Writer direct
## Balises centralisées
## Encodage du texte
## Encodage des attributs
## URI et schémas
## Diagnostics
## HTML encapsulé
## Performance et mémoire
## Compatibilité net8.0/net472
## Thread-safety
## Extension future AngleSharp
```

Expliquer que les types sont internes, qu'aucune API publique n'est ajoutée, que les balises fixes sont centralisées, que les URI et attributs restent encodés, que le HTML brut est refusé et que AngleSharp reste hors runtime.

- [ ] **Step 3: Link it from `README.md`**

Sous la section Projet existante, ajouter `- [Writer HTML interne](docs/html-writer.md)`.

- [ ] **Step 4: Verify documentation completeness**

Run: `git diff --check`

Expected: no whitespace errors. Then inspect `docs/html-writer.md` and verify all required section headings and no claim of public API or AngleSharp runtime support.

### Task 6: Run final focused tests and dual-target verification

**Files:**
- No source file changes in this task.

**Interfaces:**
- Consumes: all implemented tasks.
- Produces: verified `net8.0` and `net472` library build plus passing focused/full test suite.

- [ ] **Step 1: Restore dependencies**

Run: `dotnet restore`

Expected: all projects restore for `net8.0` and `net472`; no package or file output is committed.

- [ ] **Step 2: Build both library targets**

Run: `dotnet build --configuration Release --no-restore`

Expected: build succeeds for `net8.0` and `net472`; XML documentation files are generated.

- [ ] **Step 3: Run non-interactive Verify tests**

Before running, set `DiffEngine_Disabled=true` to prevent Verify from launching WinMerge or another visual diff tool.

Run: `dotnet test --configuration Release --no-build`

Expected: Microsoft.Testing.Platform returns PASS; no interactive diff tool starts.

- [ ] **Step 4: Run focused HTML tests**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-build --filter "FullyQualifiedName~Internal.Html"`

Expected: all HTML internal tests pass.

- [ ] **Step 5: Inspect assembly dependencies and public types**

Run:

```powershell
dotnet msbuild src/Coldwire.Rtf2Html/Coldwire.Rtf2Html.csproj -getItem:Compile
```

Expected: no source or reference file introduces AngleSharp, QuestPDF, HTML-to-PDF, WinForms, WPF or `System.Drawing`.

Run:

```powershell
git --no-pager diff --stat && git diff --check
```

Expected: only intended source, test and documentation files appear; no whitespace errors.

- [ ] **Step 6: Final review**

Vérifier que toutes les sorties HTML existantes sont inchangées, que les types internes restent internes, que les tags réservés `thead`/`tbody` ne sont pas émis et que les attributs URI restent encodés après la centralisation.
