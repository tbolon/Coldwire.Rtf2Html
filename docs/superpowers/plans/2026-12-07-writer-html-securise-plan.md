# Writer HTML sécurisé Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ajouter au cœur interne un modèle sémantique HTML limité, une interface de writer découplée et un writer direct sécurisé compatible `net8.0`/`net472`, sans AngleSharp ni dépendance HTML runtime.

**Architecture:** Le modèle sémantique exprime uniquement des blocs, inlines, liens, images, champs, listes et tableaux. Un renderer interne traverse ce modèle et appelle une interface de commandes sans HTML brut. `DirectHtmlFragmentWriter` encode chaque contexte, applique l'allowlist et collecte les diagnostics dans un résultat interne.

**Tech Stack:** C# 12, `System.IO.TextWriter`, collections BCL, Microsoft.Testing.Platform/xUnit v3.

**Spec:** `docs/superpowers/specs/2026-12-07-writer-html-securise-design.md`

## Global Constraints

- Cible `net8.0` et `net472`.
- Aucun type public ne dépend de QuestPDF, WinForms, WPF, `System.Drawing`, HTML-to-PDF ou AngleSharp.
- Aucun paquet runtime HTML ni AngleSharp n'est ajouté.
- Aucun HTML brut ni méthode `WriteRaw` n'est accessible dans le chemin normal.
- Chaque donnée est encodée pour son contexte : texte, attribut, style ou URI.
- Toute balise, propriété, attribut, style ou URI hors allowlist est rejeté ou remplacé avec un diagnostic.
- Les URI `href` autorisent uniquement `http`, `https`, `mailto` et les références relatives sûres.
- Les URI `src` autorisent uniquement `http`, `https` et les références relatives sûres.
- Les protocoles `javascript:`, `vbscript:`, `data:`, `file:`, `blob:` et les références protocol-relatives sont rejetés.
- Le chemin initial n'émet aucun attribut `style` inline : gras, italique et souligné utilisent respectivement `strong`, `em`, `u`.
- Les données encapsulées HTML sont rendues comme texte littéral ou omises avec diagnostic, jamais nettoyées par AngleSharp.
- Toute omission ou remplacement visible produit un diagnostic structuré.
- Le writer ne dispose pas le `TextWriter` fourni.
- Les classes sémantiques et l'interface restent internes.
- Les commandes de tests sont non interactives, via Microsoft.Testing.Platform avec filtres `FullyQualifiedName~`.

## Review Focus

- **URI contenant un espace, une tabulation, un saut de ligne ou un caractère Unicode de contrôle** : rejetée sans émission d'attribut, avec `UnsafeUri`.
- **URI absolue invalide ou d'autorité incorrecte** : `Uri.TryCreate` doit échouer ou exclure l'autorité invalide, avec `UnsafeUri`.
- **Texte contenant `&`, `<`, `>`, guillemet, apostrophe, `U+0000` ou un caractère Unicode de contrôle** : encodage texte séparé de l'encodage attribut, perte observable pour les caractères invalides.
- **HTML encapsulé dans du texte ou le résultat d'un handler** : rendu littéral encodé ou omission diagnostiquée, sans balise nouvellement créée.
- **Arbre sémantique déséquilibré ou modèle contenant une caractéristique/tag hors périmètre** : aucune sortie partielle invalide, fermeture sûre lorsque possible et `MalformedSemanticTree`, `UnsupportedTag` ou `UnsupportedStyle`.

---

### Task 1: Types sémantiques internes

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/Html/HtmlSemanticModel.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/HtmlSemanticModelTests.cs`

**Interfaces:**
- Consumes: aucune interface de tâche précédente.
- Produces:
  - `HtmlTextCharacteristics` avec les membres `[Flags] HtmlTextCharacteristics.None`, `Bold`, `Italic`, `Underline`.
  - `HtmlUriContext` avec les membres `Link`, `Image`.
  - `internal sealed class HtmlUri`
  - `internal sealed class HtmlImage`
  - `internal sealed class HtmlDocument`
  - `internal abstract class HtmlBlock`
  - `internal abstract class HtmlInline`
  - `internal abstract class HtmlTableCellBase : HtmlBlock`
  - `internal sealed class HtmlParagraph : HtmlBlock`
  - `internal sealed class HtmlHeading : HtmlBlock`
  - `internal sealed class HtmlLineBreak : HtmlInline`
  - `internal sealed class HtmlText : HtmlInline`
  - `internal sealed class HtmlRun : HtmlInline`
  - `internal sealed class HtmlLink : HtmlInline`
  - `internal sealed class HtmlList : HtmlBlock`
  - `internal sealed class HtmlListItem : HtmlBlock`
  - `internal sealed class HtmlTable : HtmlBlock`
  - `internal sealed class HtmlTableRow : HtmlBlock`
  - `internal sealed class HtmlTableHeaderCell : HtmlTableCellBase`
  - `internal sealed class HtmlTableCell : HtmlTableCellBase`
  - `internal sealed class HtmlField : HtmlInline`

Constructeurs exacts :

```csharp
internal HtmlUri(string value, HtmlUriContext context)
internal HtmlImage(HtmlUri uri, string altText)
internal HtmlDocument(IReadOnlyList<HtmlBlock> blocks)
internal HtmlParagraph(IReadOnlyList<HtmlInline> inlines)
internal HtmlHeading(int level, IReadOnlyList<HtmlInline> inlines)
internal HtmlText(string text)
internal HtmlRun(IReadOnlyList<HtmlInline> inlines, HtmlTextCharacteristics characteristics)
internal HtmlLink(HtmlUri uri, IReadOnlyList<HtmlInline> inlines)
internal HtmlList(bool isOrdered, IReadOnlyList<HtmlListItem> items)
internal HtmlListItem(IReadOnlyList<HtmlBlock> blocks)
internal HtmlTable(IReadOnlyList<HtmlTableRow> rows)
internal HtmlTableRow(IReadOnlyList<HtmlTableCellBase> cells)
internal HtmlTableHeaderCell(IReadOnlyList<HtmlInline> inlines)
internal HtmlTableCell(IReadOnlyList<HtmlInline> inlines)
internal HtmlField(string visibleText, string sourceCode, bool replacementApplied)
```

`HtmlLineBreak` expose un constructeur interne sans argument.

- [ ] **Step 1: Écrire les tests de construction du modèle**

```csharp
[Fact]
public void HtmlDocument_RejectsNullRootBlock()
{
    Assert.Throws<ArgumentException>(() => new HtmlDocument(new HtmlBlock[] { null }));
}

[Fact]
public void HtmlHeading_AcceptsOnlyLevelsOneThroughSix()
{
    Assert.Throws<ArgumentOutOfRangeException>(() => new HtmlHeading(0, Array.Empty<HtmlInline>()));
    Assert.Throws<ArgumentOutOfRangeException>(() => new HtmlHeading(7, Array.Empty<HtmlInline>()));
}
```

- [ ] **Step 2: Exécuter le test ciblé pour vérifier l'échec**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlSemanticModelTests"`

Expected: échec de compilation attendu sur les types `HtmlDocument`/`HtmlHeading` absents.

- [ ] **Step 3: Implémenter les types exacts dans `src/Coldwire.Rtf2Html/Internal/Html/HtmlSemanticModel.cs`**

Définir des propriétés en lecture seule. `HtmlDocument.Blocks` est `IReadOnlyList<HtmlBlock>`. `HtmlParagraph.Inlines` est `IReadOnlyList<HtmlInline>`. `HtmlHeading.Level` est borné à 1–6. `HtmlHeading.Inlines` est `IReadOnlyList<HtmlInline>`. `HtmlText.Text` est une chaîne non nulle. `HtmlRun.Characteristics` est `HtmlTextCharacteristics` et `HtmlRun.Inlines` est `IReadOnlyList<HtmlInline>`. `HtmlLink.Uri` est `HtmlUri` et `HtmlLink.Inlines` est `IReadOnlyList<HtmlInline>`. `HtmlUri.Value` est non nul et `Context` est `HtmlUriContext`. `HtmlImage.Uri` est `HtmlUri` et `AltText` est une chaîne non nulle nullable. `HtmlField.VisibleText` est une chaîne non nulle, `SourceCode` est une chaîne nullable et `ReplacementApplied` est booléen. `HtmlList.IsOrdered` est booléen et `Items` est `IReadOnlyList<HtmlListItem>`. `HtmlListItem.Blocks` est `IReadOnlyList<HtmlBlock>`. `HtmlTable.Rows` est `IReadOnlyList<HtmlTableRow>`. `HtmlTableRow.Cells` est `IReadOnlyList<HtmlTableCellBase>`. `HtmlTableCellBase.Inlines` est `IReadOnlyList<HtmlInline>`.

- [ ] **Step 4: Exécuter le test ciblé pour vérifier la réussite**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlSemanticModelTests"`

Expected: tous les tests `HtmlSemanticModelTests` passent.

### Task 2: Encodeurs texte, attribut et caractère invalide

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/Html/HtmlEncoders.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/HtmlEncodersTests.cs`

**Interfaces:**
- Consumes: aucune interface de tâche précédente.
- Produces:
  - `internal static class HtmlEncoders`
  - `HtmlEncoders.EncodeText(string value, out int invalidCharacterCount) -> string`
  - `HtmlEncoders.EncodeAttribute(string value, out int invalidCharacterCount) -> string`
  - `HtmlEncoders.IsInvalidTextCharacter(char character) -> bool`

- [ ] **Step 1: Écrire les tests d'encodage**

Assertions obligatoires :

```csharp
Assert.Equal("&amp;&lt;&gt;\"'", HtmlEncoders.EncodeText("&<>\"'", out var invalidTextCount));
Assert.Equal(0, invalidTextCount);
Assert.Equal("&amp;&quot;&#39;&lt;&gt;", HtmlEncoders.EncodeAttribute("&\"'<>\u0001", out var invalidAttributeCount));
Assert.Equal(1, invalidAttributeCount);
```

Ajouter des tests pour les caractères Unicode valides, `\r`, `\n`, `\t`, les surrogates isolés et les surrogates valides.

- [ ] **Step 2: Exécuter les tests pour vérifier l'échec**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlEncodersTests"`

Expected: échec de compilation attendu sur `HtmlEncoders`.

- [ ] **Step 3: Implémenter `HtmlEncoders` dans `src/Coldwire.Rtf2Html/Internal/Html/HtmlEncoders.cs`**

Le texte encode `&`, `<`, `>` et remplace les caractères invalides ou `U+0000` par `U+FFFD`. Le contexte attribut encode de plus `"` en `&quot;` et `'` en `&#39;`; l'apostrophe peut aussi être encodée `&#39;`. Les caractères invalides sont omis ou remplacés une fois ; chaque appel retourne le nombre observé.

- [ ] **Step 4: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlEncodersTests"`

Expected: tous les tests `HtmlEncodersTests` passent.

### Task 3: Diagnostic HTML commun

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/Html/HtmlDiagnostics.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/HtmlDiagnosticsTests.cs`

**Interfaces:**
- Consumes: aucune.
- Produces:
  - `internal enum HtmlDiagnosticSeverity { Warning, Error }`
  - `internal enum HtmlDiagnosticCode { UnsafeUri, UnsupportedTag, UnsupportedAttribute, UnsupportedStyle, InvalidTextCharacter, HtmlRawRejected, MalformedSemanticTree, ImageOmitted, FieldReplacementApplied }`
  - `internal enum HtmlDiagnosticConstruction { Text, Attribute, Style, Uri, Tag, Image, Field, SemanticTree, RawHtml }`
  - `internal sealed class HtmlDiagnostic`
  - `internal sealed class HtmlFragmentResult`

Constructeurs exacts :

```csharp
internal HtmlDiagnostic(
    HtmlDiagnosticSeverity severity,
    HtmlDiagnosticCode code,
    string message,
    string action,
    HtmlDiagnosticConstruction construction,
    int? sourceOffset)

internal HtmlFragmentResult(
    string html,
    IReadOnlyList<HtmlDiagnostic> diagnostics)
```

- [ ] **Step 1: Écrire les tests de structure et d'immutabilité**

Vérifier `Severity`, `Code`, `Message`, `Action`, `Construction`, `SourceOffset`, `Html` et l'exposition en lecture seule des diagnostics. Vérifier que `HtmlFragmentResult` rejette `null`.

- [ ] **Step 2: Exécuter les tests pour vérifier l'échec**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlDiagnosticsTests"`

Expected: échec de compilation attendu sur les types HTML diagnostics.

- [ ] **Step 3: Implémenter les types dans `src/Coldwire.Rtf2Html/Internal/Html/HtmlDiagnostics.cs`**

Copier les listes de diagnostics dans des tableaux immuables par exposition interne, sans exposer le tableau mutable. Les propriétés sont en lecture seule.

- [ ] **Step 4: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlDiagnosticsTests"`

Expected: tous les tests `HtmlDiagnosticsTests` passent.

### Task 4: Validation URI

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/Html/HtmlUriValidator.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/HtmlUriValidatorTests.cs`

**Interfaces:**
- Consumes: `HtmlUri`, `HtmlUriContext`.
- Produces:
  - `internal static class HtmlUriValidator`
  - `HtmlUriValidator.TryValidate(HtmlUri uri, out string? normalizedValue) -> bool`

- [ ] **Step 1: Écrire les tests de matrice URI**

Cas acceptés : `https://example.org/a?q=1#x`, `http://example.org`, `mailto:test@example.org`, `/relative/path`, `relative/path`, `#section`, `./image.png`.

Cas rejetés : `javascript:alert(1)`, `vbscript:x`, `data:text/html,<b>x</b>`, `file:///tmp/x`, `blob:https://example.org/id`, `//example.org/x`, `\\example.org\x`, `https://`, `https://exa mple.org`, `mailto:foo@example.org?subject=test`, tout URI contenant un espace ordinaire, `\t`, `\r`, `\n` ou caractère Unicode de contrôle.

Pour `HtmlUriContext.Image`, `mailto:` est rejeté. Pour `Link`, `mailto:` est accepté seulement avec une chaîne sans paramètres ni caractères de contrôle.

- [ ] **Step 2: Exécuter les tests pour vérifier l'échec**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlUriValidatorTests"`

Expected: échec de compilation attendu sur `HtmlUriValidator`.

- [ ] **Step 3: Implémenter `HtmlUriValidator` dans `src/Coldwire.Rtf2Html/Internal/Html/HtmlUriValidator.cs`**

Utiliser `Uri.TryCreate` pour les URI absolues. Rejeter les références réseau commençant par `//` ou `\\`. Rejeter toute valeur contenant les caractères Unicode de contrôle, les espaces ordinaires, `\r`, `\n` ou `\t`. Pour les URI absolues, comparer le schéma avec une liste exacte et exiger une autorité valide pour `http`/`https`. Pour `mailto`, interdire `?`, `&`, `#` et les schémas imbriqués.

- [ ] **Step 4: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlUriValidatorTests"`

Expected: tous les tests `HtmlUriValidatorTests` passent.

### Task 5: Interface de writer et allowlist minimale

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/Html/IHtmlFragmentWriter.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/IHtmlFragmentWriterContractTests.cs`

**Interfaces:**
- Consumes: types sémantiques, caractéristiques, URI et diagnostics.
- Produces:

```csharp
internal interface IHtmlFragmentWriter
{
    void WriteDocumentStart();
    void WriteDocumentEnd();
    void WriteParagraphStart();
    void WriteParagraphEnd();
    void WriteHeadingStart(int level);
    void WriteHeadingEnd(int level);
    void WriteText(string text, HtmlTextCharacteristics characteristics);
    void WriteLineBreak();
    void WriteLinkStart(HtmlUri uri);
    void WriteLinkEnd();
    void WriteListStart(bool isOrdered);
    void WriteListEnd(bool isOrdered);
    void WriteListItemStart();
    void WriteListItemEnd();
    void WriteTableStart();
    void WriteTableEnd();
    void WriteTableRowStart();
    void WriteTableRowEnd();
    void WriteTableCellStart(bool isHeader);
    void WriteTableCellEnd(bool isHeader);
    void WriteImage(HtmlImage image);
    void WriteDiagnosticReplacement(string replacement);
}
```

- [ ] **Step 1: Écrire un test de contrat avec une implémentation factice**

Le test vérifie que chaque méthode reçoit les types exacts, qu'aucune méthode ne reçoit `HtmlDocument` ou une chaîne HTML brute, et qu'une implémentation factice peut capturer les appels.

- [ ] **Step 2: Exécuter le test pour vérifier l'échec**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~IHtmlFragmentWriterContractTests"`

Expected: échec de compilation attendu sur `IHtmlFragmentWriter`.

- [ ] **Step 3: Créer `IHtmlFragmentWriter.cs` avec la signature exacte ci-dessus**

Aucune surcharge n'accepte `string html`, `HtmlDocument` ou une propriété CSS arbitraire.

- [ ] **Step 4: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~IHtmlFragmentWriterContractTests"`

Expected: tous les tests `IHtmlFragmentWriterContractTests` passent.

### Task 6: Writer direct pour texte, paragraphes, titres et caractères

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/Html/DirectHtmlFragmentWriter.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/DirectHtmlFragmentWriterTextTests.cs`

**Interfaces:**
- Consumes: `IHtmlFragmentWriter`, `HtmlEncoders`, `HtmlDiagnostic`, `HtmlFragmentResult`.
- Produces:

```csharp
internal sealed class DirectHtmlFragmentWriter : IHtmlFragmentWriter
{
    internal DirectHtmlFragmentWriter(TextWriter output);
    internal IReadOnlyList<HtmlDiagnostic> Diagnostics { get; }
    internal HtmlFragmentResult GetResult();
}
```

- [ ] **Step 1: Écrire les tests TDD du rendu direct**

Assertions exactes :

```csharp
writer.WriteDocumentStart();
writer.WriteParagraphStart();
writer.WriteText("&<>", HtmlTextCharacteristics.None);
writer.WriteParagraphEnd();
writer.WriteDocumentEnd();
Assert.Equal("<p>&amp;&lt;&gt;</p>", writer.GetResult().Html);
```

Tester titres 1 à 6, `br`, l'encodage des apostrophes/guillemets en texte, `U+0000`, les caractères de contrôle, le non-disposal du `TextWriter` et les diagnostics `InvalidTextCharacter`.

- [ ] **Step 2: Exécuter les tests pour vérifier l'échec**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~DirectHtmlFragmentWriterTextTests"`

Expected: échec de compilation attendu sur `DirectHtmlFragmentWriter`.

- [ ] **Step 3: Implémenter les méthodes texte/structure de `DirectHtmlFragmentWriter`**

Écrire directement sur `TextWriter`, sans disposer l'objet. Maintenir une pile de balises ouvertes. Écrire les éléments de titre avec la balise correspondante après validation 1–6. Écrire `<br />` ou `<br>` doit utiliser une seule forme fixe choisie par cette implémentation ; forme retenue : `<br />`.

- [ ] **Step 4: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~DirectHtmlFragmentWriterTextTests"`

Expected: tous les tests `DirectHtmlFragmentWriterTextTests` passent.

### Task 7: Writer direct pour styles, liens, listes, tables et images

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/DirectHtmlFragmentWriter.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/DirectHtmlFragmentWriterSecurityTests.cs`

**Interfaces:**
- Consumes: `HtmlUriValidator`, `HtmlEncoders`, `HtmlTextCharacteristics`.
- Produces: implémentation des méthodes lien/liste/table/image de `IHtmlFragmentWriter`.

- [ ] **Step 1: Écrire les tests de styles et de sécurité**

Vérifier `Bold -> <strong>`, `Italic -> <em>`, `Underline -> <u>`, combinaisons imbriquées dans l'ordre `strong`, `em`, `u`, aucune sortie `style=`.

Vérifier `https://example.org`, `http://example.org`, `/relative`, `#section` sur `href`; `mailto:test@example.org` sur `href`; rejet de tous les protocoles interdits, protocol-relative, espaces et backslashes.

Vérifier que `mailto:` est rejeté pour `src`, que `data:`/`blob:`/`file:` sont rejetés pour `src`, que les attributs `alt` sont encodés séparément.

- [ ] **Step 2: Exécuter les tests pour vérifier l'échec**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~DirectHtmlFragmentWriterSecurityTests"`

Expected: échec initial sur les méthodes/lignes de sécurité non implémentées.

- [ ] **Step 3: Compléter `DirectHtmlFragmentWriter`**

Pour les caractéristiques simples, ouvrir les balises dans l'ordre `strong`, `em`, `u`, écrire le texte, puis fermer dans l'ordre inverse. Un lien refuse son ancre si `HtmlUriValidator.TryValidate` échoue et ajoute `UnsafeUri` avec action « lien rendu sans ancre ». Une image refuse `src` invalide et ajoute `ImageOmitted`; l'ajout de `alt` invalide ou dangereux utilise l'encodage attribut sans retrait du reste du modèle.

Écrire les listes avec `ul`/`ol`, les lignes `tr`, les cellules `th`/`td`, sans attribut autre que ceux explicitement validés.

- [ ] **Step 4: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~DirectHtmlFragmentWriterSecurityTests"`

Expected: tous les tests `DirectHtmlFragmentWriterSecurityTests` passent.

### Task 8: Traversée du modèle sémantique

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/Html/HtmlSemanticRenderer.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/HtmlSemanticRendererTests.cs`

**Interfaces:**
- Consumes: `HtmlSemanticModel`, `IHtmlFragmentWriter`, `HtmlDiagnostic`.
- Produces:

```csharp
internal sealed class HtmlSemanticRenderer
{
    internal HtmlSemanticRenderer(IHtmlFragmentWriter writer);
    internal HtmlFragmentResult Render(HtmlDocument document);
}
```

- [ ] **Step 1: Écrire les tests de traversée**

Tester document avec paragraphe, texte, caractère de saut de ligne, titre, liste, tableau, lien, image et champ. Tester texte `<b>safe</b>` qui doit être encodé littéralement. Tester une classe sémantique inconnue si elle est représentable par une sous-classe test uniquement ; elle doit produire `UnsupportedTag`.

- [ ] **Step 2: Exécuter les tests pour vérifier l'échec**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlSemanticRendererTests"`

Expected: échec de compilation attendu sur `HtmlSemanticRenderer`.

- [ ] **Step 3: Implémenter `HtmlSemanticRenderer.Render(HtmlDocument document)`**

Le renderer ouvre et ferme le document, puis dispatch chaque bloc/inline vers `IHtmlFragmentWriter`. `HtmlText` appelle `WriteText` avec `None`. `HtmlRun` ferme les enveloppes via les caractéristiques. `HtmlField` écrit `VisibleText` ou `WriteDiagnosticReplacement` selon une propriété de remplacement définie dans le modèle. Toute sous-classe/combinaison non reconnue ajoute `UnsupportedTag` et ne transmet aucun HTML brut.

- [ ] **Step 4: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlSemanticRendererTests"`

Expected: tous les tests `HtmlSemanticRendererTests` passent.

### Task 9: Arbre sémantique déséquilibré et HTML encapsulé

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/DirectHtmlFragmentWriter.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/Html/HtmlSemanticRenderer.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/HtmlSemanticSafetyTests.cs`

**Interfaces:**
- Consumes: toutes les interfaces internes définies dans les tâches précédentes.
- Produces: comportement final de sécurisation et fermeture des balises.

- [ ] **Step 1: Écrire les tests adversariaux**

Tester début de lien sans fin, fin de lien inattendue, début de table puis texte au niveau invalide, fin de document avec éléments ouverts, caractère HTML encapsulé `<script>alert(1)</script>`, chaîne issue d'un handler contenant `<img onerror=...>` et text alternatif contenant `" onerror="`.

Attendre un résultat sans `<script>`, sans `onerror`, sans balises dupliquées et avec `HtmlRawRejected`, `MalformedSemanticTree` ou `InvalidTextCharacter` selon la perte.

- [ ] **Step 2: Exécuter les tests pour vérifier l'échec**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlSemanticSafetyTests"`

Expected: échec initial sur le mécanisme de pile/HTML encapsulé.

- [ ] **Step 3: Implémenter la clôture sûre et le rejet de HTML brut**

Dans `DirectHtmlFragmentWriter`, maintenir une pile de balises ouvertes et refuser tout `End` ne correspondant pas au sommet. Écrire les commandes de clôture restantes dans `WriteDocumentEnd` seulement si elles peuvent être fermées sans produire une structure invalide. Ajouter `MalformedSemanticTree` pour les déséquilibres. Aucun chemin ne reçoit de chaîne HTML à sérialiser directement ; le renderer encode toute donnée texte ou attribut.

- [ ] **Step 4: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlSemanticSafetyTests"`

Expected: tous les tests `HtmlSemanticSafetyTests` passent.

### Task 10: Validation multi-cible et architecture finale

**Files:**
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/Html/HtmlWriterArchitectureTests.cs`
- Modify: `src/Coldwire.Rtf2Html/Coldwire.Rtf2Html.csproj` only if an existing multi-target setting or package is missing; do not add any HTML or AngleSharp dependency.

**Interfaces:**
- Consumes: assembly, projet, types internes HTML.
- Produces: preuve que le cœur reste indépendant et compatible.

- [ ] **Step 1: Écrire les tests d'architecture**

Vérifier que les types HTML ne référencent ni `RtfDocument`, ni `RtfLexer`, ni `RtfParserContext`, ni `RtfPipe`, ni QuestPDF, `System.Drawing`, WinForms ou WPF. Vérifier qu'il n'existe aucune méthode contenant `WriteRaw` dans les types HTML internes. Vérifier qu'aucune référence à AngleSharp n'est présente dans `Coldwire.Rtf2Html.csproj` et dans les fichiers HTML.

- [ ] **Step 2: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release --no-restore tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~HtmlWriterArchitectureTests"`

Expected: échec initial si une dépendance ou une référence interdite est détectée.

- [ ] **Step 3: Corriger uniquement les violations liées au writer HTML**

Ne modifier aucun fichier de production hors du dossier `Internal/Html` sauf une configuration nécessaire vérifiée comme absente. Ne pas ajouter de référence, paquet ou `InternalsVisibleTo` supplémentaire.

- [ ] **Step 4: Restaurer, construire les deux frameworks et exécuter les tests HTML**

Run: `dotnet restore`

Run: `dotnet build --configuration Release --no-restore`

Run: `dotnet test --configuration Release --no-build --filter "FullyQualifiedName~Html"`

Expected: restore réussi ; compilation réussie pour `net8.0` et `net472` ; tous les tests dont le nom qualifié contient `Html` passent.

- [ ] **Step 5: Exécuter la suite complète de façon non interactive**

Run: `dotnet test --configuration Release --no-build`

Expected: tous les tests existants et HTML passent, avec Microsoft.Testing.Platform.

- [ ] **Step 6: Effectuer le self-review du diff et des API internes**

Rechercher les occurrences de `WriteRaw`, les chaînes HTML acceptées dans les méthodes internes, les styles libres, les URI non validées, les attributs hors allowlist et les dépendances HTML tierces. Vérifier que `TextWriter` reste ouvert. Vérifier que toutes les méthodes `End` correspondent à une pile. Vérifier les deux frameworks dans la sortie de build.

## Self-Review

### Coverage de la spécification

- modèle sémantique : Task 1 ;
- interface découplée : Task 5 ;
- writer direct : Tasks 6–7 ;
- allowlist balises/attributs/styles : Tasks 6–7 ;
- encodage texte/attribut : Task 2 ;
- URI : Tasks 4 et 7 ;
- styles : Task 7 ;
- diagnostics : Tasks 3, 6, 7 et 9 ;
- HTML encapsulé : Tasks 8 et 9 ;
- stratégie future AngleSharp : Task 10, par absence de dépendance et isolation de l'interface ;
- mémoire/performance : écriture séquentielle, pile bornée et aucun DOM définis dans Tasks 5–9 ;
- compatibilité : Task 10 ;
- tests adversariaux : Tasks 2, 4, 7, 9 et 10 ;
- décisions de builder laissées à l'exécution : noms internes et choix de pool/collection déjà figés dans le plan lorsque nécessaires.

### Step Scan

Chaque étape indique un test, une signature ou un résultat vérifiable. Les détails de corps restent limités aux invariants que les tests ne déterminent pas entièrement.

### Type Consistency

Les noms `HtmlUri`, `HtmlUriContext`, `HtmlTextCharacteristics`, `HtmlDiagnostic`, `HtmlFragmentResult`, `IHtmlFragmentWriter` et `DirectHtmlFragmentWriter` sont utilisés avec les mêmes signatures dans toutes les tâches.
