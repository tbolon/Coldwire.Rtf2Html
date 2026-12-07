# Writer HTML interne

Ce document décrit le writer HTML direct utilisé en interne par le convertisseur Rtf vers HTML. Le modèle sémantique, l'interface de rendu et les types de diagnostics restent internes jusqu'à une spécification publique distincte.

## Modèle sémantique

Le modèle sémantique représente les blocs et inlines déjà décodés : paragraphes, titres, textes, caractéristiques, liens, images, listes, tableaux et champs. Il ne contient ni control word RTF, ni chaîne HTML déjà sérialisée, ni propriété CSS arbitraire.

Le modèle produit une intention de rendu. Le constructeur sémantique ne connaît pas l'écriture finale, tandis que le writer ne reconstruit ni les groupes RTF ni les styles RTF.

## Contrat IHtmlFragmentWriter

`IHtmlFragmentWriter` est une interface interne. Elle décrit uniquement le début et la fin du document, les structures autorisées, le texte, les URI typées, les images et les remplacements visibles.

Elle n'accepte aucune chaîne HTML complète, aucune propriété CSS libre et aucun nom de balise arbitraire. Une implémentation future peut utiliser un DOM, mais elle doit conserver les mêmes garanties d'allowlist, d'encodage, de validation URI et de diagnostics.

## Writer direct

`DirectHtmlFragmentWriter` écrit séquentiellement sur le `TextWriter` fourni et conserve une copie du fragment pour le résultat. Il ne dispose pas le writer fourni.

Le writer :

- commence sans wrapper `<html>`, `<head>` ou `<body>` ;
- émet uniquement des minuscules ASCII de l'allowlist ;
- ferme les scopes ouverts dans l'ordre inverse ;
- diagnostique les fins inattendues ou déséquilibrées ;
- conserve l'état de document, de balises, de liens et de diagnostics localement à l'instance.

Une même instance n'est pas destinée aux appels concurrents. Plusieurs instances peuvent être utilisées séparément sans état partagé.

## Balises centralisées

`HtmlTags` centralise les chaînes constantes internes des balises fréquentes. Les constantes incluent les ouvrants, fermants et formes vides nécessaires au writer.

Les balises fixes sont utilisées directement. Les six niveaux de titre restent limités à `h1` à `h6`. Les attributs `href`, `src` et `alt` restent construits dynamiquement après validation ou encodage.

Les caractéristiques autorisées sont rendues dans un ordre stable :

- gras -> `strong` ;
- italique -> `em` ;
- souligné -> `u`.

Les balises `thead` et `tbody` restent réservées à une spécification future : elles ne sont pas ajoutées implicitement à l'interface ou au modèle émis actuellement.

## Encodage du texte

Le texte visible encode au minimum `&`, `<` et `>`. Les caractères de contrôle invalides deviennent `U+FFFD` ou sont omis avec diagnostic selon la politique approuvée.

Le contenu HTML encapsulé est traité comme texte littéral lorsqu'il peut être conservé visiblement. Il n'est jamais envoyé comme HTML brut.

## Encodage des attributs

Les attributs sont encodés séparément du texte. Les guillemets doubles, apostrophes, esperluettes, chevrons et caractères invalides sont traités selon le contexte d'attribut.

Les attributs autorisés restent limités à `href` sur `a` et `src`/`alt` sur `img`. Aucun gestionnaire d'événement, `style` libre ou attribut expérimental n'est ajouté.

## URI et schémas

Les liens acceptent les URI sûres `http`, `https`, `mailto` et les références relatives approuvées. Les images acceptent les URI sûres `http`, `https` et les références relatives approuvées.

Les références protocol-relatives, les backslashes, les espaces, caractères de contrôle et schémas inconnus ou dangereux sont refusés. Un lien refusé rend du texte sans ancre et une image refusée est omise avec diagnostic.

## Diagnostics

Le résultat expose des diagnostics structurés avec sévérité, code stable, message, action appliquée, construction concernée et position source lorsque disponible.

Les cas observés comprennent les URI unsafe, caractères invalides, styles non pris en charge, balises déséquilibrées, images omises, résultats de champs remplacés et types sémantiques non supportés.

Une omission locale reste visible dans le résultat plutôt que d'être convertie en succès silencieux.

## HTML encapsulé

Une chaîne HTML provenant du RTF ou d'un handler n'est pas une entrée privilégiée. Elle est encodée comme texte ou omise avec diagnostic selon sa préservation visible.

Le chemin direct ne nettoie pas le HTML, ne lance aucun parser DOM et ne contourne pas le writer final.

## Performance et mémoire

Les balises fréquentes sont préconstituées. Les tableaux ou dictionnaires centraux ne sont ni exposés ni mutables.

Les allocations restantes concernent principalement les valeurs encodées, les diagnostics, les collections de portée et le fragment final materialisé dans `StringBuilder`.

Le writer évite les listes temporaires pour les caractéristiques de texte et les constructions répétées des titres. L'encodage reste limité aux valeurs dynamiques.

## Compatibilité net8.0/net472

Le code partagé utilise `TextWriter`, `StringBuilder`, `Uri`, les chaînes et les collections BCL disponibles sur `net8.0` et `net472`.

Le cœur ne dépend pas de QuestPDF, HTML-to-PDF, WinForms, WPF ou `System.Drawing`. Les méthodes publiques restent une matière séparée à une spécification d'API.

## Thread-safety

Les constantes centrales sont immuables après initialisation. Les instances de writer possèdent leur propre buffer, leurs piles et leurs diagnostics.

Le partage simultané d'une même instance n'est pas garanti. Plusieurs instances distinctes peuvent écrire dans des contextes séparés.

## Extension future AngleSharp

AngleSharp reste hors du runtime actuel. Un adaptateur futur pourra implémenter `IHtmlFragmentWriter`, mais devra réutiliser la même allowlist, les mêmes encodeurs, les mêmes validations URI et les mêmes diagnostics.

Il ne recevra pas de HTML brut et ne remplacera pas la validation finale du writer direct.
