# Coldwire.Rtf2Html

Bibliothèque .NET destinée à convertir du contenu RTF en fragment HTML autonome.

> **État :** première version utilisable ; aucun package NuGet n'est encore publié.

## Objectif

Isoler la conversion RTF vers HTML de son futur rendu PDF afin que le résultat puisse être consommé par une bibliothèque distincte, notamment une intégration QuestPDF.

La priorité du convertisseur est de préserver le texte visible et d'exposer les dégradations, plutôt que de reproduire la mise en page RTF à l'identique.

## Installation

Aucun paquet n'est encore publié.
Le paquet prerelease se construit localement avec `dotnet pack src/Coldwire.Rtf2Html --configuration Release --output artifacts` ; voir la [spécification du paquet](docs/superpowers/specs/2026-12-21-paquet-prerelease-design.md).

## Exemple

```csharp
using Coldwire.Rtf2Html;

var result = RtfConverter.ToHtml(richTextBox.Rtf);

string html = result.Html; // fragment Unicode, sans <html> ni <body>

foreach (var diagnostic in result.Diagnostics)
{
    Console.WriteLine($"{diagnostic.Code} : {diagnostic.Message}");
}
```

Une anomalie locale garde le texte et produit un diagnostic.
Une mise en forme non rendue (couleur, retrait, liens, tableaux…) est un diagnostic `Info` regroupé par construction (`Occurrences`) ; pour ne garder que les pertes :
`result.Diagnostics.Where(d => d.Severity >= RtfDiagnosticSeverity.Warning)`.
`RtfConversionException` signale une source qui n'est pas du RTF ou qui dépasse une limite de protection.

## Fonctionnalités prévues

- sortie sous forme de fragment HTML ;
- conservation de la structure sémantique du document ;
- styles inline pour les caractéristiques supportées ;
- conversion best-effort accompagnée de diagnostics ;
- traitement extensible des images et objets ;
- cibles `net8.0` et `net472`.

## Projet

- [Introduction et historique](docs/introduction.md)
- [Exigences produit](docs/requirements.md)
- [Architecture](docs/architecture.md)
- [Writer HTML interne](docs/html-writer.md)

## Périmètre

Le rendu PDF, la mise en page PDF et l'intégration QuestPDF sont pris en charge par des projets distincts.

## Licence

Coldwire.Rtf2Html est distribué sous [licence MIT](LICENSE), Copyright (c) 2026 Thomas Bolon.

RtfPipe est utilisable sous licence MIT avec attribution à Eric Domke. Avant toute copie ou redistribution de code RtfPipe, conserver la licence complète et consulter l'[inventaire de provenance](docs/provenance/rtfpipe-inventory.md) et les [notices tierces](docs/provenance/third-party-notices.md).
