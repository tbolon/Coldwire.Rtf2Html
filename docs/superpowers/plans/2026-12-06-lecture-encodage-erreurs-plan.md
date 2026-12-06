# Lecture, encodage et erreurs globales — Plan d'implémentation

> **Pour les agents :** SOUS-COMPÉTENCE REQUISE : use `superpowers:subagent-driven-development` ou `superpowers:executing-plans` pour exécuter ce plan tâche par tâche. Les étapes utilisent la syntaxe `- [ ]`.

**Goal:** Renforcer le lecteur RTF interne pour gérer les lectures `Stream` morcelées, les pages de code minimales, les octets binaires, Unicode et les erreurs globales avec des tests fiables.

**Architecture:** Durcir `RtfStreamReader` autour d'un buffer d'octets et d'un `Decoder`, appliquer les changements d'encodage depuis `RtfParser`, puis conserver les diagnostics locaux dans `RtfDocument`. Les exceptions globales restent internes à ce stade.

**Tech Stack:** C# 12, `net8.0`, `net472`, xUnit v3, Microsoft.Testing.Platform, aucune nouvelle dépendance de production.

**Spec:** `docs/superpowers/specs/2026-12-06-lecture-encodage-erreurs-design.md`

## Contraintes globales

- C# 12 sur `net8.0` et `net472`.
- Windows-1252 est l'encodage RTF par défaut.
- UTF-8 est reconnu pour `\ansicpg65001` et `\cpg65001`.
- Toute autre page de code reste locale avec `UNKNOWN-CODEPAGE`.
- Les octets binaires sont consommés hors décodage texte.
- `Stream`, `TextReader` et `string` ne sont jamais disposés.
- Les limites temporaires restent 16 Mo, 256 groupes et 500 000 tokens.
- `\binN` est limité à 16 Mo.
- Le `Stream` avance jusqu'à la fin du document RTF exploité.
- Les octets UTF-8 incomplets en EOF deviennent `U+FFFD` avec diagnostic local.
- Une troncature de `\binN` produit `RtfParseException` sans résultat partiel.
- Une source sans premier `{` exploitable produit `RtfParseException`.
- Aucun type public ni package runtime nouveau n'est ajouté.

## Review Focus

- Lecture octet par octet : aucun caractère multioctet ne doit être perdu ou remplacé entre deux appels `Stream.Read`. Test dans la Tâche 1.
- EOF UTF-8 incomplet : produire `U+FFFD` plus `INVALID-UTF8-SEQUENCE`, sans exception globale. Test dans la Tâche 1.
- Changement 1252/65001 : appliquer le nouvel encodage uniquement aux octets futurs. Test dans la Tâche 2.
- `\binN` à frontière de bloc : consommer exactement `N` octets et laisser le suffixe lisible. Test dans la Tâche 3.
- Troncature binaire : lancer `RtfParseException` sans construire de `RtfDocument`. Test dans la Tâche 3.
- Stream I/O, limites et source sans `{` : utiliser les exceptions globales appropriées sans disposer le flux. Test dans la Tâche 5.

---

### Task 1: Rendre le lecteur de flux résistant aux blocs morcelés

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfSource.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfDiagnostics.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/RtfStreamReaderTests.cs`
- Test: `tests/Coldwire.Rtf2Html.Tests/RtfStreamReaderTests.cs`

**Interfaces:**
- Consumes: `Stream`, `Encoding`, tailles de lecture.
- Produces:
  - `RtfStreamReader.Encoding` initialise à Windows-1252 ;
  - `RtfStreamReader.Diagnostics` expose `IReadOnlyList<RtfDiagnostic>` ;
  - `RtfStreamReader` conserve les octets incomplets entre les lectures ;
  - `RtfStreamReader` ajoute `INVALID-UTF8-SEQUENCE` à EOF après remplacement.

- [ ] **Step 1: Ajouter un stream factice qui retourne un nombre limité d'octets**

Créer `ChunkedStream : MemoryStream` dans `RtfStreamReaderTests.cs`, avec `MaxChunkSize`.

Dans `RtfStreamReaderTests.cs`, ajouter :

```csharp
[Fact]
public void RtfStreamReader_ReadsUtf8CharacterAcrossOneByteChunks()
{
    var bytes = Encoding.UTF8.GetBytes("{\rtf1\ansi\ansicpg65001 euro:");
    bytes = bytes.Concat(Encoding.UTF8.GetBytes("€")).Concat(Encoding.UTF8.GetBytes("}")).ToArray();
    using var stream = new ChunkedStream(bytes, maxChunkSize: 1);
    using var reader = new RtfStreamReader(stream);
    reader.Encoding = Encoding.UTF8;

    Assert.Equal("{\rtf1\ansi\ansicpg65001 euro:€}", reader.ReadToEnd());
    Assert.True(stream.CanRead);
}
```

- [ ] **Step 2: Exécuter le test ciblé et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfStreamReaderTests.RtfStreamReader_ReadsUtf8CharacterAcrossOneByteChunks"`

Attendu : FAIL si la lecture retourne `�` ou tronque la séquence.

- [ ] **Step 3: Implémenter les blocs et le `Decoder`**

Dans `RtfStreamReader`, conserver les octets disponibles dans un buffer/queue, ne convertir que les octets résolus, et conserver l'état de `Decoder` entre les lectures.

À EOF, ajouter `U+FFFD` puis `INVALID-UTF8-SEQUENCE` pour une séquence UTF-8 incomplète.

- [ ] **Step 4: Ajouter le test de fin UTF-8 incomplète**

Ajouter :

```csharp
[Fact]
public void RtfStreamReader_ReplacesIncompleteUtf8AtEnd()
{
    using var stream = new ChunkedStream(new byte[] { 0x7b, 0xe2, 0x82 }, maxChunkSize: 1);
    using var reader = new RtfStreamReader(stream);
    reader.Encoding = Encoding.UTF8;

    Assert.Equal("{�", reader.ReadToEnd());
    Assert.Contains(reader.Diagnostics,
        diagnostic => diagnostic.Code == "INVALID-UTF8-SEQUENCE");
}
```

    Ajouter aussi :

    ```csharp
    [Fact]
    public void RtfStreamReader_AdvancesAndDoesNotDisposeStream()
    {
        var bytes = Encoding.ASCII.GetBytes("{\\rtf1\\ansi Texte}");
        using var stream = new ChunkedStream(bytes, maxChunkSize: 3);
        using var reader = new RtfStreamReader(stream);

        _ = reader.ReadToEnd();

        Assert.True(stream.CanRead);
        Assert.True(stream.Position > 0);
    }
    ```

- [ ] **Step 5: Exécuter les tests lecteurs**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfStreamReaderTests"`

Attendu : les deux tests passent et le stream reste ouvert.

- [ ] **Step 6: Commit**

```bash
git add src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs src/Coldwire.Rtf2Html/Internal/RtfSource.cs src/Coldwire.Rtf2Html/Internal/RtfDiagnostics.cs tests/Coldwire.Rtf2Html.Tests/RtfStreamReaderTests.cs
git commit -m "fix: harden RTF stream decoding"
```

### Task 2: Corriger 1252, UTF-8 et les échappements hexadécimaux

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfLexer.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/RtfParserTests.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/RtfLexerTests.cs`

**Interfaces:**
- Consumes: `RtfStreamReader.Encoding`, control words `ansicpg/cpg`.
- Produces:
  - Windows-1252 par défaut ;
  - `1252` et `65001` reconnus ;
  - une autre page de code ajoute `UNKNOWN-CODEPAGE` sans changer l'encodage courant ;
  - `\'hh` invalide ajoute `INVALID-HEX-ESCAPE`.

- [ ] **Step 1: Ajouter les tests de pages de code**

Ajouter dans `RtfParserTests.cs` :

```csharp
[Fact]
public void RtfParser_StreamDecodesWindows1252CafE9()
{
    var bytes = Encoding.ASCII.GetBytes("{\\rtf1\\ansi\\ansicpg1252 caf");
    bytes = bytes.Concat(new byte[] { 0xe9 }).Concat(Encoding.ASCII.GetBytes("}")).ToArray();
    using var stream = new ChunkedStream(bytes, maxChunkSize: 1);

    var document = RtfParser.Parse(new RtfSource(stream));

    Assert.Equal("café", document.VisibleText);
    Assert.True(stream.CanRead);
}

[Fact]
public void RtfParser_StreamUnknownCodePageKeepsCurrentEncoding()
{
    var bytes = Encoding.ASCII.GetBytes("{\\rtf1\\ansi\\ansicpg1252\\ansicpg9999 caf\\'e9}");
    using var stream = new MemoryStream(bytes);

    var document = RtfParser.Parse(new RtfSource(stream));

    Assert.Equal("café", document.VisibleText);
    Assert.Contains(document.Diagnostics,
        diagnostic => diagnostic.Code == "UNKNOWN-CODEPAGE");
}
```

Ajouter dans `RtfLexerTests.cs` un test `TextReader` de séquence hexadécimale tronquée qui ajoute une erreur locale lors du parsing, pas dans le lexer.

- [ ] **Step 2: Exécuter les tests ciblés et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfParserTests.RtfParser_StreamDecodesWindows1252CafE9|FullyQualifiedName~RtfParserTests.RtfParser_StreamUnknownCodePageKeepsCurrentEncoding"`

Attendu : la fixture 1252 échoue avant correction du fallback/encodage.

- [ ] **Step 3: Corriger l'encodage par défaut**

Dans `RtfStreamReader`, initialiser `_encoding` à `Encoding.GetEncoding(1252)`.

Dans `RtfParser.TryGetEncoding`, retourner 1252 et UTF-8 uniquement. Toute autre valeur retourne `null`.

- [ ] **Step 4: Corriger les diagnostics de contrôle hexadécimal**

Quand `RtfControlSymbolToken` a le symbole `'` avec `HexValue = null`, ajouter `INVALID-HEX-ESCAPE` et ne pas ajouter de texte.

Pour `TextReader`/`string`, ne rétro-interpréter aucun octet absent.

- [ ] **Step 5: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfParserTests|FullyQualifiedName~RtfLexerTests"`

Attendu : les pages 1252, 65001, inconnues et les hexadécimaux passent.

- [ ] **Step 6: Commit**

```bash
git add src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs src/Coldwire.Rtf2Html/Internal/RtfParser.cs src/Coldwire.Rtf2Html/Internal/RtfLexer.cs tests/Coldwire.Rtf2Html.Tests/RtfParserTests.cs tests/Coldwire.Rtf2Html.Tests/RtfLexerTests.cs
git commit -m "fix: support RTF 1252 and 65001 code pages"
```

### Task 3: Sécuriser les payloads binaires et les exceptions internes

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfLexer.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfExceptions.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/RtfLexerTests.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/RtfParserTests.cs`
- Create: `tests/Coldwire.Rtf2Html.Tests/RtfExceptionsTests.cs`

**Interfaces:**
- Produces:
  - `RtfParseException` pour `\binN` tronqué ;
  - `RtfLimitException` pour `N > 16 Mo` ;
  - `INVALID-BINARY-LENGTH` pour `N < 0` ;
  - `BINARY-TEXT-INPUT` pour `TextReader/string`.

- [ ] **Step 1: Ajouter les tests binaires**

Ajouter dans `RtfLexerTests.cs` :

```csharp
[Fact]
public void RtfLexer_BinaryPayloadIsExactAcrossChunkBoundaries()
{
    var prefix = Encoding.ASCII.GetBytes("{\\rtf1\\ansi{\\*\\unknown\\bin8 ");
    var payload = new byte[] { 0xff, 0xfe, 0x00, 0x81, 0x82, 0x83, 0x84, 0x85 };
    var suffix = Encoding.ASCII.GetBytes("}Fin}");
    using var stream = new ChunkedStream(prefix.Concat(payload).Concat(suffix).ToArray(), maxChunkSize: 1);

    var tokens = new RtfLexer(new RtfSource(stream)).ReadAll().ToArray();
    var binary = Assert.Single(tokens.OfType<RtfBinaryToken>());

    Assert.Equal(payload, binary.Data);
    Assert.Contains(tokens, token => token is RtfTextToken textToken && textToken.Text == "Fin");
}

[Fact]
public void RtfLexer_TruncatedBinaryPayloadThrowsRtfParseException()
{
    var bytes = Encoding.ASCII.GetBytes("{\\rtf1\\ansi\\bin8 ABC}");
    using var stream = new MemoryStream(bytes);

    Assert.Throws<RtfParseException>(
        () => new RtfLexer(new RtfSource(stream)).ReadAll().ToArray());
}
```

Ajouter dans `RtfParserTests.cs` les tests `\bin-1` local et `TextReader` conservant `Fin`.

Ajouter dans `RtfExceptionsTests.cs` :

```csharp
[Fact]
public void RtfStreamReader_ReadFailureThrowsRtfIoException()
{
    using var stream = new ThrowingReadStream();
    using var reader = new RtfStreamReader(stream);

    Assert.Throws<RtfIoException>(() => reader.Read());
}
```

- [ ] **Step 2: Exécuter les tests ciblés et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfLexerTests.RtfLexer_BinaryPayloadIsExactAcrossChunkBoundaries|FullyQualifiedName~RtfLexerTests.RtfLexer_TruncatedBinaryPayloadThrowsRtfParseException"`

Attendu : FAIL sur la frontière ou la troncature.

- [ ] **Step 3: Appliquer les limites binaires**

Dans `RtfLexer.ReadControl`, pour `bin` :

- `N < 0` : émettre le control word puis ajouter `INVALID-BINARY-LENGTH` côté parser ;
- `N > 16 Mo` : lancer `RtfLimitException` ;
- `N` tronqué : lancer `RtfParseException`.

Dans `RtfStreamReader.ReadBinaryBytes`, consommer depuis les octets bruts avant décodage.

- [ ] **Step 4: Ajouter les exceptions I/O internes**

Créer `RtfIoException : RtfParseException`.

Dans `RtfStreamReader.ReadMoreBytes`, envelopper les exceptions d'I/O en `RtfIoException` sans disposer le flux.

- [ ] **Step 5: Exécuter les tests**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfLexerTests|FullyQualifiedName~RtfParserTests|FullyQualifiedName~RtfExceptionsTests"`

Attendu : tous les cas binaires et exceptions passent.

- [ ] **Step 6: Commit**

```bash
git add src/Coldwire.Rtf2Html/Internal/RtfLexer.cs src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs src/Coldwire.Rtf2Html/Internal/RtfParser.cs src/Coldwire.Rtf2Html/Internal/RtfExceptions.cs tests/Coldwire.Rtf2Html.Tests/RtfLexerTests.cs tests/Coldwire.Rtf2Html.Tests/RtfParserTests.cs tests/Coldwire.Rtf2Html.Tests/RtfExceptionsTests.cs
git commit -m "fix: secure RTF binary payload handling"
```

### Task 4: Finaliser Unicode, source globale et récupération locale

**Files:**
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfLexer.cs`
- Modify: `src/Coldwire.Rtf2Html/Internal/RtfSource.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/RtfParserTests.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/RtfLexerTests.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/RtfLimitsTests.cs`

**Interfaces:**
- Produces:
  - paire haute/basse UTF-16 vers caractère hors BMP ;
  - surrogate isolé remplacé/local ;
  - `uc` limité à 0..32 ;
  - source sans `{` rejetée ;
  - tailles TextReader/string comptées en caractères temporaires.

- [ ] **Step 1: Ajouter les tests Unicode**

Ajouter dans `RtfParserTests.cs` :

```csharp
[Fact]
public void RtfParser_PreservesUtf16SurrogatePair()
{
    var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\uc1\u55357\u56832?}"));

    Assert.Equal("😀", document.VisibleText);
}

[Fact]
public void RtfParser_ReplacesIsolatedSurrogate()
{
    var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\uc1\u55296?}"));

    Assert.Equal("\uFFFD", document.VisibleText);
    Assert.Contains(document.Diagnostics,
        diagnostic => diagnostic.Code == "INVALID-SURROGATE");
}
```

Ajouter `RtfParser_NoOpeningBraceThrowsRtfParseException`.

Ajouter dans `RtfLimitsTests.cs` :

```csharp
[Fact]
public void RtfParser_StringOverTemporaryCharacterLimitThrowsLimitException()
{
    var rtf = "{" + new string('a', (16 * 1024 * 1024) + 1) + "}";

    Assert.Throws<RtfLimitException>(
        () => RtfParser.Parse(new RtfSource(rtf)));
}
```

- [ ] **Step 2: Exécuter les tests ciblés et vérifier l'échec**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfParserTests.RtfParser_PreservesUtf16SurrogatePair|FullyQualifiedName~RtfParserTests.RtfParser_NoOpeningBraceThrowsRtfParseException"`

Attendu : FAIL avant l'implémentation de la paire et de la source globale.

- [ ] **Step 3: Implémenter les surrogates**

Dans `RtfParser`, conserver la prochaine valeur `\uN` si la valeur courante est une paire haute valide.

Former `char.ConvertFromUtf32(0x10000 + ...)` uniquement avec une paire basse consécutive valide.

Tout surrogé isolé ajoute `INVALID-SURROGATE` et ajoute `U+FFFD`.

Ajouter `INVALID-UNICODE-FALLBACK` lorsque `uc` est hors 0..32.

- [ ] **Step 4: Implémenter la source globale**

Après l'énumération des tokens, si aucune `RtfGroupStartToken` n'est apparue, lancer `RtfParseException("La source RTF ne contient aucun groupe exploitable.")`.

Pour `string`, lancer `RtfLimitException` avant parsing si sa longueur dépasse 16 Mo de caractères.

Pour `TextReader`, compter les caractères lus dans `RtfLexer` et lancer `RtfLimitException` après 16 Mo de caractères.

- [ ] **Step 5: Exécuter les tests ciblés**

Run: `dotnet test --configuration Release tests/Coldwire.Rtf2Html.Tests/Coldwire.Rtf2Html.Tests.csproj --filter "FullyQualifiedName~RtfParserTests|FullyQualifiedName~RtfLimitsTests"`

Attendu : surrogates, source sans `{` et limites passent.

- [ ] **Step 6: Commit**

```bash
git add src/Coldwire.Rtf2Html/Internal/RtfParser.cs src/Coldwire.Rtf2Html/Internal/RtfLexer.cs src/Coldwire.Rtf2Html/Internal/RtfSource.cs tests/Coldwire.Rtf2Html.Tests/RtfParserTests.cs tests/Coldwire.Rtf2Html.Tests/RtfLexerTests.cs tests/Coldwire.Rtf2Html.Tests/RtfLimitsTests.cs
git commit -m "fix: harden RTF Unicode and source validation"
```

### Task 5: Vérification multi-cibles et revue finale

**Files:**
- Test: `tests/Coldwire.Rtf2Html.Tests`
- Verify: `src/Coldwire.Rtf2Html/Internal`

**Interfaces:**
- Produces:
  - suite verte ;
  - build `net8.0`/`net472` ;
  - aucun type public ajouté ;
  - aucune dépendance externe ajoutée.

- [ ] **Step 1: Restaurer**

Run: `dotnet restore`

Attendu : aucune nouvelle dépendance.

- [ ] **Step 2: Compiler les deux cibles**

Run: `dotnet build --configuration Release --no-restore`

Attendu : `net8.0` et `net472` compilent avec 0 avertissement nouveau.

- [ ] **Step 3: Exécuter toute la suite**

Run: `dotnet test --configuration Release --no-build`

Attendu : tous les tests passent sous Microsoft.Testing.Platform.

- [ ] **Step 4: Scanner les dépendances**

Rechercher dans `src/Coldwire.Rtf2Html` : `QuestPDF`, `HTMLToQPDF`, `System.Drawing`, `WinForms`, `WPF`, `WriteRaw`.

Attendu : aucune occurrence.

- [ ] **Step 5: Vérifier les API publiques**

Comparer les types publics avant/après.

Attendu : aucune nouvelle API publique n'est ajoutée.

- [ ] **Step 6: Vérifier l'état Git**

Run: `git --no-pager status --short --branch`

Attendu : seuls les fichiers source, tests et plan prévus sont présents ; aucun `bin`, `obj`, `TestResults`, package ou fichier local suivi.
