# Inventaire des modifications locales RTF

**Date :** 2026-12-06

## Historique vérifié

Le dépôt `tbolon/QuestPDFExtensions` contient l'internalisation RtfPipe dans le commit `0f4a32d` avec 87 fichiers ajoutés sous `src/QuestPDFExtensions.Rtf/RtfParsing`.

Le sous-module RtfPipe pointait vers `ab760a31af9b735caf5502597f6b6aca61384d25` au commit d'internalisation `0f4a32d6d87f86e7cd24b113729c66c767f81b36`.
Référence immuable de l'internalisation : `https://github.com/tbolon/QuestPDFExtensions/tree/0f4a32d6d87f86e7cd24b113729c66c767f81b36`.
Référence immuable du sous-module RtfPipe : `https://github.com/tbolon/RtfPipe/tree/ab760a31af9b735caf5502597f6b6aca61384d25`.

Le pointeur a ensuite évolué vers `11afc0b84e0d2b0b356744868e4d88b2b4645880`, qui est un enfant direct de `ab760a31...`, avant les commits ultérieurs de refactor et de correction.

Les modifications ultérieures vérifiées incluent notamment :

- `403e797`, `844a1b4`, `4f65522`, `268b03b` : refactors et correction de namespace ;
- `7601987` : documentation ;
- `7393805` : correction ;
- `0a45ddc` : spécification RTF ;
- `374529f`, `b853e7a`, `5d63cf9`, `ddd8f25`, `2ca0187` : avertissements, packaging, nettoyage et tests ;
- `4085718`, `db1324e`, `f0ab9a6`, `bb35b54` : unités, styles de titre, build et API publique ;
- `823f1e9` : correction du comportement de listes.

Ces commits sont une preuve d'adaptation locale, pas une preuve que chaque ligne de code a été modifiée.

## Extensions locales actuelles

Les composants locaux dans `QuestPDFExtensions.Rtf` incluent au moins :

- adaptateurs QuestPDF tels que `IContainerRtfExtensions.cs` ;
- paramètres PDF tels que `RtfPdfSettings.cs` ;
- intégration HTML/QuestPDF dans les projets et namespaces internes ;
- sorties HTML historiques ;
- snapshots et tests dépendants du rendu QuestPDF.

Tous ces composants sont exclus du cœur RTF.

## Modifications du POC actuel

Le POC actuellement présent dans `Coldwire.Rtf2Html` est une réécriture minimale, sans correspondance fichier par fichier vérifiée avec `QuestPDFExtensions.Rtf`.

Sa classification est donc :

- `RtfSource.cs` : adaptation nouvelle ;
- `RtfStreamReader.cs` : adaptation nouvelle ;
- `RtfLexer.cs` : adaptation nouvelle ;
- `RtfTokens.cs` : adaptation nouvelle ;
- `RtfParser.cs` : adaptation nouvelle ;
- `RtfDocument.cs` : adaptation nouvelle ;
- `RtfDiagnostics.cs` : adaptation nouvelle ;
- `RtfExceptions.cs` : adaptation nouvelle.

Les modifications locales non documentées présentes dans `QuestPDFExtensions.Rtf` doivent être ignorées jusqu'à comparaison ligne à ligne ou réécriture indépendante.
