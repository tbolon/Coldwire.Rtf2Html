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
- URL immuable : `https://github.com/tbolon/RtfPipe/tree/ab760a31af9b735caf5502597f6b6aca61384d25`
- Empreinte Git : révision Git complète ci-dessus
- Décision : la licence du dépôt autorise l'étude apparente, mais aucune réutilisation de code n'est autorisée tant que chaque fichier, sa licence effective et ses modifications locales ne sont pas vérifiés.

### Licence

La licence vérifiée à la révision `ab760a31af9b735caf5502597f6b6aca61384d25` est MIT. Elle exige la conservation de l'avis de copyright et du texte de permission dans toutes les copies ou portions substantielles. Cette affirmation reste limitée à la licence du dépôt telle qu'elle est publiée à cette révision; elle n'établit pas les licences de tous les fichiers candidats.

La source amont `erdomke/RtfPipe` expose également MIT avec le copyright Eric Domke 2018. Cette indication confirme la licence du projet, mais la révision historique principale reste identifiée par la révision `ab760a31...` du fork `tbolon/RtfPipe`.

## Référence historique différente

Le sous-module `libs/RtfPipe` de `QuestPDFExtensions` pointait auparavant vers :

- URL : `https://github.com/tbolon/RtfPipe`
- Commit : `11afc0b84e0d2b0b356744868e4d88b2b4645880`
- URL immuable : `https://github.com/tbolon/RtfPipe/tree/11afc0b84e0d2b0b356744868e4d88b2b4645880`
- Date/objet : 2026-02-26, `refacto`

`11afc0b...` est un enfant direct de `ab760a31...` dans `tbolon/RtfPipe`.

**Décision :** décrire `11afc0b...` comme une révision postérieure basée directement sur `ab760a31...`, puis vérifier les changements entre les deux révisions avant toute comparaison avec l'internalisation.

## Composants actuels du POC

| Chemin | Statut | Source | Révision | Licence | Titulaire | Type | Décision | Empreinte du blob |
|---|---|---|---|---|---|---|---|---|
| `src/Coldwire.Rtf2Html/Internal/RtfSource.cs` | `new` | Ce dépôt | Commit actuel | À établir selon le projet | Thomas Bolon | Réécriture | Exclure de toute attribution RtfPipe jusqu'à comparaison | `557e426c2ac5b7fa47f3fe74c3947b077f1fe018` |
| `src/Coldwire.Rtf2Html/Internal/RtfStreamReader.cs` | `new` | Ce dépôt | Commit actuel | À établir selon le projet | Thomas Bolon | Réécriture | Exclure de toute attribution RtfPipe jusqu'à comparaison | `c48200413ec78f093b465232217300cd93ddd895` |
| `src/Coldwire.Rtf2Html/Internal/RtfLexer.cs` | `new` | Ce dépôt | Commit actuel | À établir selon le projet | Thomas Bolon | Réécriture | Exclure de toute attribution RtfPipe jusqu'à comparaison | `924e7134fc286591a039fc8ec57e78d052cf91e8` |
| `src/Coldwire.Rtf2Html/Internal/RtfTokens.cs` | `new` | Ce dépôt | Commit actuel | À établir selon le projet | Thomas Bolon | Réécriture | Exclure de toute attribution RtfPipe jusqu'à comparaison | `955b7171a1ad0c0b45e876f14dd5f49d08b87a61` |
| `src/Coldwire.Rtf2Html/Internal/RtfParser.cs` | `new` | Ce dépôt | Commit actuel | À établir selon le projet | Thomas Bolon | Réécriture | Exclure de toute attribution RtfPipe jusqu'à comparaison | `9126840a630e40e89da55b87580a704572571148` |
| `src/Coldwire.Rtf2Html/Internal/RtfDocument.cs` | `new` | Ce dépôt | Commit actuel | À établir selon le projet | Thomas Bolon | Réécriture | Exclure de toute attribution RtfPipe jusqu'à comparaison | `9d0f03659eca1579b03dbc7819b996ff1e8be391` |
| `src/Coldwire.Rtf2Html/Internal/RtfDiagnostics.cs` | `new` | Ce dépôt | Commit actuel | À établir selon le projet | Thomas Bolon | Réécriture | Exclure de toute attribution RtfPipe jusqu'à comparaison | `caf6a92ba1bcd86222e72cee43fec3f39c5c0315` |
| `src/Coldwire.Rtf2Html/Internal/RtfExceptions.cs` | `new` | Ce dépôt | Commit actuel | À établir selon le projet | Thomas Bolon | Réécriture | Exclure de toute attribution RtfPipe jusqu'à comparaison | `2b630a9900f796747652078c7b1ffa26c68f75f4` |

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
