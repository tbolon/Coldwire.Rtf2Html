# Provenance et extraction autorisée — Plan d'implémentation

> **Pour les agents :** SOUS-COMPÉTENCE REQUISE : use `superpowers:subagent-driven-development` ou `superpowers:executing-plans` pour exécuter ce plan tâche par tâche. Les étapes utilisent la syntaxe `- [ ]`.

**Goal:** Vérifier la provenance RtfPipe, inventorier les composants réutilisés, régulariser les attributions et produire une base extraite sans dépendance graphique ou PDF.

**Architecture:** Commencer par un audit uniquement documentaire et une matrice fichier/source. Ensuite, classifier puis adapter les composants internes existants, en conservant les cinq fixtures POC comme baseline. Toute pièce dont la provenance reste incertaine est exclue ou réécrite.

**Tech Stack:** C# 12, .NET `net8.0`/`net472`, xUnit v3, Microsoft.Testing.Platform, GitHub/Git pour la traçabilité, Markdown pour l'inventaire.

**Spec:** `docs/superpowers/specs/2026-12-06-provenance-et-extraction-design.md`

## Contraintes globales

- C# 12 sur `net8.0` et `net472`.
- Aucun port réel avant vérification de la provenance.
- Aucune API publique ne doit exposer les types RTF internes.
- Aucun ajout de dépendance runtime vers QuestPDF, HTML-to-PDF, WinForms, WPF ou `System.Drawing`.
- Aucun HTML brut dans le cœur.
- Aucun package de publication ou automatisation de release.
- Aucun fichier binaire, dossier `bin`, dossier `obj`, résultat de test ou artefact local suivi.
- Une provenance connue autorise l'extraction si les licences et notices peuvent être régularisées avant publication.
- Une provenance non vérifiable entraîne l'exclusion ou la réécriture, jamais une hypothèse.
- Les flux fournis restent ouverts.
- `TextReader` représente du texte déjà décodé.
- Les offsets restent temporaires.

## Review Focus

- Révision amont revendiquée : confirmer `tbolon/RtfPipe`/`ab760a31af9b735caf5502597f6b6aca61384d25` ou exclure les composants dépendants de cette revendication. Test : chaque entrée de la matrice de provenance pointe vers une source vérifiable.
- Modifications locales historiques : distinguer le code amont du code présent dans `QuestPDFExtensions.Rtf` avant comparaison. Test : aucune entrée « provenance confirmée » ne contient une modification locale non documentée.
- Licence incompatible ou inconnue : aucune copie ne passe tant que sa licence n'est pas vérifiée. Test : chaque fichier conservé dispose d'une licence/notice associée.
- Baseline POC : les cinq fixtures doivent rester exactes après extraction. Test : ajouter ou maintenir un test par fixture dans `RtfParserTests.cs`.
- Dépendances externes : aucune classe RTF interne ne doit référencer QuestPDF, HTML-to-PDF, WinForms, WPF ou `System.Drawing`. Test : scan source automatisé dans la validation finale.

---

### Task 1: Vérifier la provenance amont

**Files:**
- Create: `docs/provenance/rtfpipe-inventory.md`
- Create: `docs/provenance/third-party-notices.md`
- Read: `docs/architecture.md`
- Read: `docs/introduction.md`

**Interfaces:**
- Produces:
  - une révision amont vérifiée ou explicitement rejetée ;
  - la licence effective à cette révision ;
  - une liste de fichiers amont candidats ;
  - un statut `confirmed`, `unknown` ou `excluded` pour chaque source.

- [ ] **Étape 1 : Résoudre la révision amont**

Consulter le dépôt amont indiqué dans `docs/architecture.md`, puis vérifier si `ab760a31af9b735caf5502597f6b6aca61384d25` existe exactement dans `tbolon/RtfPipe` ou dans son historique.

Attendu : consigner l'identifiant exact, l'URL, les tags ou branches connus et la date/déclaration disponible. Si la révision n'est pas vérifiable, consigner `unknown` et ne pas extraire de code sur cette seule base.

- [ ] **Étape 2 : Vérifier la licence à la révision**

Lire la licence du dépôt à la révision vérifiée et vérifier les licences éventuelles spécifiques à des fichiers ou répertoires.

Attendu : relever le texte exact de licence, le copyright éventuel, l'URL source et toute notice requise dans `third-party-notices.md`.

- [ ] **Étape 3 : Créer l'inventaire initial**

Créer `docs/provenance/rtfpipe-inventory.md` avec au minimum :

- chemin ou répertoire source ;
- révision ;
- dépôt ;
- licence ;
- auteur/titulaire identifié ;
- type : copie, modification locale, adaptation nouvelle ou provenance incertaine ;
- décision : conserver, adapter, remplacer ou exclure ;
- empreinte ou identifiant vérifiable.

Attendu : les huit composants POC actuels sont indexés, même si certains restent `unknown`.

- [ ] **Étape 4 : Vérifier l’absence de contradiction**

Comparer les affirmations du document avec `docs/introduction.md` et `docs/architecture.md`.

Attendu : tout écart est corrigé dans les documents concernés ou enregistré comme incertitude bloquante.

### Task 2: Inventorier les modifications locales historiques

**Files:**
- Create: `docs/provenance/local-modifications.md`
- Read: `src/Coldwire.Rtf2Html/Internal/*.cs`
- Read: `tests/Coldwire.Rtf2Html.Tests/*.cs`

**Interfaces:**
- Consumes: la révision amont vérifiée de la Tâche 1.
- Produces:
  - une liste des écarts entre RtfPipe historique et POC ;
  - une classification pour chaque fichier ;
  - une liste des adaptations nouvelles à attribuer au dépôt actuel.

- [ ] **Étape 1 : Identifier le code historique**

Si `QuestPDFExtensions.Rtf` ou une copie locale est disponible, déterminer son commit ou sous-module exact. Sinon, consigner l’absence de source dans `local-modifications.md` et bloquer toute affirmation de copie locale.

Attendu : les versions comparables sont nommées ou l'incertitude est explicite.

- [ ] **Étape 2 : Comparer les composants POC**

Pour chaque fichier sous `src/Coldwire.Rtf2Html/Internal`, relever :

- bloc ou routine analogue dans RtfPipe ;
- modifications locales connues ;
- réécriture nouvelle ;
- dépendance externe présente ;
- décision finale.

Attendu : aucun composant n’est laissé sans classification.

- [ ] **Étape 3 : Séparer les dépendances historiques**

Identifier les références vers QuestPDF, HTML-to-PDF, WinForms, WPF, `System.Drawing` ou d'autres bibliothèques historiques dans chaque composant candidat.

Attendu : chaque dépendance est marquée `excluded` ou remplacée par une conception interne.

- [ ] **Étape 4 : Faire passer l'inventaire en revue**

Vérifier que tout fichier classé `confirmed` possède une source, une licence et une empreinte. Tout fichier `unknown` est retiré du périmètre jusqu'à résolution.

Attendu : aucune entrée `confirmed` ne repose sur une hypothèse.

### Task 3: Classifier les composants POC actuels

**Files:**
- Modify: `docs/provenance/rtfpipe-inventory.md`
- Modify: `docs/provenance/local-modifications.md`
- Read: `src/Coldwire.Rtf2Html/Internal/RtfSource.cs`
- Read: `src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs`
- Read: `src/Coldwire.Rtf2Html/Internal/RtfLexer.cs`
- Read: `src/Coldwire.Rtf2Html/Internal/RtfTokens.cs`
- Read: `src/Coldwire.Rtf2Html/Internal/RtfParser.cs`
- Read: `src/Coldwire.Rtf2Html/Internal/RtfDocument.cs`
- Read: `src/Coldwire.Rtf2Html/Internal/RtfDiagnostics.cs`
- Read: `src/Coldwire.Rtf2Html/Internal/RtfExceptions.cs`

**Interfaces:**
- Consumes: l'inventaire amont et local.
- Produces:
  - une matrice composant/fichiers ;
  - une décision conserver/adapter/réécrire/exclure ;
  - une liste des adaptations à soumettre aux tests.

- [ ] **Étape 1 : Classifier chaque fichier POC**

Associer chaque fichier interne à un statut `confirmed`, `unknown`, `new` ou `excluded`.

Attendu : les huit fichiers internes possèdent exactement un statut et une justification.

- [ ] **Étape 2 : Définir les adaptations autorisées**

Pour chaque fichier `confirmed`, documenter uniquement les adaptations nécessaires à l'extraction : suppression des dépendances, encadrement, diagnostics ou séparation des types.

Attendu : aucune réécriture complète non nécessaire n’est cachée sous un statut `confirmed`.

- [ ] **Étape 3 : Marquer les exclusions**

Toute partie liée à une source inconnue ou à un renderer externe est marquée `excluded` puis réécrite séparément si elle reste nécessaire.

Attendu : aucune référence externe ou HTML brut ne subsiste dans le cœur.

### Task 4: Régulariser les attributions

**Files:**
- Modify: `docs/provenance/third-party-notices.md`
- Create: `NOTICE` si nécessaire
- Create: `LICENSE-RtfPipe.txt` si nécessaire
- Modify: `README.md`

**Interfaces:**
- Consumes: les licences vérifiées de la Tâche 1.
- Produces:
  - les notices finales ;
  - les fichiers de licence nécessaires ;
  - une attribution visible dans la documentation.

- [ ] **Étape 1 : Régulariser les fichiers copiés**

Conserver la licence complète et les mentions de copyright nécessaires pour chaque source confirmée.

Attendu : chaque fichier licensié possède une attribution vérifiable avant publication.

- [ ] **Étape 2 : Documenter les réécritures**

Pour chaque code réécrit, vérifier qu'il ne copie pas textuellement une implémentation dont la licence reste applicable.

Attendu : une attribution est ajoutée uniquement lorsqu'elle est nécessaire ; aucune notice injustifiée n'est inventée.

- [ ] **Étape 3 : Mettre à jour la documentation**

Ajouter les attributions nécessaires à `README.md` et replacer les TODO de provenance par un lien vers l'inventaire vérifié.

Attendu : aucune affirmation de licence non vérifiée ne reste dans la documentation publique.

### Task 5: Protéger la baseline d'extraction

**Files:**
- Modify: `tests/Coldwire.Rtf2Html.Tests/RtfParserTests.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/RtfLexerTests.cs`
- Modify: `tests/Coldwire.Rtf2Html.Tests/RtfLimitsTests.cs`

**Interfaces:**
- Consumes: les fixtures approuvées et les composants classifiés.
- Produces:
  - cinq fixtures de baseline exactes ;
  - des assertions sur encodage, payload, récupération et diagnostics ;
  - une preuve que l’extraction ne modifie pas silencieusement le POC.

- [ ] **Étape 1 : Vérifier les cinq fixtures POC**

Ajouter ou maintenir des tests vérifiant exactement :

1. `{\rtf1\ansi Bonjour}` produit `Bonjour` ;
2. `{\rtf1\ansi\ansicpg1252 caf\'e9}` produit `café` ;
3. `{\rtf1\ansi\uc1\u945?}` produit le caractère Unicode correspondant à `945` ;
4. `{\rtf1\ansi{\fonttbl{\f0 Arial;}}Texte}` produit `Texte` ;
5. `{\rtf1\ansi{\*\unknown\bin8 ABCDEFGH}Fin}` produit `Fin`.

Attendu : les cinq assertions passent sans avertissement nouveau.

- [ ] **Étape 2 : Protéger les diagnostics**

Pour chaque fixture, vérifier les diagnostics attendus : page de code, payload binaire, control word inconnu ou groupe non fermé selon le cas.

Attendu : aucune perte locale mesurable n'est silencieuse.

- [ ] **Étape 3 : Protéger les limites et sources**

Maintenir les tests de taille 16 Mo, profondeur 256, tokens 500 000, frontière de lecture, payload `\binN` et propriété des flux.

Attendu : les comportements globaux restent typés et les sources restent ouvertes.

### Task 6: Vérification finale multi-cibles

**Files:**
- Modify: aucune modification de code attendue hors adaptations validées
- Test: suite complète `tests/Coldwire.Rtf2Html.Tests`

**Interfaces:**
- Consumes: toutes les tâches précédentes.
- Produces:
  - un état Git vérifiable ;
  - un inventaire complet ;
  - un build Release propre ;
  - une suite de tests réussie.

- [ ] **Étape 1 : Restorer les dépendances**

Run: `dotnet restore`

Attendu : restore réussi sans nouvelle dépendance de production.

- [ ] **Étape 2 : Compiler les deux cibles**

Run: `dotnet build --configuration Release --no-restore`

Attendu : `net8.0` et `net472` compilent sans avertissement nouveau par rapport à la baseline actuelle.

- [ ] **Étape 3 : Exécuter les tests**

Run: `dotnet test --configuration Release --no-build`

Attendu : tous les tests passent sous Microsoft.Testing.Platform.

- [ ] **Étape 4 : Effectuer les scans de dépendances**

Rechercher dans `src/Coldwire.Rtf2Html` les références à QuestPDF, HTML-to-PDF, WinForms, WPF, `System.Drawing` et à tout HTML brut historique.

Attendu : aucune dépendance ou écriture brute n'est trouvée dans le cœur.

- [ ] **Étape 5 : Vérifier l'inventaire légal**

Contrôler que chaque fichier extrait possède une entrée de provenance vérifiée et que les fichiers `unknown` sont absents du périmètre.

Attendu : aucune pièce dont la licence ou l'origine reste inconnue n'est conservée.

- [ ] **Étape 6 : Vérifier l'état Git**

Run: `git --no-pager status --short --branch`

Attendu : uniquement les fichiers source, tests et documents légitimes sont présents ; aucun dossier `bin`, `obj`, `TestResults`, package ou fichier local n'est suivi.
