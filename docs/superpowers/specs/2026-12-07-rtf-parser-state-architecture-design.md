# Conception — architecture stateful de RtfParser

**Statut :** proposé
**Dépendance :** POC d'extraction limitée, lecture/encodage et diagnostics approuvés le 2026-12-06

## Intent et pourquoi

Le POC concentre actuellement la décision métier dans `RtfParser.Parse`, avec un état local dispersé, une liste de control words connus et une arborescence interne qui conserve les scopes et tous les tokens. Cette organisation risque un switch central de plus en plus volumineux, des états incohérents et une mémoire inutile lorsque les styles, destinations, champs, images ou objets seront ajoutés.

Cette conception adopte le choix déjà approuvé **contexte partagé + gestionnaires enregistrés**. Elle vise un parsing paresseux, cohérent et borné en mémoire.

## Objectifs

- retirer les extensions futures du switch central du parser ;
- garder un seul propriétaire mutationnel pour l'encodage, les scopes, Unicode, les buffers différés et les diagnostics ;
- traiter les tokens dans l'ordre du lexer sans AST ni copie de source ;
- conserver les APIs internes existantes, sauf migrations documentées ;
- préserver le texte récupérable, l'ordre des diagnostics et les strict mode ;
- éviter les caches persistants, deep copies, tableaux de tous les tokens et sous-arbres d'AST ;
- rester compatible `net8.0` et `net472`, sans nouvelle dépendance.

## Non-objectifs

Cette spécification ne définit pas :

- l'API publique finale ;
- HTML, styles, balises ou sécurité du writer ;
- handlers publics d'images, objets ou champs ;
- tableaux, listes, liens ou champs complets ;
- offsets publics, limites définitives ou normalisation des espaces ;
- pages de code hors périmètre déjà approuvé.

## Contraintes

- aucun AST/deep copy/cache persistant n'est nécessaire ;
- `RtfLexer.ReadAll()` reste paresseux ;
- les sources `Stream`, `TextReader` et `string` restent ouvertes ou inchangées selon le contrat existant ;
- `Stream` reste recommandé pour les données binaires et `\binN` ;
- les anomalies locales restent récupérables sauf code strict sélectionné ;
- les erreurs globales restent des exceptions typées ;
- aucun package ni dépendance WinForms, WPF, `System.Drawing`, QuestPDF ou HTML-to-PDF n'est ajouté ;
- les types internes ne deviennent pas publics.

## Approches considérées

### 1. Contexte partagé avec gestionnaires enregistrés — retenue

Un `RtfParserContext` porte l'état courant. Les gestionnaires enregistrés traitent les contrôles, symboles, groupes, textes, binaires et événements de finalisation.

Avantages : une nouvelle construction modifie surtout un handler; l'état est observé en un seul endroit; scopes et diagnostics restent uniformes. Inconvénients : les handlers doivent définir explicitement leurs mutations et le registre exige des règles de priorité.

### 2. Visiteurs ou unions par classe de token

Chaque token implémenterait son comportement.

Décision : exclue. Cette approche déplace le switch dans les classes, rend les effets transversaux moins visibles et augmente les allocations ou les liens internes.

### 3. AST complet puis transformation

Construire tous les groupes et tokens avant de décoder ou produire du texte.

Décision : exclue. Elle stocke les données ignorées, multiplie les représentations, ajoute des passes inutiles et ne respecte pas l'objectif de mémoire bornée.

## Approche retenue

Le lexer reste la source lexicale paresseuse. Le parser possède un contexte unique créé pour une conversion, une pile transitoire de scopes et un registre déterministe de handlers.

```text
RtfLexer.ReadAll()
  -> RtfToken courant
  -> RtfParserContext
  -> handler enregistré
  -> mutation limitée de l'état courant
  -> texte/diagnostic/limite
  -> token suivant
```

Le token précédent n'est pas conservé après la résolution du handler. Il n'y a ni tableau de tous les tokens ni fichier de travail contenant l'arborescence complète.

## Structures

### `RtfParserContext`

Une instance par conversion. Elle contient uniquement :

- source et reader courants ;
- pile des scopes ;
- encodage courant ;
- état Unicode et buffer de substitution ;
- buffer hexadécimal différé ;
- texte visible cumulatif ;
- diagnostics ;
- strict mode ;
- compteurs de limites.

Il ne contient ni copie de source, ni AST, ni cache persistant. Les diagnostics sont ajoutés par une opération unique qui applique le strict mode.

### `RtfScopeFrame`

Un cadre minimal est poussé pour `{` et retiré pour `}`. Il contient :

- parent direct ;
- marqueur local ignoré ;
- changements locaux héritables ;
- informations minimales nécessaires aux handlers actifs.

Après fermeture, le cadre est retiré. Aucun `List<RtfGroup>` enfant ni relation à tous les descendants n'est conservée.

### `RtfTokenHandler`

Chaque handler reçoit le contexte courant et le token courant. Les catégories minimales sont :

- control word exact ;
- fallback control word ;
- control symbol exact ;
- fallback control symbol ;
- début/fin de groupe ;
- texte ;
- payload binaire ;
- finalisation.

Le registre utilise des correspondances exactes puis un fallback unique. `KnownControlWords` peut devenir le catalogue d'un handler connu au lieu d'un second mécanisme de décision éparpillé.

### Sortie légère

`RtfDocument` reste limité au texte visible, aux diagnostics et aux compteurs éventuels nécessaires. `RtfDocument.RootGroups`, `RtfGroup.Groups` et `RtfGroup.Tokens` ne doivent pas être conservés comme stockage normal du flux.

La migration de ces types internes peut supprimer les arborescences. Les signatures `RtfParser.Parse(RtfSource)` et `RtfParser.Parse(RtfSource, ISet<RtfDiagnosticCode>)` restent inchangées tant qu'une spécification ultérieure ne les modifie pas.

## Flux token

Pour chaque token :

1. finaliser les buffers différés qui doivent être coupés à cette frontière ;
2. résoudre le handler exact ou son fallback ;
3. modifier uniquement l'état courant ;
4. ajouter éventuellement du texte visible ou un diagnostic ;
5. appliquer strict mode ;
6. poursuivre avec le token suivant.

Les drains de diagnostics du stream surviennent au même rythme que les tokens. Ils ne sont pas copiés dans plusieurs structures.

## Partage de l'état

Les sections ont une durée de vie explicite :

- session : strict mode, liste de diagnostics, compteurs ;
- document : encodage textuel et texte visible ;
- scope : destinées ignorées et changements locaux ;
- token : buffer hexadécimal, surrogate, fallback `\ucN` ;
- source : lecteur, offset et état du décoder.

Une modification effectuée par un handler est immédiatement visible pour les handlers suivants. Une copie n'est créée que pour une donnée immutable ou un diagnostic. L'autorité d'encodage appartient au contexte; le stream reader applique seulement l'encodage choisi aux octets suivants.

Lors d'un changement de page de code, le contexte doit d'abord finaliser les octets hexadécimaux et l'état incomplet du décoder ancien. Les octets déjà décodés restent visibles. Le nouveau décoder n'est ensuite substitué qu'aux octets textuels ultérieurs. Aucun redécodage rétroactif n'est effectué.

## Gestion portée/groupe

- `{` pousse un cadre après vérification de la profondeur ;
- `}` finalise les buffers puis retire le cadre ;
- un enfant hérite de l'état ignoré du parent ;
- `\fonttbl`, `\unknown`, `*` ou leurs combinaisons peuvent marquer un scope ignoré ;
- le texte sortant reste visible après la fermeture si la destination ne doit plus être ignorée ;
- un groupe mal fermé est finalisé une seule fois avec diagnostic ;
- une profondeur supérieure à 256 reste une erreur globale.

La vérification ignoré lit le cadre courant puis remonte sa chaîne parent limitée à la profondeur vérifiée. Elle ne parcourt aucun descendant ni aucune liste complète de groupes.

## Unicode, fallback et encodage

- `\ucN`, `\uN`, les surrogates et les caractères de substitution restent au contexte ;
- les paires Unicode sont résolues uniquement sur les tokens consécutifs autorisés ;
- les octets `\'hh` sont accumulés puis décodés à une frontière déjà définie ;
- les buffers sont vidés avant fermeture de groupe, texte suivant ou changement d'encodage ;
- `U+FFFD` reste le fallback pour une dégradation mesurable ;
- `\binN` est consommé hors décodage;
- pour `TextReader`/`string`, aucune frontière binaire absente n'est reconstruite ;
- pour `Stream`, l'état incomplet du décoder reste dans `RtfStreamReader` jusqu'à résolution ;
- les caractères déjà visibles ne sont jamais redécodés.

Avant un changement d'encodage, les octets partiels ou hexadécimaux en attente sont finalisés afin qu'une seule valeur d'encodage existe au même instant.

`1252` désigne Windows-1252, pas ISO-8859-1, afin de couvrir les caractères 0x80–0x9F. `65001` désigne UTF-8. Toute autre page conserve l'encodage courant et produit `UNKNOWN-CODEPAGE`.

La limite temporaire de 16 Mo est comptée en octets lus pour `Stream` et en caractères UTF-16 disponibles pour `TextReader`/`string`, conformément aux spécifications déjà approuvées. Elle reste une limite globale de lecture, distincte de la limite binaire exacte de `\binN`.

## Diagnostics et strict mode

La fonction interne unique d'ajout garantit :

- sévérité, code, message, action, construction et offset ;
- ordre stable ;
- aucun double diagnostic pour une même anomalie simple ;
- exception immédiate uniquement pour un code strict sélectionné ;
- aucune transformation implicite d'un diagnostic local en erreur globale.

Dans les types internes migrés, les champs `Severity`, `Code` et `Construction` sont normalisés comme non-nullables. Les diagnostics provenant du lecteur de stream sont toujours complétés par des valeurs locales avant leur ajout au contexte.

Une anomalie demande l'ajout au contexte. Le contexte décide selon les stricts sélectionnés. Les diagnostics stream sont drainés avec la même position source que les diagnostics parser.

## Récupération

- un token inconnu est omis avec diagnostic ;
- un groupe mal fermé conserve le texte récupérable ;
- un groupe fermé inattendu ne supprime pas le texte suivant ;
- une paire Unicode incomplète est remplacée une fois ;
- un hexadécimal incomplet est finalisé une fois ;
- un payload tronqué reste une erreur globale ;
- un dépassement de limite reste une exception globale.

La récupération agit sur le scope courant, le buffer différé courant et le token courant. Elle ne parcourt pas l'input déjà lu.

## Limites et mémoire

Les limites temporaires restent 16 Mo, 256 scopes et 500 000 tokens.

Mémoire maximale ajoutée par le contexte :

- texte visible proportionnel au résultat ;
- diagnostics proportionnels aux pertes observées ;
- pile limitée à 256 scopes ;
- buffers Unicode/hexadécimal bornés ;
- payload binaire d'allocation exacte limitée ;
- buffers stream fixes ;
- aucun tableau de tokens ;
- aucune liste de scopes descendants ;
- aucun cache persistant par document ;
- aucune copie du texte source.

Le lexer doit rester la seule source des nouveaux tokens. Les scopes doivent être désalloués à leur fermeture. Les handlers ne peuvent pas augmenter ce budget par document sans validation explicite.

## Invariants de performance

- résolution exacte des noms fréquents en complexité moyenne O(1) ;
- aucun reparse du nom de control word dans chaque handler ;
- aucune remontée parent pour chaque caractère neutre ;
- aucune copie de texte source ;
- aucune construction d'arbre à chaque groupe ;
- flush différé uniquement aux frontières définies ;
- une seule lecture du buffer de diagnostics stream par token ;
- allocations proportionnelles au texte visible, aux scopes ouverts et aux diagnostics produits.

## Tests

Le builder doit vérifier :

- dispatch exact/fallback, priorité du registre et absence de switch central ;
- strict mode par code, pas par construction ;
- scopes imbriqués, héritage ignoré et fermeture complète ;
- groupe non fermé, groupe trop profond et limite de 500 000 tokens ;
- binaires exacts sur plusieurs lectures ;
- changements de page de code avant/après hexadécimal ;
- surrogates pairs, isolés et hors limites ;
- fallback `\ucN` ;
- ordre des diagnostics stream/parser ;
- conservation du stream/reader fourni ;
- aucun tableau de tous les tokens ni arbre persistant ;
- texte visible après toute dégradation locale.

## Compatibilité avec les APIs internes

Les points suivants restent l'interface minimale jusqu'à une spécification ultérieure :

- `RtfParser.Parse(RtfSource)` ;
- `RtfParser.Parse(RtfSource, ISet<RtfDiagnosticCode>)` ;
- `RtfLexer.ReadAll()` ;
- constructeurs `RtfSource` ;
- `RtfStreamReader` sans disposition de la source ;
- exceptions `RtfParseException`, `RtfLimitException`, `RtfStrictModeException`.

Une migration peut supprimer les groupes/tokens du document interne, mais elle ne doit pas modifier le contrat public tant qu'il n'en existe pas. Toute suppression d'API interne doit être mentionnée dans le plan d'exécution.

## Décisions laissées au builder

Le builder peut choisir :

- noms exacts des classes internes ;
- collections concrètes du registre ;
- instanciation des handlers ;
- organisation exacte des frames ;
- réutilisation ou suppression de `RtfDocument.RootGroups` ;
- helper concret de finalisation des buffers ;
- ordre exact des assertions et helpers de test.

Ces choix ne peuvent pas rouvrir :

- l'AST complet persistant ;
- le cache/deep copy des scopes ;
- le tableau de tous les tokens ;
- les doubles autorités d'encodage ;
- le strict mode implicite ;
- l'exposition des types internes ;
