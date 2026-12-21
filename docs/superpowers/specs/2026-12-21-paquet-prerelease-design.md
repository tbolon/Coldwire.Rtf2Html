# Conception — paquet NuGet prerelease

**Statut :** proposé, non approuvé
**Dépendances :** première version utilisable

## Intent

Produire un paquet prerelease installable, sans le publier tant que le propriétaire ne l'a pas décidé.

## Périmètre

- version `0.1.0-preview.1`, README propre au paquet, attribution RtfPipe jointe ;
- symboles `.snupkg` et SourceLink ;
- validation de compatibilité des API entre `net8.0` et `net472` à l'empaquetage ;
- workflow `Publish package` déclenché manuellement : il construit, teste, empaquette et conserve le paquet en artefact ; il ne pousse vers nuget.org que sur demande explicite, depuis `main`.

## Non-objectifs

Publication automatique, tag, release GitHub, signature du paquet.

## Règle modifiée

`AGENTS.md` interdisait toute publication NuGet et toute automatisation de release.
La règle est resserrée : publication uniquement par déclenchement manuel, aucune sortie de paquet commitée.

## Décisions du propriétaire avant publication

| Sujet | Proposition |
| --- | --- |
| Licence du dépôt | MIT : ajouter `LICENSE` et `PackageLicenseExpression` |
| Nom du paquet | `Coldwire.Rtf2Html`, libre sur nuget.org le 2026-12-21 |
| Clé NuGet | secret `NUGET_API_KEY` dans un environnement GitHub `nuget` avec approbation requise ; clé limitée à ce paquet |

Sans licence, les utilisateurs du paquet n'ont aucun droit d'usage explicite.
