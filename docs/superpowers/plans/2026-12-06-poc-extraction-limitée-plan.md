# POC d'extraction limitée du moteur RTF — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Valider avec un POC interne minimal la lecture RTF, les encodages, les tokens, les groupes, le texte visible et les anomalies avant toute API publique ou génération HTML.

**Architecture:** Ajouter des composants internes `RtfSource`, `RtfStreamReader`, lexer, parser, AST minimal et diagnostics. Aucun type implémenté par ces tâches ne sera public. Les fixtures pilotent d'abord les tests unitaires, puis l'implémentation minimale les fait passer.

**Tech Stack:** C# 12, .NET `net8.0` et `net472`, xUnit v3, Microsoft.Testing.Platform, aucun package de production supplémentaire.

**Spec:** `docs/superpowers/specs/2026-12-06-poc-extraction-limitée-design.md`

## Global Constraints

- C# 12 sur `net8.0` et `net472`.
- Aucun ajout de dépendance runtime vers QuestPDF, HTML-to-PDF, WinForms, WPF ou `System.Drawing`.
- Aucun port réel tant que la provenance, les notices de licence et les modifications locales du moteur de référence ne sont pas vérifiées.
- Aucun type POC public ; les tests accèdent aux composants internes via `InternalsVisibleTo`.
- Aucun HTML produit par le POC.
- Flux et lecteurs fournis par l'appelant restent ouverts.
- Limites temporaires : 16 Mo, 256 niveaux de groupes, 500 000 tokens.
- `TextReader` représente du texte déjà décodé ; les pages de code absentes ne sont pas reconstruites.
- Une anomalie locale reste observable ; une entrée invalide ou une limite dépassée utilise une exception typée.

## Review Focus

- Lecture à frontières artificielles : `RtfStreamReader` doit produire les mêmes caractères avec un buffer de petite taille et couvrir une séquence UTF-8 ou de page de code coupée. Test dans **Tâche 1**.
- Payload `\binN` : exactement `N` octets doivent être consommés comme payload, pas comme texte ou comme syntaxe RTF. Test dans **Tâche 2**.
- Groupe mal fermé : le parser doit produire un document récupérable avec un diagnostic stable au lieu de lancer une exception locale. Test dans **Tâche 3**.
- Groupe inconnu avec texte suivant : `Fin` doit rester visible après l'ignorance du groupe. Test dans **Tâche 3**.
- Dépassement des limites : une source de plus de 16 Mo, une profondeur supérieure à 256 ou plus de 500 000 tokens doit produire une exception de limite. Test dans **Tâche 4**.

---

### Task 1: Créer la source RTF et le lecteur de flux

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/RtfSource.cs`
- Create: `src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs`
- Modify: `src/Coldwire.Rtf2Html/Coldwire.Rtf2Html.csproj`
- Modify: `tests/Coldwire.Rtf2Html.Tests/AssemblyTests.cs`

**Interfaces:**
- Consumes: `Stream`, `TextReader`, `string` et `Encoding`.
- Produces:
  - `internal sealed class RtfSource`
  - `RtfSource(string rtf)`
  - `RtfSource(TextReader reader)`
  - `RtfSource(Stream stream)`
  - `internal TextReader Reader { get; }`
  - `internal sealed class RtfStreamReader : TextReader`
  - `RtfStreamReader(Stream stream, int bufferSize = 4096)`
  - `Encoding Encoding { get; set; }`

- [ ] **Step 1: Ajouter les tests de construction de source**

Dans `tests/Coldwire.Rtf2Html.Tests/AssemblyTests.cs`, ajouter des tests qui lisent intégralement `RtfSource.Reader` pour :

1. une chaîne commençant par `{\rtf1\ansi Bonjour}` ;
2. un `StringReader` contenant la même chaîne ;
3. un `MemoryStream` contenant les octets ASCII de la même chaîne.

Ajouter un test vérifiant qu'après construction et lecture, le `MemoryStream` reste ouvert. Ajouter un test avec des octets précédant le premier `{` et vérifier que le lecteur expose seulement `{\rtf1\ansi Bonjour}`.

- [ ] **Step 2: Ajouter un test de frontière de lecture**

Ajouter un test créant un `RtfStreamReader` avec `bufferSize: 2`, alimentant un flux `MemoryStream` contenant `{\rtf1\ansi café}` encodé en UTF-8, puis lisant caractère par caractère.

Attendre exactement `{\rtf1\ansi café}` dans cette fixture UTF-8. Le test couvre les lectures dont les octets peuvent être coupés.

- [ ] **Step 3: Exécuter les tests ciblés et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj`

Attendu : échec de compilation ou absence de `RtfSource`, `RtfStreamReader`, preuve que les types n'existent pas encore.

- [ ] **Step 4: Exposer les composants internes aux tests**

Ajouter `InternalsVisibleTo("Coldwire.Rtf2Html.Tests")` dans `AssemblyInfo.cs` si nécessaire, ou via une propriété MSBuild conforme aux conventions du projet.

- [ ] **Step 5: Implémenter `RtfSource`**

Créer `RtfSource.cs` avec les trois constructeurs. Ne pas disposer `Stream` ou `TextReader`. Pour `Stream`, créer `RtfStreamReader` au lieu de lire directement tout le contenu.

- [ ] **Step 6: Implémenter `RtfStreamReader`**

Créer `RtfStreamReader.cs`. Maintenir un buffer d'octets et un buffer de caractères. Ignorer les octets jusqu'au premier `{` au démarrage. Gérer `Encoding` sans perdre les caractères déjà lus. Sur un changement d'encodage, convertir uniquement les octets encore disponibles. Ne pas supposer qu'un appel `Stream.Read` remplit le buffer entier.

- [ ] **Step 7: Exécuter les tests et vérifier**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj`

Attendu : tous les tests de la tâche passent.

### Task 2: Ajouter le lexer RTF minimal

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/RtfLexer.cs`
- Create: `src/Coldwire.Rtf2Html/Internal/RtfTokens.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/RtfLexerTests.cs`

**Interfaces:**
- Consumes: `RtfSource.Reader`.
- Produces:
  - `internal enum RtfTokenKind { GroupStart, GroupEnd, ControlWord, ControlSymbol, Text, Binary }`
  - `internal abstract record RtfToken(RtfTokenKind Kind, int SourceOffset)`
  - `internal sealed record RtfControlWordToken(string Name, int? Value, int SourceOffset) : RtfToken(...)`
  - `internal sealed record RtfTextToken(string Text, int SourceOffset) : RtfToken(...)`
  - `internal sealed record RtfBinaryToken(byte[] Data, int SourceOffset) : RtfToken(...)`
  - `internal sealed class RtfLexer`
  - `RtfLexer(TextReader reader)`
  - `IEnumerable<RtfToken> ReadAll()`

- [ ] **Step 1: Écrire les tests du lexer**

Créer `RtfLexerTests.cs` avec des tests pour :

1. groupe de début et fin ;
2. control word sans valeur ;
3. control word numérique ;
4. control symbol `\'e9` ;
5. texte ordinaire ;
6. `\bin8 ABCDEFGH` consommant exactement huit octets après le caractère de délimitation ;
7. frontière de lecture artificielle ;
8. text reader laissé ouvert.

- [ ] **Step 2: Exécuter les tests et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj`

Attendu : échec de compilation sur `RtfLexer` ou types associés.

- [ ] **Step 3: Implémenter les types de token**

Créer `RtfTokens.cs`. Les offsets sont temporaires en caractères du `TextReader`; les offsets binaires ne sont pas publiés.

- [ ] **Step 4: Implémenter `RtfLexer`**

Créer `RtfLexer.cs`. Reconnaître `{`, `}`, `\*`, control words, control symbols, texte, `\'hh` et `\binN`. Pour `\binN`, lire exactement `N` octets depuis l'entrée source issue d'un `Stream`; depuis un `TextReader`, produire un diagnostic local et ne reconstruire aucun payload.

- [ ] **Step 5: Exécuter les tests et vérifier**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj`

Attendu : tous les tests lexer passent.

### Task 3: Construire l'arborescence minimale et extraire le texte

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/RtfDocument.cs`
- Create: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Create: `src/Coldwire.Rtf2Html/Internal/RtfDiagnostics.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/RtfParserTests.cs`

**Interfaces:**
- Consumes: `IEnumerable<RtfToken>` depuis `RtfLexer`.
- Produces:
  - `internal sealed record RtfDiagnostic(string Code, string Message, string Action, int? SourceOffset)`
  - `internal sealed class RtfGroup`
  - `RtfGroup Parent`, `IReadOnlyList<RtfGroup> Groups`, `IReadOnlyList<RtfToken> Tokens`
  - `internal sealed class RtfDocument`
  - `IReadOnlyList<RtfGroup> RootGroups`, `IReadOnlyList<RtfDiagnostic> Diagnostics`, `string VisibleText`
  - `internal static class RtfParser`
  - `RtfDocument Parse(RtfSource source)`

- [ ] **Step 1: Écrire les fixtures prioritaires**

Créer `RtfParserTests.cs` avec les cinq fixtures approuvées. Chaque test vérifie le texte visible exact :

1. `Bonjour` ;
2. `café` ;
3. le caractère Unicode produit par `\u945` ;
4. `Texte` ;
5. `Fin`.

Pour les fixtures code page, utiliser `RtfSource(Stream)` afin de couvrir les octets binaires.

- [ ] **Step 2: Ajouter les tests de récupération**

Ajouter un test pour un groupe inconnu contenant `\bin8` suivi de huit octets puis `}Fin`. Attendre `Fin` et un diagnostic observable.

Ajouter un test pour `{` sans `}`. Attendre `RtfDocument` avec le texte identifiable déjà récupéré et un diagnostic `UNBALANCED-GROUP`.

- [ ] **Step 3: Exécuter les tests et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj`

Attendu : échec de compilation sur `RtfParser`, `RtfDocument` ou diagnostics.

- [ ] **Step 4: Implémenter les diagnostics**

Créer `RtfDiagnostics.cs` avec `RtfDiagnostic` et les constantes internes nécessaires aux codes `UNKNOWN-CONTROL`, `UNBALANCED-GROUP` et `BINARY-IGNORED`.

- [ ] **Step 5: Implémenter `RtfGroup` et `RtfDocument`**

Créer `RtfDocument.cs`. Le document expose les groupes racine, les diagnostics et `VisibleText`. Ne pas exposer la structure en tant que type public.

- [ ] **Step 6: Implémenter `RtfParser.Parse`**

Créer `RtfParser.cs`. Construire une pile de groupes, traiter les control words de texte/Unicode, ignorer les payloads binaires selon `\binN`, récupérer un groupe non fermé, et conserver le texte hors des destinations ignorées.

Pour les payloads inconnus, ajouter un diagnostic et ne pas injecter les octets binaires dans `VisibleText`.

- [ ] **Step 7: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj`

Attendu : fixtures prioritaires, récupération de groupe et groupe inconnu passent.

### Task 4: Ajouter les exceptions globales et les limites temporaires

**Files:**
- Create: `src/Coldwire.Rtf2Html/Internal/RtfExceptions.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/RtfLimitsTests.cs`

**Interfaces:**
- Consumes: taille du flux, profondeur de groupe, nombre de tokens.
- Produces:
  - `internal sealed class RtfParseException : Exception`
  - `internal sealed class RtfLimitException : RtfParseException`

- [ ] **Step 1: Écrire les tests de limites**

Créer `RtfLimitsTests.cs` avec trois tests séparés :

1. un `MemoryStream` dont la longueur dépasse 16 Mo produit `RtfLimitException` ;
2. une chaîne imbriquée à plus de 256 groupes produit `RtfLimitException` ;
3. une entrée produisant plus de 500 000 tokens produit `RtfLimitException`.

Les tests vérifient aussi que `RtfParseException` reste la base commune.

- [ ] **Step 2: Exécuter les tests et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj`

Attendu : échec de compilation sur `RtfParseException` ou `RtfLimitException`.

- [ ] **Step 3: Implémenter les exceptions**

Créer `RtfExceptions.cs` avec les deux classes internes. Le message doit indiquer la limite dépassée sans exposer le contenu RTF.

- [ ] **Step 4: Appliquer la limite de taille**

Avant lecture complète, dans `RtfStreamReader`, utiliser `Stream.Length` lorsqu'elle est disponible. Si la longueur dépasse 16 Mo, lancer `RtfLimitException`.

Pour un flux sans `Length`, compter les octets lus et lancer la même exception dès le seuil dépassé.

- [ ] **Step 5: Appliquer les limites de profondeur et de tokens**

Dans `RtfParser`, lancer `RtfLimitException` avant d'ouvrir le 257e groupe. Dans `RtfLexer`, compter les tokens lus et lancer la même exception avant le 500 001e token.

- [ ] **Step 6: Exécuter les tests**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj`

Attendu : les trois limites et l'héritage d'exception passent.

### Task 5: Vérification multi-cibles et revue finale

**Files:**
- Modify: aucune modification de code attendue
- Test: suite complète `tests/Coldwire.Rtf2Html.Tests`

- [ ] **Step 1: Restaurer**

Run: `dotnet restore`

Attendu : restore réussi sans ajouter de package runtime.

- [ ] **Step 2: Compiler les deux cibles**

Run: `dotnet build --configuration Release --no-restore`

Attendu : `net8.0` et `net472` compilent avec 0 avertissement.

- [ ] **Step 3: Exécuter toute la suite**

Run: `dotnet test --configuration Release --no-build`

Attendu : tous les tests réussissent sur Microsoft.Testing.Platform.

- [ ] **Step 4: Vérifier les sorties sans HTML**

Inspecter les fichiers créés sous `src/Coldwire.Rtf2Html/`. Vérifier qu'aucun type public n'a été ajouté, qu'aucune dépendance de rendu n'est présente et qu'aucun HTML brut n'est écrit.

- [ ] **Step 5: Vérifier l'état Git**

Run: `git --no-pager status --short`

Attendu : uniquement les fichiers source, tests et spécifications prévus sont présents. Aucun dossier `bin`, `obj`, `TestResults`, package ou fichier local n'est suivi.
