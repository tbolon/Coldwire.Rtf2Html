# Conception — construction des éléments sémantiques

**Statut :** approuvé le 2026-12-21
**Dépendances :** lecture/encodage, diagnostics/récupération, architecture stateful du parser, writer HTML sécurisé

## Intent et pourquoi

Le parser produit un texte visible brut (`RtfDocument.VisibleText`) et le writer consomme un modèle sémantique (`HtmlDocument`).
Rien ne relie les deux : la bibliothèque ne convertit pas encore de RTF en HTML.

Cette tranche construit le `HtmlDocument` à partir du parsing, pour obtenir une première conversion de bout en bout, toujours interne.

## Périmètre proposé

- paragraphes : `\par` ferme le paragraphe courant, `\pard` réinitialise ses propriétés ;
- sauts de ligne : `\line` ;
- caractères : `\b`, `\i`, `\ul`, leurs formes désactivées (`\b0`, `\i0`, `\ulnone`, `\ul0`) et `\plain` ;
- état de style porté par la portée RTF et restauré à la fermeture du groupe ;
- fusion des textes consécutifs de même style en un seul run ;
- diagnostics RTF et HTML réunis dans un résultat unique, dans l'ordre de lecture ;
- façade interne `string`/`TextReader`/`Stream` vers fragment HTML et diagnostics.

## Hors périmètre

Titres, listes, tableaux, liens, champs, images et objets : spécifications suivantes.
Couleurs, polices, tailles, alignement et API publique : non traités.

## Approches examinées

### 1. Le contexte du parser émet des blocs et des runs — recommandée

`RtfParserContext` remplace son `StringBuilder` unique par un constructeur sémantique qui reçoit texte, ruptures et changements de style.

Un seul passage, pas d'AST intermédiaire, conforme à l'architecture stateful approuvée.
`VisibleText` peut être dérivé des runs pour conserver les tests actuels.

### 2. Modèle RTF intermédiaire puis transformation

Plus proche de RtfPipe et mieux découplé, mais ajoute un second modèle en mémoire sans besoin démontré pour ce périmètre.

## Règles

- Un paragraphe vide est conservé sous forme de `<p><br /></p>`, pour préserver les lignes blanches de `RichTextBox`.
- Le `\par` final d'un document RichEdit ne crée pas de paragraphe vide supplémentaire.
- `\tab` reste un caractère tabulation dans le texte.
- `\sect`, `\page` et `\` suivi d'un retour à la ligne terminent le paragraphe comme `\par`.
- Un caractère de contrôle invalide devient `U+FFFD` dès le parsing, pour que son diagnostic reste dans l'ordre de lecture.
- Les caractères nuls bruts de la source sont ignorés.
- `\cell` et `\row` restent des séparateurs textuels jusqu'à la spécification des tableaux.
- Un control word de mise en forme non pris en charge conserve le texte et produit un diagnostic.

## Décisions

1. Le périmètre ci-dessus est le premier incrément.
2. Les lignes blanches sont conservées par `<p><br /></p>`.
3. Les diagnostics ne sont pas agrégés : un diagnostic par occurrence, comme auparavant. L'agrégation reste une question ouverte.

## Validation

- conversion de bout en bout de fixtures `string` et `Stream` ;
- styles imbriqués et restaurés à la fermeture de groupe ;
- sortie vérifiée exactement, diagnostics compris ;
- aucune API publique ni dépendance ajoutée ;
- compilation `net8.0` et `net472`.
