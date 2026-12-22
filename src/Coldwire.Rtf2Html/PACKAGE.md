# Coldwire.Rtf2Html

Convertit du RTF en fragment HTML, pour `net8.0` et `net472`.

> **Prerelease :** l'API peut encore changer.

## Utilisation

```csharp
using Coldwire.Rtf2Html;

RtfConversionResult result = RtfConverter.ToHtml(rtf);

string html = result.Html; // fragment Unicode, sans <html> ni <body>

foreach (RtfDiagnostic diagnostic in result.Diagnostics)
{
    Console.WriteLine($"{diagnostic.Code} : {diagnostic.Message}");
}
```

## Comportement

- Le fragment n'emploie que les balises `p`, `br`, `strong`, `em` et `u`, sans attribut ni style.
- Le texte est encodé ; les caractères non ASCII restent tels quels, lisez le fragment en Unicode.
- Une anomalie locale garde le texte et produit un diagnostic.
- Une mise en forme non rendue (couleur, retrait, liens, tableaux…) est un diagnostic `Info` (code `IgnoredFormatting`), regroupé par construction : `Occurrences` donne le nombre d'occurrences. Pour ne garder que les pertes : `result.Diagnostics.Where(d => d.Severity >= RtfDiagnosticSeverity.Warning)`.
- `RtfConversionException` signale une source qui n'est pas du RTF ou qui dépasse une limite de protection.
- Les appels simultanés sont sûrs.

## Non pris en charge

Couleurs, polices, tailles, alignement, images, objets, ainsi que la structure des titres, listes, tableaux, liens et champs.
Leur texte visible est conservé.

## Licence

Licence MIT, Copyright (c) 2026 Thomas Bolon.

Le paquet joint `LICENSE-RtfPipe.txt` : RtfPipe, licence MIT, Copyright (c) 2018 Eric Domke.
