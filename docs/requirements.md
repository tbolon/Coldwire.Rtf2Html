# Exigences produit

Ce document fixe les garanties communes aux spécifications fonctionnelles.

## Finalité

Transformer une entrée RTF en fragment HTML avec priorité à la conservation du texte visible et à l'observabilité des dégradations.

## Plateformes et dépendances

- La version initiale cible `net8.0` et `net472`.
- Le code utilise C# 12 sur les deux cibles.
- Le cœur ne dépend pas de QuestPDF, WinForms, WPF, `System.Drawing` ou d'un moteur de rendu PDF.
- TODO : confirmer les packages de compatibilité nécessaires aux futurs types publics de l'API.

## Modes de conversion

- Le mode best-effort est le mode par défaut.
- Une construction locale inconnue ou non supportée peut être remplacée ou omise si un diagnostic l'indique.
- Un mode strict opt-in permettra de rendre certains diagnostics fatals ; il n'est pas public dans la première version.
- Une erreur globale d'entrée, d'E/S ou de limite lève une exception typée.
- Une mise en forme ou une structure non rendue dont le texte visible est conservé (couleur, retrait, alignement, barré, puces natives, liens, tableaux) est signalée par un diagnostic `Info` ; la remise à l'état par défaut (`\cf0`, `\li0`, `\plain`, `\pard`) est silencieuse. Une perte de données reste `Warning` ou `Error`.
- TODO : définir les catégories de diagnostic rendues fatales en mode strict.
- TODO : définir si une exception stricte transporte un résultat partiel.

## Préservation du texte

Le convertisseur préserve le texte visible récupérable, y compris les caractères échappés, les apostrophes hexadécimales, Unicode RTF, les changements de code page et les résultats visibles des champs.

Une construction inconnue ne doit pas supprimer silencieusement le texte qui suit.

Chaque image omise, objet non rendu ou construction non prise en charge produit un diagnostic (`Warning` s'il y a perte, `Info` si seule une mise en forme est ignorée).

Les jeux de caractères des polices et les pages de code Windows courantes sont décodés.

Exception : les tables de métadonnées `\fonttbl`, `\colortbl`, `\stylesheet` et `\info` ne portent aucun texte visible et sont ignorées sans diagnostic, contenu compris.

TODO : définir la règle exacte de comparaison du texte, notamment la normalisation des espaces, retours à la ligne et caractères Unicode.

## Structure HTML

Le fragment conserve, lorsqu'ils sont identifiables, les paragraphes, sauts de ligne, niveaux de titre, listes, tableaux simples, liens, emphase, gras, italique et soulignement.

Les caractéristiques de style prises en charge sont rendues inline.

La fidélité visuelle n'est pas une exigence pour les sections, colonnes, marges, en-têtes, pieds de page ou sauts de page.

## Sécurité

- La sortie est encodée dans son contexte HTML.
- La génération n'utilise pas de rendu brut par défaut.
- `href` et `src` sont validés séparément.
- L'HTML encapsulé est ignoré ou converti en texte par défaut.
- Le résultat fourni par un handler reste soumis aux mêmes validations que les données issues du RTF.

TODO : définir les balises, attributs, propriétés CSS, schémas d'URI et types MIME autorisés.

TODO : définir la politique de nettoyage de l'HTML encapsulé lorsqu'elle sera activée.

## Images et objets

Le traitement des images et objets est extensible afin que le consommateur puisse retourner une URI, un texte alternatif ou demander l'omission du rendu.

Les handlers peuvent effectuer une opération d'E/S et être synchrones ou asynchrones.

La conversion d'une image WMF/EMF non prise en charge ne doit pas devenir une exception globale sur .NET moderne.

TODO : définir l'ordre des handlers, leur comportement après échec et la propagation de l'annulation.

## Diagnostics

Le résultat de conversion expose une liste structurée de diagnostics.

Chaque diagnostic fournit au minimum une sévérité, un code stable, un message, une action appliquée, la construction concernée et une position source lorsqu'elle est disponible.

Une omission ou un remplacement local de données produit au moins un diagnostic.

Trois niveaux, ordonnés par gravité : `Info` (mise en forme ignorée, texte intact), `Warning` (perte récupérable), `Error` (dégradation plus grave). `Severity >= Warning` écarte le bruit informatif.
Le code `IgnoredFormatting` désigne la mise en forme ignorée ; il n'est jamais utilisé pour une perte de texte, et un control word inconnu non classé reste `Warning`.
Les diagnostics `Info` d'une même construction sont regroupés par document : un seul diagnostic porte `Occurrences` et la position de la première occurrence. `Warning` et `Error` restent unitaires.

TODO : définir l'unité des offsets.

## Entrées et limites

La première version expose une entrée `string`.

L'entrée `Stream`, interne pour l'instant, est l'entrée complète lorsque le document contient des données binaires.

Une surcharge `TextReader` pourra être proposée avec ses limites documentées.

TODO : définir si les streams et readers fournis restent ouverts.

TODO : définir le fallback d'encodage.

TODO : définir les limites de taille, profondeur et complexité, ainsi que le comportement aux limites.

## API publique

La première version publie `RtfConverter.ToHtml`, dont le résultat contient le fragment HTML et les diagnostics.

Les handlers d'E/S sont reportés.

TODO : stabiliser les noms, signatures, exceptions et types de données publics.

TODO : vérifier la compatibilité de `ValueTask<T>`, `record`, nullable references et `CancellationToken` sur les deux frameworks.

## Validation

TODO : définir le corpus minimal produit par WinForms `RichTextBox`/RichEdit.

Le corpus devra couvrir le texte, les accents, Unicode, les styles de caractères, paragraphes, listes, tableaux simples, champs, images et objets disponibles dans le producteur.

TODO : définir les fixtures adversariales et leurs résultats attendus.

Les tests AngleSharp peuvent vérifier la structure du fragment dans son contexte d'insertion, sans remplacer les assertions sur le texte, l'encodage ou les diagnostics.

## Critères de sortie

- Aucun type public n'exige QuestPDF, `QuestPDFExtensions.Html` ou `System.Drawing`.
- L'API publique compile pour `net8.0` et `net472`.
- Les fixtures prioritaires conservent le texte attendu.
- Chaque perte locale mesurable produit un diagnostic.
- La sortie par défaut respecte la politique de sécurité définie.
- Les erreurs globales utilisent des exceptions typées.
- Le package respecte les licences et notices vérifiées.
