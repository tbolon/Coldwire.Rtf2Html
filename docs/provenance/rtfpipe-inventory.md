# Inventaire de provenance RtfPipe

**Date :** 2026-12-06

## Sources vérifiées

### RtfPipe amont

- Dépôt : `https://github.com/tbolon/RtfPipe`
- Révision historique documentée : `ab760a31af9b735caf5502597f6b6aca61384d25`
- Date/objet vérifiés : 2026-02-24, `code cleanup`
- Statut : confirmée comme objet Git disponible
- Licence : MIT
- Copyright : `Eric Domke`, 2018
- Décision : les composants peuvent être étudiés et réutilisés sous réserve d'attribution complète.

### Licence

La licence vérifiée à la révision `ab760a31af9b735caf5502597f6b6aca61384d25` est MIT. Elle exige la conservation de l'avis de copyright et du texte de permission dans toutes les copies ou portions substantielles.

La source amont `erdomke/RtfPipe` expose également MIT avec le copyright Eric Domke 2018. Cette indication confirme la licence du projet, mais la révision historique principale reste identifiée par la révision `ab760a31...` du fork `tbolon/RtfPipe`.

## Référence historique différente

Le sous-module `libs/RtfPipe` de `QuestPDFExtensions` pointait auparavant vers :

- URL : `https://github.com/tbolon/RtfPipe`
- Commit : `11afc0b84e0d2b0b356744868e4d88b2b4645880`
- Date/objet : 2026-02-26, `refacto`

`11afc0b...` est un enfant direct de `ab760a31...` dans `tbolon/RtfPipe`.

**Décision :** décrire `11afc0b...` comme une révision postérieure basée directement sur `ab760a31...`, puis vérifier les changements entre les deux révisions avant toute comparaison avec l'internalisation.

## Composants actuels du POC

| Composant | Statut | Justification |
|---|---|---|
| `RtfSource.cs` | `new` | Implémentation interne minimale du POC ; aucune correspondance exacte vérifiée dans RtfPipe. |
| `RtfStreamReader.cs` | `new` | Implémentation actuelle créée pour les limites et frontières du POC ; ne doit pas être attribuée automatiquement à RtfPipe. |
| `RtfLexer.cs` | `new` | Lexer minimal écrit pour ce dépôt ; aucun corpus source ni port ligne à ligne vérifié. |
| `RtfTokens.cs` | `new` | Modèle de tokens propre au POC. |
| `RtfParser.cs` | `new` | Récupération et extraction textuelle minimales propres au POC. |
| `RtfDocument.cs` | `new` | AST/Résultat interne propre au POC. |
| `RtfDiagnostics.cs` | `new` | Codes temporaires propres au POC. |
| `RtfExceptions.cs` | `new` | Exceptions temporaires propres au POC. |

Ces statuts ne constituent pas une preuve qu'aucun concept n'est inspiré de RtfPipe. Ils indiquent seulement qu'aucun copier-coller ou correspondance historique vérifiable n'a encore été établi.

## Composants amonts susceptibles d'être extraits

- `RtfPipe/Foundation/RtfStreamReader.cs`
- `RtfPipe/Foundation/TextEncoding.cs`
- `RtfPipe/Foundation/BinaryEncoding.cs`
- `RtfPipe/Tokens/*`
- `RtfPipe/Parser.cs`
- `RtfPipe/Parser.Mapping.cs`
- `RtfPipe/RtfSource.cs`

Chaque fichier reste `unknown` jusqu'à la comparaison exacte avec une révision approuvée et l'attribution de toute modification locale.

## Décisions

- `ab760a31af9b735caf5502597f6b6aca61384d25` est vérifié comme révision Git MIT.
- `11afc0b84e0d2b0b356744868e4d88b2b4645880` est vérifié comme ancien pointeur de sous-module historique, mais distinct de `ab760a31...`.
- Aucun fichier du POC actuel n'est déclaré copie RtfPipe sur la seule base de ce document.
- Toute future extraction doit conserver le texte MIT intégral et l'avis Eric Domke 2018.
