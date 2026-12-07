# RtfParser State Architecture Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Remplacer la logique centralisée de `RtfParser.Parse` par un contexte partagé et des handlers enregistrés, sans AST persistant ni croissance de switch.

**Architecture:** Le lexer reste paresseux. Un `RtfParserContext` unique porte l'encodage, les scopes, Unicode, les buffers différés, les diagnostics et le strict mode. Un registre résout les handlers de contrôle, symbole, groupe, texte et binaire; la pile utilise des frames transitoires seulement.

**Tech Stack:** C# 12, .NET 8, .NET Framework 4.7.2, xUnit v3 avec Microsoft.Testing.Platform.

**Spec:** `docs/superpowers/specs/2026-12-07-rtf-parser-state-architecture-design.md`

## Global Constraints

- Aucun AST/deep copy/cache persistant n'est nécessaire.
- `RtfLexer.ReadAll()` reste paresseux et produit un token à la fois.
- Les sources `Stream`, `TextReader` et `string` restent ouvertes ou inchangées selon leur contrat actuel.
- `\binN` consomme exactement ses octets hors décodage; une troncature reste globale.
- Les limites temporaires restent 16 Mo, 256 scopes et 500 000 tokens.
- Les anomalies locales restent récupérables sauf code strict explicitement sélectionné.
- Les erreurs globales restent `RtfParseException`, `RtfLimitException` ou `RtfStrictModeException`.
- Cible `net8.0` et `net472`; aucune nouvelle dépendance ni dépendance à QuestPDF, HTML-to-PDF, WinForms, WPF ou `System.Drawing`.
- Les types internes ne deviennent pas publics.
- Le markdown et le code suivent `.editorconfig`.

## Review Focus

- **Changement de page de code entre deux octets ou buffers différés:** aucune régénération rétroactive du texte déjà lu; propriété: un changement `\ansicpg1252` puis `\'e9` produit `é`, et `\ansicpg65001` avant `\'e2\'82\'ac` produit `€`. Test propriétaire: Task 4.
- **Windows-1252 au lieu de ISO-8859-1:** les octets 0x80–0x9F doivent suivre Windows-1252 sans dépendance externe. Test propriétaire: Task 4.
- **Scope ignoré avec texte voisin:** fermeture du groupe ou du groupe parent sans supprimer le texte après sa fermeture. Test propriétaire: Task 3.
- **Unicode sur plusieurs frontières:** paires UTF-16 valides, surrogates isolés, fallback `\ucN` et EOF différé. Test propriétaire: Task 5.
- **Récupération strict/best-effort:** diagnostic non sélectionné continue; code sélectionné lance immédiatement `RtfStrictModeException`; aucune erreur globale n'est transformée en diagnostic. Test propriétaire: Task 6.

---

### Task 1: Définir le contexte partagé et les frames transitoires

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/RtfParserContext.cs`
- Create: `src/Coldwire.Rtf2Html/Internal/RtfScopeFrame.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfDiagnostics.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfParserArchitectureTests.cs`

**Interfaces:**
- Consumes:
  - `RtfSource`
  - `RtfToken`
  - `RtfDiagnostic`
  - `RtfDiagnosticSeverity`
  - `RtfDiagnosticCode`
  - `RtfDiagnosticConstruction`
  - `ISet<RtfDiagnosticCode>`
- Produces:
  - `internal sealed class RtfScopeFrame`
  - `internal RtfScopeFrame(RtfScopeFrame? parent)`
  - `internal RtfScopeFrame? Parent`
  - `internal bool IsIgnored`
  - `internal sealed class RtfParserContext`
  - `internal RtfParserContext(RtfSource source, ISet<RtfDiagnosticCode> strictCodes)`
  - `internal RtfDocument Document`
  - `internal RtfDiagnostic AddDiagnostic(RtfDiagnosticSeverity severity, RtfDiagnosticCode code, string message, string action, RtfDiagnosticConstruction construction, int? sourceOffset)`
  - `internal void PushScope()`
  - `internal void PopScope()`
  - `internal bool IsCurrentScopeIgnored`
  - `internal Stack<RtfScopeFrame> Scopes`
  - `internal StringBuilder VisibleText`
  - `internal List<RtfDiagnostic> Diagnostics`

- [ ] **Step 1: Écrire les tests d'architecture du contexte**

Dans `RtfParserArchitectureTests.cs`, ajouter:

```csharp
[Fact]
public void RtfParserContext_StrictCodeThrowsImmediately()
{
    var strictCodes = new HashSet<RtfDiagnosticCode>
    {
        RtfDiagnosticCode.TextDegradation,
    };
    var context = new RtfParserContext(new RtfSource("{\\rtf1}"), strictCodes);

    Assert.Throws<RtfStrictModeException>(() =>
        context.AddDiagnostic(
            RtfDiagnosticSeverity.Error,
            RtfDiagnosticCode.TextDegradation,
            "test",
            "test",
            RtfDiagnosticConstruction.Text,
            0));
}

[Fact]
public void RtfParserContext_UnselectedStrictCodeKeepsContext()
{
    var strictCodes = new HashSet<RtfDiagnosticCode>
    {
        RtfDiagnosticCode.UnknownCodePage,
    };
    var context = new RtfParserContext(new RtfSource("{\\rtf1}"), strictCodes);

    var diagnostic = context.AddDiagnostic(
        RtfDiagnosticSeverity.Error,
        RtfDiagnosticCode.TextDegradation,
        "test",
        "test",
        RtfDiagnosticConstruction.Text,
        0);

    Assert.Single(context.Diagnostics);
    Assert.Same(diagnostic, context.Diagnostics[0]);
}

[Fact]
public void RtfScopeFrame_InheritsIgnoredState()
{
    var context = new RtfParserContext(
        new RtfSource("{\\rtf1}"),
        new HashSet<RtfDiagnosticCode>());
    context.Scopes.Peek().IsIgnored = true;

    context.PushScope();

    Assert.True(context.IsCurrentScopeIgnored);
}
```

- [ ] **Step 2: Exécuter les tests pour vérifier qu'ils échouent**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: les trois tests échouent parce que `RtfParserContext` et `RtfScopeFrame` n'existent pas encore, ou leur compile échoue avec les noms exacts ci-dessus.

- [ ] **Step 3: Implémenter `RtfScopeFrame`**

Créer `RtfScopeFrame.cs` avec parent nullable, propriété `IsIgnored` initialisée à `false`, et aucune liste d'enfants.

- [ ] **Step 4: Implémenter `RtfParserContext`**

Créer `RtfParserContext.cs` avec une seule pile de scopes, un `StringBuilder VisibleText`, une `List<RtfDiagnostic> Diagnostics`, les valeurs Unicode/hexadécimal initiales minimales et l'opération `AddDiagnostic`.

`AddDiagnostic` crée le diagnostic, l'ajoute, puis lance `RtfStrictModeException` lorsque `strictCodes.Contains(code)`.

- [ ] **Step 5: Rendre les propriétés de diagnostic internes non-nullables**

Modifier `RtfDiagnostics.cs` pour que `Severity`, `Code` et `Construction` soient des propriétés non-nullables. Conserver `SourceOffset` nullable.

- [ ] **Step 6: Exécuter les tests du contexte**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: PASS; les tests existants continuent de passer après adaptation des types internes.

### Task 2: Ajouter le registre de handlers et retirer le switch central du parser

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/RtfTokenHandlerRegistry.cs`
- Create: `src/Coldwire.Rtf2Html/Internal/RtfTokenHandlers.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfParserArchitectureTests.cs`

**Interfaces:**
- Consumes:
  - `RtfParserContext`
  - `RtfTokenKind`
  - `RtfToken`
  - `RtfControlWordToken`
  - `RtfControlSymbolToken`
  - `RtfTextToken`
  - `RtfBinaryToken`
- Produces:
  - `internal interface IRtfTokenHandler`
  - `void Handle(RtfParserContext context, RtfToken token)`
  - `internal sealed class RtfTokenHandlerRegistry`
  - `internal RtfTokenHandlerRegistry()`
  - `internal void RegisterControlWord(string name, IRtfTokenHandler handler)`
  - `internal void RegisterControlSymbol(char symbol, IRtfTokenHandler handler)`
  - `internal void RegisterTokenKind(RtfTokenKind kind, IRtfTokenHandler handler)`
  - `internal IRtfTokenHandler Resolve(RtfToken token)`

- [ ] **Step 1: Ajouter les tests de résolution déterministe**

Dans `RtfParserArchitectureTests.cs`, ajouter:

```csharp
[Fact]
public void RtfTokenHandlerRegistry_ResolvesExactControlBeforeFallback()
{
    var registry = new RtfTokenHandlerRegistry();
    var exact = new RtfTestHandler();
    var fallback = new RtfTestHandler();
    registry.RegisterControlWord("unknown", exact);
    registry.RegisterTokenKind(RtfTokenKind.ControlWord, fallback);

    var resolved = registry.Resolve(
        new RtfControlWordToken("unknown", null, 0));

    Assert.Same(exact, resolved);
}

[Fact]
public void RtfTokenHandlerRegistry_ResolvesUnknownControlToFallback()
{
    var registry = new RtfTokenHandlerRegistry();
    var fallback = new RtfTestHandler();
    registry.RegisterTokenKind(RtfTokenKind.ControlWord, fallback);

    var resolved = registry.Resolve(
        new RtfControlWordToken("other", null, 0));

    Assert.Same(fallback, resolved);
}

[Fact]
public void RtfTokenHandlerRegistry_ResolvesGroupKinds()
{
    var registry = new RtfTokenHandlerRegistry();
    var start = new RtfTestHandler();
    var end = new RtfTestHandler();
    registry.RegisterTokenKind(RtfTokenKind.GroupStart, start);
    registry.RegisterTokenKind(RtfTokenKind.GroupEnd, end);

    Assert.Same(start, registry.Resolve(new RtfGroupStartToken(0)));
    Assert.Same(end, registry.Resolve(new RtfGroupEndToken(1)));
}
```

- [ ] **Step 2: Exécuter les tests pour vérifier qu'ils échouent**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: FAIL avec absence de `RtfTokenHandlerRegistry` ou noms non définis.

- [ ] **Step 3: Implémenter le registre**

Créer `RtfTokenHandlerRegistry.cs` avec correspondance exacte par nom de control word, correspondance exacte par symbole, puis fallback par `RtfTokenKind`. Une correspondance exact contrôle le fallback; aucune correspondance multiple ne modifie l'état.

- [ ] **Step 4: Implémenter les handlers internes minimaux**

Créer `RtfTokenHandlers.cs` pour le dispatch de groupe, control word, control symbol, texte et binaire vers les mutations déjà existantes du parser.

Les handlers restent stateless: ils utilisent uniquement `RtfParserContext` et le token courant.

- [ ] **Step 5: Réécrire la boucle de `RtfParser.Parse`**

Modifier `RtfParser.cs` pour créer le contexte, instancier le lexer et le registre, puis traiter uniquement:

```csharp
foreach (var token in lexer.ReadAll())
{
    registry.Resolve(token).Handle(context, token);
}
return context.Document;
```

Le switch central sur les types de token doit être supprimé.

- [ ] **Step 6: Exécuter les tests**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: PASS; les tests `RtfParserTests`, `RtfLexerTests`, `RtfStrictModeTests` et `RtfDiagnosticsTests` continuent de passer.

### Task 3: Migrer les scopes ignorés et supprimer l'arborescence persistante

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfDocument.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfTokenHandlers.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfParserTests.cs`

**Interfaces:**
- Consumes:
  - `RtfScopeFrame`
  - `RtfParserContext`
  - `RtfGroupStartToken`
  - `RtfGroupEndToken`
- Produces:
  - `internal sealed class RtfDocument`
  - `internal RtfDocument(IReadOnlyList<RtfDiagnostic> diagnostics, string visibleText)`
  - `internal IReadOnlyList<RtfDiagnostic> Diagnostics`
  - `internal string VisibleText`
  - suppression de `RtfDocument.RootGroups`
  - suppression de `RtfGroup` et de ses listes `Groups`/`Tokens`

- [ ] **Step 1: Ajouter les tests de scopes par la sortie visible**

Dans `RtfParserTests.cs`, ajouter ou conserver ces assertions:

```csharp
[Fact]
public void RtfParser_IgnoresFontTableAndKeepsFollowingText()
{
    var document = RtfParser.Parse(
        new RtfSource(@"{\rtf1\ansi{\fonttbl{\f0 Arial;}}Texte}"));

    Assert.Equal("Texte", document.VisibleText);
}

[Fact]
public void RtfParser_UnknownDestinationKeepsFollowingText()
{
    var document = RtfParser.Parse(
        new RtfSource(@"{\rtf1\ansi{\*\unknown}Fin}"));

    Assert.Equal("Fin", document.VisibleText);
}

[Fact]
public void RtfParser_UnbalancedGroupKeepsVisibleTextAndAddsDiagnostic()
{
    var document = RtfParser.Parse(
        new RtfSource(@"{\rtf1\ansi Bonjour"));

    Assert.Equal("Bonjour", document.VisibleText);
    Assert.Contains(document.Diagnostics, diagnostic =>
        diagnostic.Code == RtfDiagnosticCode.UnbalancedGroup);
}
```

- [ ] **Step 2: Exécuter les tests pour vérifier l'état initial**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: les tests existants passent déjà; aucun nouvel échec ne valide encore la suppression interne de l'arborescence.

- [ ] **Step 3: Réduire `RtfDocument`**

Modifier `RtfDocument.cs` pour supprimer `RtfGroup`, `RootGroups` et les listes de tokens. Conserver uniquement `Diagnostics` et `VisibleText`.

- [ ] **Step 4: Implémenter les handlers de groupe avec frames**

Sur `RtfGroupStartToken`, pousser un frame après la limite de profondeur. Sur `RtfGroupEndToken`, finaliser les buffers différés puis retirer le frame. Hériter l'état ignoré du frame parent sans copier de sous-arbre.

- [ ] **Step 5: Tester que le scope est fermé sans texte perdu**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: PASS pour les tests fonttbl, unknown, texte suivant et groupe non fermé.

### Task 4: Centraliser encodage, Windows-1252 et buffers hexadécimaux

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParserContext.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfTokenHandlers.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfParserTests.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfLexerTests.cs`

**Interfaces:**
- Produces:
  - `internal Encoding TextEncoding`
  - `internal void ChangeEncoding(int codePage, int sourceOffset)`
  - `internal void FlushPendingHexBytes(int? sourceOffset)`
  - `internal void AddHexByte(byte value)`
  - `internal Encoding TryGetEncoding(int codePage)` dans le contexte ou son handler de page de code

- [ ] **Step 1: Ajouter les tests encodage**

Dans `RtfParserTests.cs`, ajouter:

```csharp
[Fact]
public void RtfParser_Windows1252DecodesEuroPositionByte()
{
    var document = RtfParser.Parse(
        new RtfSource(@"{\rtf1\ansi\ansicpg1252\'80}"));

    Assert.Equal("€", document.VisibleText);
}

[Fact]
public void RtfParser_Windows1252DecodesSmartQuote()
{
    var document = RtfParser.Parse(
        new RtfSource(@"{\rtf1\ansi\ansicpg1252\'93}"));

    Assert.Equal("\u201D", document.VisibleText);
}

[Fact]
public void RtfParser_StreamChangeToUtf8AcrossReadBlocks()
{
    var bytes = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg65001 ");
    var euro = new byte[] { 0xe2, 0x82, 0xac };
    using var stream = new MemoryStream(
        bytes.Concat(euro).Concat(Encoding.ASCII.GetBytes("}")).ToArray());

    var document = RtfParser.Parse(new RtfSource(stream));

    Assert.Equal("€", document.VisibleText);
}
```

- [ ] **Step 2: Exécuter les tests pour vérifier l'échec attendu**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: échec sur les octets Windows-1252 couverts par ISO-8859-1 ou sur la frontière de flux UTF-8.

- [ ] **Step 3: Corriger la résolution 1252/65001**

Dans `TryGetEncoding` ou le handler `ansicpg/cpg`, associer 1252 à un encoding strict Windows-1252. Associer 65001 à UTF-8 strict. Conserver l'encodage courant sur toute autre page et appeler `AddDiagnostic(UnknownCodePage, ...)`.

- [ ] **Step 4: Centraliser le flush hexadécimal**

Avant chaque changement d'encodage, appeler `FlushPendingHexBytes` avec l'offset du contrôle. Les octets déjà visibles ne sont pas décodés à nouveau. Mettre à jour ensuite `RtfStreamReader.Encoding` puis le décoder de contexte.

- [ ] **Step 5: Protéger le décoder stream aux changements**

Modifier `RtfStreamReader.Encoding` pour finaliser ou remplacer correctement l'état incomplet à la frontière définie. Aucun octet binaire n'entre dans `_decoder`.

- [ ] **Step 6: Exécuter les tests encodage**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: PASS pour 1252, UTF-8, lectures artificielles, pages inconnues et propriété du stream.

### Task 5: Centraliser Unicode RTF, surrogates et fallback

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParserContext.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfTokenHandlers.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfParserTests.cs`

**Interfaces:**
- Produces:
  - `internal int UnicodeFallbackCount`
  - `internal int UnicodeFallback`
  - `internal int? PendingHighSurrogate`
  - `internal int? PendingHighSurrogateOffset`
  - `internal void AddUnicodeValue(int rawValue, int sourceOffset)`
  - `internal void AddIsolatedHighSurrogateDiagnostic(int? sourceOffset)`
  - `internal void FlushPendingUnicode(int? sourceOffset)`
  - `internal void ConsumeTextFallback(string text, int sourceOffset)`

- [ ] **Step 1: Ajouter les tests Unicode manquants ou conserver les tests existants**

Dans `RtfParserTests.cs`, ajouter:

```csharp
[Fact]
public void RtfParser_LowSurrogateFollowedByTextUsesReplacementOnce()
{
    var document = RtfParser.Parse(
        new RtfSource(@"{\rtf1\ansi\uc1\u-10240?Fin}"));

    Assert.Equal("\uFFDFFin", document.VisibleText);
}

[Fact]
public void RtfParser_HighSurrogateWithoutLowSurrogateIsReplacement()
{
    var document = RtfParser.Parse(
        new RtfSource(@"{\rtf1\ansi\uc1\u55296?\u945?}"));

    Assert.Equal("\uFFFDα", document.VisibleText);
}

[Fact]
public void RtfParser_UcFallbackRemovesOnlyDeclaredCharacters()
{
    var document = RtfParser.Parse(
        new RtfSource(@"{\rtf1\ansi\uc2\u945ab}"));

    Assert.Equal("αb", document.VisibleText);
}
```

- [ ] **Step 2: Exécuter les tests pour vérifier l'échec initial**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: les nouveaux tests échouent si le contexte Unicode n'est pas encore centralisé ou si les positions de substitution sont incorrectes.

- [ ] **Step 3: Centraliser Unicode dans le contexte**

Déplacer `unicodeFallbackCount`, `unicodeFallback`, `pendingHighSurrogate` et `pendingHighSurrogateOffset` dans `RtfParserContext`. Les handlers utilisent uniquement ces méthodes contextuelles.

- [ ] **Step 4: Finaliser Unicode aux frontières**

Finaliser les surrogates isolés avant contrôle autre que `u`, début/fin de groupe, texte ou EOF. Ajouter un seul diagnostic `TextDegradation` par isolement.

- [ ] **Step 5: Exécuter les tests Unicode**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: PASS pour les paires valides, surrogates isolés, fallback `uc` et texte suivant.

### Task 6: Finaliser strict mode, diagnostics stream et budgets mémoire

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParserContext.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfDocument.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfStrictModeTests.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfLimitsTests.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfDiagnosticsTests.cs`

**Interfaces:**
- Produces:
  - `internal RtfDocument Document`
  - `internal void FinalizeDocument()`
  - `internal IReadOnlyList<RtfDiagnostic> DrainDiagnostics()` inchangé
  - aucune propriété `RtfDocument.RootGroups`
  - aucune propriété `RtfGroup.Groups`/`RtfGroup.Tokens`

- [ ] **Step 1: Ajouter ou maintenir les tests strict/limites**

Dans les fichiers de test existants, garantir:

```csharp
[Fact]
public void RtfParser_StrictTextDegradationThrowsForSurrogate()
{
    var strictCodes = new HashSet<RtfDiagnosticCode>
    {
        RtfDiagnosticCode.TextDegradation,
    };

    Assert.Throws<RtfStrictModeException>(() =>
        RtfParser.Parse(
            new RtfSource(@"{\rtf1\ansi\u55296?}"),
            strictCodes));
}

[Fact]
public void RtfParser_NonSelectedStrictCodeKeepsUnbalancedGroupRecovery()
{
    var strictCodes = new HashSet<RtfDiagnosticCode>
    {
        RtfDiagnosticCode.UnknownCodePage,
    };

    var document = RtfParser.Parse(
        new RtfSource(@"{\rtf1\ansi Bonjour"),
        strictCodes);

    Assert.Equal("Bonjour", document.VisibleText);
}

[Fact]
public void RtfLimitException_StreamAndTokenLimitsRemainTyped()
{
    Assert.Throws<RtfLimitException>(() =>
        RtfParser.Parse(new RtfSource(
            new MemoryStream(new byte[(16 * 1024 * 1024) + 1]))));
    Assert.Throws<RtfLimitException>(() =>
        RtfParser.Parse(new RtfSource(
            new string('{', 257) + new string('}', 257))));
    Assert.Throws<RtfLimitException>(() =>
        _ = new RtfLexer(new RtfSource(
            string.Concat(Enumerable.Repeat("{}", 500001))))
            .ReadAll()
            .ToArray());
}

[Fact]
public void RtfParser_TruncatedBinaryRemainsGlobalError()
{
    var source = new RtfSource(
        new MemoryStream(Encoding.ASCII.GetBytes(@"{\rtf1\ansi\bin8 abc}")));

    Assert.Throws<RtfParseException>(() => RtfParser.Parse(source));
}

[Fact]
public void RtfParser_StreamDiagnosticsRemainInSourceOrder()
{
    var bytes = Encoding.ASCII.GetBytes(
        @"{\rtf1\ansi " + "\u00e2\u0082");
    using var stream = new MemoryStream(bytes);

    var document = RtfParser.Parse(new RtfSource(stream));
    var streamDiagnostics = document.Diagnostics
        .Where(diagnostic => diagnostic.Construction ==
            RtfDiagnosticConstruction.Stream)
        .ToArray();

    Assert.True(streamDiagnostics.Length >= 1);
    Assert.True(Enumerable.Range(0, streamDiagnostics.Length - 1)
        .All(index => streamDiagnostics[index].SourceOffset
            <= streamDiagnostics[index + 1].SourceOffset));
}
```

- [ ] **Step 2: Exécuter les tests pour établir l'état rouge**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: les tests strict/limites existants passent probablement; les assertions ajoutées sur l'absence d'AST ou l'autorité du contexte doivent échouer avant la migration finale.

- [ ] **Step 3: Implémenter la finalisation unique**

`RtfParserContext.FinalizeDocument` finalise les hexadécimaux, surrogates isolés, drains stream restant et les scopes ouverts. Un groupe mal fermé ajoute une seule fois `UnbalancedGroup`; un strict sélectionné peut arrêter la finalisation immédiatement.

- [ ] **Step 4: Supprimer les allocations persistantes de structure**

Supprimer `RtfGroup`, `RtfDocument.RootGroups`, `RtfGroup.Groups` et `RtfGroup.Tokens`. Ne pas conserver les tokens consommés ni les scopes fermés. Conserver uniquement texte visible, diagnostics et compteurs requis.

- [ ] **Step 5: Vérifier la limite et l'ordre**

Run: `dotnet test tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --configuration Release --no-restore`

Expected: PASS pour strict mode, diagnostics, profondeur, taille, tokens, groupes non fermés et payloads.

### Task 7: Vérification finale des deux frameworks

**Files:**
- Modify: aucun nouveau fichier si toutes les migrations sont terminées
- Test: tous les tests internes existants et les nouveaux tests d'architecture

**Interfaces:**
- Aucune nouvelle interface publique.
- Vérifier toutes les signatures internes de `RtfParser.Parse`, `RtfLexer.ReadAll`, `RtfSource`, `RtfStreamReader`, exceptions et `RtfDocument`.

- [ ] **Step 1: Exécuter la restauration**

Run: `dotnet restore`

Expected: `restore` termine sans erreur ni modification du manifeste.

- [ ] **Step 2: Compiler Release sans restore**

Run: `dotnet build --configuration Release --no-restore`

Expected: PASS pour `net8.0` et `net472`; aucun warning bloquant ajouté.

- [ ] **Step 3: Exécuter tous les tests**

Run: `dotnet test --configuration Release --no-build`

Expected: tous les tests Microsoft.Testing.Platform passent; aucun outil de comparaison visuelle Verify n'est lancé.

- [ ] **Step 4: Vérifier la portée mémoire du diff**

Run: `git --no-pager diff --stat && git --no-pager diff -- src/Coldwire.Rtf2Html/Internal/RtfDocument.cs src/Coldwire.Rtf2Html/Internal/RtfParser.cs src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs`

Expected: aucune collection persistante de scopes/tokens ajoutée; aucune dépendance externe ajoutée; aucun fichier `bin`, `obj` ou résultat de test suivi.

- [ ] **Step 5: Vérifier les APIs internes**

Run: `git --no-pager diff --stat`

Expected: seules les modifications prévues aux fichiers internes/tests sont présentes, aucune API publique ni paquet ajouté.

- [ ] **Step 6: Créer un commit uniquement si demandé par l'approche d'exécution**

Run: `git add src tests && git commit -m "refactor: share RTF parser state"`

Expected: commit créé; aucun fichier `bin`, `obj`, package ou test artifact inclus.

## Self-Review

- **Spec coverage:** tâches 1–2 couvrent contexte/registre, tâche 3 scopes/scope ignored/AST, tâche 4 encodages, tâche 5 Unicode, tâche 6 strict/diagnostics/limites, tâche 7 vérification finale.
- **Step granularity:** chaque étape fournit un test, une signature, un algorithme ou une vérification exact(e); aucune étape n'utilise « gérer correctement » ou « ajouter les validations nécessaires » sans comportement testable.
- **Type consistency:** les noms utilisés dans les Interfaces et les tâches sont cohérents: `RtfParserContext`, `RtfScopeFrame`, `IRtfTokenHandler`, `RtfTokenHandlerRegistry`, `RtfDocument`, `RtfDiagnostic`, `RtfStrictModeException`.
- **Review Focus:** les cinq classes sont liées à une tâche qui teste la condition, avec un comportement attendu explicite.
- **Proportion:** le plan reste orienté décisions, tests et signatures; il ne reproduit pas les corps d'implémentation des handlers.
