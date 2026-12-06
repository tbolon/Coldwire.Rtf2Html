# Diagnostics et récupération textuelle — Plan d'implémentation

> **Pour les agents :** SOUS-COMPÉTENCE REQUISE : use `superpowers:subagent-driven-development` ou `superpowers:executing-plans` pour exécuter ce plan tâche par tâche. Les étapes utilisent la syntaxe `- [ ]`.

**Goal:** Remplacer les anciens codes internes par quatre diagnostics larges structurés tout en conservant la récupération textuelle et un mode strict limité à une sélection de codes.

**Architecture:** Étendre `RtfDiagnostic` avec une sévérité, une construction et un code enum, puis centraliser la création des diagnostics dans `RtfParser`. Conserver les exceptions globales séparées. Le mode strict reste interne et optionnel.

**Tech Stack:** C# 12, .NET `net8.0`/`net472`, xUnit v3, Microsoft.Testing.Platform.

**Spec:** `docs/superpowers/specs/2026-12-06-diagnostics-recovery-design.md`

## Contraintes globales

- C# 12 sur `net8.0` et `net472`.
- Catalogue initial limité à quatre codes.
- Aucun ancien code interne conservé comme alias.
- `UNSUPPORTED-CONSTRUCTION` et `UNKNOWN-CODEPAGE` sont des `Warning`.
- `TEXT-DEGRADATION` et `UNBALANCED-GROUP` sont des `Error`.
- Aucun diagnostic local ne devient fatal sauf s'il est explicitement sélectionné.
- Les erreurs globales restent des exceptions typées.
- Les offsets temporaires restent l'offset octet pour `Stream` et caractère pour `TextReader/string`.
- Aucun type public nouveau.
- Aucun package de production ajouté.
- Aucun HTML, handling d'image ou API publique ajouté.

## Review Focus

- Anomalie sans `Severity` ou `Construction` : un diagnostic incomplet doit échouer au test du modèle. Test dans **Task 1**.
- Texte suivant une anomalie : un groupe inconnu ou une page inconnue ne doit pas supprimer `Fin` ou `café`. Test dans **Task 2**.
- Unbalanced-groupe : conserver le texte lisible et ajouter `UNBALANCED-GROUP` avec une action explicite. Test dans **Task 2**.
- Strict par code : sélectionner `TEXT-DEGRADATION` rend l'entrée fatale ; sélectionner `UNKNOWN-CODEPAGE` laisse les autres diagnostics récupérables. Test dans **Task 3**.
- Ancien code dans les tests : aucune occurrence de `UNKNOWN-CONTROL`, `BINARY-IGNORED`, `INVALID-HEX-ESCAPE`, `INVALID-UNICODE-VALUE`, `INVALID-SURROGATE`, `INVALID-UTF8-SEQUENCE` ou `UNBALANCED-GROUP` ne doit rester comme code de diagnostic. Test dans **Task 4**.

---

### Task 1: Structurer le modèle de diagnostic interne

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfDiagnostics.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfDiagnosticsTests.cs`

**Interfaces:**
- Produces:
  - `internal enum RtfDiagnosticSeverity { Warning, Error }`
  - `internal enum RtfDiagnosticCode { UnsupportedConstruction, TextDegradation, UnbalancedGroup, UnknownCodePage }`
  - `internal enum RtfDiagnosticConstruction { ControlWord, ControlSymbol, Group, Binary, Unicode, CodePage, Stream, Text }`
  - `RtfDiagnostic(Severity, Code, Message, Action, Construction, SourceOffset)`.

- [ ] **Step 1: Écrire les tests du modèle**

Créer `tests/Coldwire.Rtf2Html.Tests/Internal/RtfDiagnosticsTests.cs` dans le namespace `Coldwire.Rtf2Html.Internal`.

Ajouter :

```csharp
[Fact]
public void RtfDiagnostic_ExposesSeverityCodeAndConstruction()
{
    var diagnostic = new RtfDiagnostic(
        RtfDiagnosticSeverity.Warning,
        RtfDiagnosticCode.UnsupportedConstruction,
        "Construction ignorée.",
        "Le groupe associé est ignoré.",
        RtfDiagnosticConstruction.Group,
        42);

    Assert.Equal(RtfDiagnosticSeverity.Warning, diagnostic.Severity);
    Assert.Equal(RtfDiagnosticCode.UnsupportedConstruction, diagnostic.Code);
    Assert.Equal(RtfDiagnosticConstruction.Group, diagnostic.Construction);
    Assert.Equal(42, diagnostic.SourceOffset);
}
```

- [ ] **Step 2: Exécuter le test ciblé et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfDiagnosticsTests.RtfDiagnostic_ExposesSeverityCodeAndConstruction"`

Attendu : erreur de compilation sur les enums ou le nouveau constructeur.

- [ ] **Step 3: Ajouter les types internes**

Ajouter les trois enums dans `RtfDiagnostics.cs`.

Remplacer le champ string `Code` par `RtfDiagnosticCode`.

Ajouter les propriétés `Severity`, `Construction` et conserver `Message`, `Action`, `SourceOffset`.

- [ ] **Step 4: Exécuter le test ciblé**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfDiagnosticsTests.RtfDiagnostic_ExposesSeverityCodeAndConstruction"`

Attendu : le test passe.

- [ ] **Step 5: Commit**

```bash
git add src/Coldwire.Rtf2Html/Internal/RtfDiagnostics.cs tests/Coldwire.Rtf2Html.Tests/Internal/RtfDiagnosticsTests.cs
git commit -m "feat: structure RTF diagnostics"
```

### Task 2: Émettre les quatre codes dans le parser

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfParserTests.cs`

**Interfaces:**
- Consumes: `RtfDiagnosticSeverity`, `RtfDiagnosticCode`, `RtfDiagnosticConstruction`, `RtfDiagnostic`.
- Produces:
  - chaque anomalie locale utilise exactement un des quatre codes ;
  - les diagnostics suivent l'ordre de lecture ;
  - le texte suivant reste visible.

- [ ] **Step 1: Ajouter les tests de mapping**

Dans `RtfParserTests.cs`, ajouter :

```csharp
[Fact]
public void RtfParser_UnknownControlUsesUnsupportedConstruction()
{
    var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi{\*\unknown}Fin}"));

    Assert.Contains(document.Diagnostics, diagnostic =>
        diagnostic.Code == RtfDiagnosticCode.UnsupportedConstruction &&
        diagnostic.Severity == RtfDiagnosticSeverity.Warning &&
        diagnostic.Construction == RtfDiagnosticConstruction.ControlWord);
    Assert.Equal("Fin", document.VisibleText);
}

[Fact]
public void RtfParser_UnknownCodePageUsesUnknownCodePage()
{
    var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\ansicpg9999 caf\'e9}"));

    Assert.Contains(document.Diagnostics, diagnostic =>
        diagnostic.Code == RtfDiagnosticCode.UnknownCodePage &&
        diagnostic.Severity == RtfDiagnosticSeverity.Warning &&
        diagnostic.Construction == RtfDiagnosticConstruction.CodePage);
}

[Fact]
public void RtfParser_UnbalancedGroupUsesErrorAndKeepsText()
{
    var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi Bonjour"));

    Assert.Equal("Bonjour", document.VisibleText);
    Assert.Contains(document.Diagnostics, diagnostic =>
        diagnostic.Code == RtfDiagnosticCode.UnbalancedGroup &&
        diagnostic.Severity == RtfDiagnosticSeverity.Error &&
        diagnostic.Construction == RtfDiagnosticConstruction.Group);
}
```

- [ ] **Step 2: Exécuter les tests ciblés et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfParserTests.RtfParser_UnknownControlUsesUnsupportedConstruction|FullyQualifiedName~RtfParserTests.RtfParser_UnknownCodePageUsesUnknownCodePage|FullyQualifiedName~RtfParserTests.RtfParser_UnbalancedGroupUsesErrorAndKeepsText"`

Attendu : les enums/codes n'existent pas ou les anciens codes sont encore émis.

- [ ] **Step 3: Remplacer les anciens codes**

Remplacer dans `RtfParser` et `RtfStreamReader` toute émission de code local par une des quatre valeurs.

- `UNKNOWN-CONTROL`, `BINARY-IGNORED` -> `UnsupportedConstruction`.
- `INVALID-HEX-ESCAPE`, `INVALID-UNICODE-VALUE`, `INVALID-SURROGATE`, `INVALID-UTF8-SEQUENCE`, `INVALID-BINARY-LENGTH` -> `TextDegradation`.
- `UNBALANCED-GROUP` -> `UnbalancedGroup`.
- `UNKNOWN-CODEPAGE` -> `UnknownCodePage`.

Conserver les détails précis dans `Message` et `Action`.

- [ ] **Step 4: Ajouter les sévérités**

Appliquer :

- `UnsupportedConstruction` / `UnknownCodePage` -> `Warning`.
- `TextDegradation` / `UnbalancedGroup` -> `Error`.

- [ ] **Step 5: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfParserTests.RtfParser_UnknownControlUsesUnsupportedConstruction|FullyQualifiedName~RtfParserTests.RtfParser_UnknownCodePageUsesUnknownCodePage|FullyQualifiedName~RtfParserTests.RtfParser_UnbalancedGroupUsesErrorAndKeepsText"`

Attendu : les trois diagnostics utilisent les nouveaux codes et le texte reste visible.

- [ ] **Step 6: Commit**

```bash
git add src/Coldwire.Rtf2Html/Internal/RtfDiagnostics.cs src/Coldwire.Rtf2Html/Internal/RtfParser.cs src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs tests/Coldwire.Rtf2Html.Tests/Internal/RtfParserTests.cs
git commit -m "feat: map RTF anomalies to lightweight diagnostics"
```

### Task 3: Ajouter une sélection stricte minimale par code

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfExceptions.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/Internal/RtfStrictModeTests.cs`

**Interfaces:**
- Produces:
  - `internal sealed class RtfStrictModeException : RtfParseException`
  - `RtfParser.Parse(RtfSource source, IReadOnlySet<RtfDiagnosticCode> strictCodes)`.
- Strict sélectionné : aucune conversion partielle retournée.
- Strict non sélectionné : diagnostic best-effort.

- [ ] **Step 1: Ajouter les tests stricts**

Ajouter `RtfStrictModeTests.cs` dans `Coldwire.Rtf2Html.Internal`.

```csharp
[Fact]
public void RtfParser_StrictTextDegradationThrows()
{
    var strictCodes = new HashSet<RtfDiagnosticCode>
    {
        RtfDiagnosticCode.TextDegradation,
    };

    Assert.Throws<RtfStrictModeException>(
        () => RtfParser.Parse(
            new RtfSource(@"{\rtf1\ansi\uc1\u55296?}"),
            strictCodes));
}

[Fact]
public void RtfParser_NonSelectedStrictCodeKeepsRecovery()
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
```

- [ ] **Step 2: Exécuter les tests ciblés et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfStrictModeTests"`

Attendu : l'overload et l'exception stricte n'existent pas.

- [ ] **Step 3: Implémenter l'exception stricte**

Ajouter `RtfStrictModeException : RtfParseException` sans exposer de `RtfDocument`.

Le constructeur peut porter le code strict et son diagnostic.

- [ ] **Step 4: Ajouter l'overload du parser**

Ajouter `RtfParser.Parse(RtfSource source, IReadOnlySet<RtfDiagnosticCode> strictCodes)`.

Conserver `Parse(RtfSource source)` comme appel avec un ensemble strict vide.

Lorsqu'un diagnostic est créé, si son code appartient à `strictCodes`, lancer `RtfStrictModeException` au lieu de continuer.

- [ ] **Step 5: Exécuter les tests stricts**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfStrictModeTests"`

Attendu : code sélectionné = exception ; code non sélectionné = document récupérable.

- [ ] **Step 6: Commit**

```bash
git add src/Coldwire.Rtf2Html/Internal/RtfExceptions.cs src/Coldwire.Rtf2Html/Internal/RtfParser.cs tests/Coldwire.Rtf2Html.Tests/Internal/RtfStrictModeTests.cs
git commit -m "feat: add strict RTF diagnostics selection"
```

### Task 4: Vérifier la migration et toute la suite

**Files:**
- Modify: tests internes existants
- Verify: `src/Coldwire.Rtf2Html/Internal`

- [ ] **Step 1: Rechercher les anciens codes**

Rechercher dans `src/Coldwire.Rtf2Html` et `tests/Coldwire.Rtf2Html.Tests` :

- `UNKNOWN-CONTROL`
- `BINARY-IGNORED`
- `INVALID-HEX-ESCAPE`
- `INVALID-UNICODE-VALUE`
- `INVALID-SURROGATE`
- `INVALID-UTF8-SEQUENCE`
- `UNBALANCED-GROUP`

Attendu : aucune valeur en tant que code public interne. `UNBALANCED-GROUP` peut apparaître seulement dans les tests comme nom constant de l'enum si l'enum utilise une forme plus .NET.

- [ ] **Step 2: Mettre à jour les tests existants**

Remplacer les assertions sur anciennes chaînes par les quatre valeurs enum.

Conserver les vérifications du texte visible.

- [ ] **Step 3: Restaurer et compiler**

Run: `dotnet restore`

Attendu : aucune dépendance ajoutée.

Run: `dotnet build --configuration Release --no-restore`

Attendu : `net8.0` et `net472` compilent sans avertissement.

- [ ] **Step 4: Exécuter toute la suite**

Run: `dotnet test --configuration Release --no-build`

Attendu : tous les tests passent.

- [ ] **Step 5: Vérifier les API publiques et dépendances**

Rechercher les classes `public`.

Attendu : aucune nouvelle API publique.

Rechercher les dépendances HTML/PDF/rendu.

Attendu : aucune nouvelle dépendance.

- [ ] **Step 6: Commit**

```bash
git add src tests
git commit -m "test: complete lightweight RTF diagnostics migration"
```
