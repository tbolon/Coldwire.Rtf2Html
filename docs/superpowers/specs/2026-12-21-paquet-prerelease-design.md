# Conception — paquet NuGet prerelease

**Statut :** approuvé le 2026-12-21
**Dépendances :** première version utilisable

## Intent

Produire un paquet prerelease installable, sans le publier tant que le propriétaire ne l'a pas décidé.
La publication passe par le [Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing) de nuget.org, sans clé d'API stockée.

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

## Décisions du propriétaire

| Sujet | État |
| --- | --- |
| Licence du dépôt | décidée le 2026-12-21 : MIT (`LICENSE`, `PackageLicenseExpression`) |
| Nom du paquet | décidé le 2026-12-21 : `Coldwire.Rtf2Html` |
| Publication | décidée le 2026-12-21 : Trusted Publishing, sans secret `NUGET_API_KEY` |

## Configuration avant la première publication

Politique Trusted Publishing sur nuget.org :

| Champ | Valeur |
| --- | --- |
| Repository Owner | `tbolon` |
| Repository | `Coldwire.Rtf2Html` |
| Workflow File | `publish.yml` |
| Environment | `nuget` |

Côté GitHub, l'environnement `nuget` porte la variable `NUGET_USER`, nom du profil nuget.org (pas l'adresse e-mail).
Il est recommandé d'y exiger une approbation et de le limiter à la branche `main`.
Le job de publication est le seul à recevoir la permission `id-token: write`.
