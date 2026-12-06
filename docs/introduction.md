# Introduction

## Contexte

Le besoin initial est d'insérer du texte riche stocké en RTF dans un document PDF généré par QuestPDF.

```text
RTF
  -> Coldwire.Rtf2Html
  -> fragment HTML
  -> bibliothèque distincte HTML vers PDF
  -> document final
```

Le rendu PDF reste hors de ce dépôt afin de ne pas coupler la conversion RTF à QuestPDF ou à un moteur HTML particulier.

## Point de départ

Le projet [`QuestPDFExtensions.Rtf`](https://github.com/tbolon/QuestPDFExtensions/tree/master/src/QuestPDFExtensions.Rtf) combine déjà la lecture du RTF, la génération HTML et son envoi vers l'extension HTML de QuestPDF.

Il internalise le moteur open source [RtfPipe](https://github.com/erdomke/RtfPipe), issu d'Eric Domke et distribué sous licence MIT.

Le pipeline RtfPipe couvre notamment :

```text
lecture RTF -> tokens -> document / AST -> éléments sémantiques -> HTML
```

`Coldwire.Rtf2Html` doit extraire la partie indépendante du PDF, puis la durcir avant toute publication.

## Choix d'implémentation

Trois stratégies ont été comparées :

1. **Extraire puis durcir le moteur existant** — retenue pour réduire le risque de régression sur le texte déjà pris en charge.
2. Réécrire un parseur et un AST neufs — écartée à ce stade en raison de son coût et du risque d'omettre des détails RTF.
3. Encapsuler une bibliothèque tierce — écartée à ce stade car les garanties de récupération, de sécurité et de diagnostics dépendraient d'une autre API.

## Bibliothèques examinées

**Parlot** n'est pas retenu comme moteur principal du parsing RTF, car ses parseurs de texte ne fournissent pas à eux seuls la lecture binaire, les changements de code page ou l'état des groupes RTF.

**AngleSharp** n'est pas prévu comme dépendance runtime de la génération HTML.

Il pourra servir dans les tests ou dans un futur adaptateur optionnel de nettoyage d'HTML encapsulé.

## Producteur RTF principal

Le corpus initial cible le contrôle WinForms `RichTextBox`, fondé sur RichEdit.

TODO : identifier les versions exactes de Windows, RichEdit et .NET utilisées pour produire et figer les fixtures de référence.

## À figer avant l'implémentation

- L'inventaire vérifié est disponible dans [docs/provenance/rtfpipe-inventory.md](provenance/rtfpipe-inventory.md).
- Les modifications locales historiques sont suivies dans [docs/provenance/local-modifications.md](provenance/local-modifications.md).
- TODO : définir le corpus initial issu de `RichTextBox`/RichEdit.
- TODO : valider les notices de licence et les fixtures redistribuables.
