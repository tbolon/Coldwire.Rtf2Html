# Spécification — Diagnostics et récupération textuelle

**Statut :** approuvé le 2026-12-06
**Dépendance :** POC d'extraction limitée approuvé le 2026-12-06

## Intent

Rendre les dégradations locales visibles sans multiplier les codes publics, les classes ou les exceptions.

Cette spécification définit un niveau de diagnostic interne léger. Elle ne fige pas encore les types publics, le mode strict complet ni les catégories futures d'images, objets ou champs.

## Approches examinées

### 1. Catalogue stable réduit — recommandée

Utiliser quelques codes larges décrivant la nature de la perte, avec un message, une action appliquée, une sévérité et une position source.

**Avantages :**

- limite le volume initial de code ;
- donne déjà une API interne structurée ;
- permet d'ajouter des sous-types plus précis plus tard ;
- facilite les tests et un futur mode strict.

**Inconvénients :**

- plusieurs constructions peuvent partager un même code ;
- certains détails exigent une lecture du message ;
- les diagnostics ne sont pas exhaustifs dès le premier produit.

### 2. Catalogue exhaustif

Créer un code différent pour chaque control word, encodage, groupe, payload ou anomalie Unicode.

**Inconvénients :**

- multiplie les constantes et les assertions ;
- fige trop tôt une API encore en phase de conception ;
- rend les tests plus coûteux sans bénéfice immédiat.

**Décision :** exclue.

### 3. Messages narratifs sans code

Collecter uniquement des messages et actions sous forme de texte.

**Inconvénients :**

- impossible de sélectionner un diagnostic en mode strict ;
- comparaison et traduction fragiles ;
- contrat moins stable pour les consommateurs futurs.

**Décision :** exclue.

**Décision finale :** option 1.

## Objectifs

- produire une liste structurée de diagnostics locaux ;
- conserver le texte visible récupérable autour d'une anomalie ;
- réduire le catalogue initial à quelques codes stables ;
- permettre à chaque diagnostic de décrire l'action appliquée ;
- permettre ultérieurement une sélection de codes en mode strict ;
- conserver les erreurs globales en exceptions typées ;
- rester interne tant que l'API publique n'est pas approuvée.

## Non-objectifs

Cette spécification ne fige pas :

- l'API publique définitive ;
- les codes publics exhaustifs ;
- les diagnostics d'images, objets ou champs ;
- une fidélité HTML complète ;
- les messages traduits ;
- la sérialisation des diagnostics ;
- le mode strict complet ;
- les offsets publics définitifs ;
- les règles exactes de normalisation des espaces.

## Modèle léger

La structure interne minimale doit fournir :

- `Severity` ;
- `Code` ;
- `Message` ;
- `Action` ;
- `Construction` ;
- `SourceOffset`.

Les champs `Message` et `Action` sont nécessaires pour expliquer ce que le code ne détaille pas.

## Codes initiaux

Le catalogue initial contient quatre codes larges :

### `UNSUPPORTED-CONSTRUCTION`

Une construction RTF connue ou inconnue ne peut pas être reproduite ou traitée.

Exemples :

- control word inconnu ;
- groupe inconnu ;
- destination ignorée, sauf les tables de métadonnées `\fonttbl`, `\colortbl`, `\stylesheet` et `\info`, ignorées sans diagnostic (révision approuvée le 2026-12-21) ;
- page de code non prise en charge ;
- payload binaire non rendu.

### `TEXT-DEGRADATION`

Une donnée textuelle est remplacée ou omise pour permettre la récupération.

Exemples :

- octet hexadécimal invalide ;
- séquence UTF-8 incomplète ;
- surrogate Unicode isolé ;
- valeur Unicode hors limites ;
- longueur binaire négative.

### `UNBALANCED-GROUP`

Un groupe RTF se termine avant son accolade fermante correspondante.

Le texte déjà identifiable reste visible.

### `UNKNOWN-CODEPAGE`

Une page de code ne fait pas partie du périmètre minimal.

Ce code reste distinct de `TEXT-DEGRADATION` pour permettre une sélection explicite en mode strict.

Le champ `UNSUPPORTED-CONSTRUCTION` peut aussi rester présent pour les autres destinations inconnues.

## Sévérité

Deux sévérités internes suffisent :

- `Warning` : perte locale récupérable ;
- `Error` : erreur locale grave qui empêche une construction de produire son contenu habituel.

Un diagnostic `Error` reste récupérable en mode best-effort.

Il ne devient fatal qu'après sélection dans une configuration du futur mode strict.

Mapping initial :

- `UNSUPPORTED-CONSTRUCTION` : `Warning` ;
- `TEXT-DEGRADATION` : `Error` ;
- `UNBALANCED-GROUP` : `Error` ;
- `UNKNOWN-CODEPAGE` : `Warning`.

Ce mapping est interne. Il pourra être revu avec l'API publique.

## Mode strict

Le mode strict futur accepte une liste de codes sélectionnés.

Exemple conceptuel :

```text
StrictCodes = [ "UNKNOWN-CODEPAGE", "UNBALANCED-GROUP" ]
```

Comportement retenu :

- seul un code explicitement sélectionné rend la conversion fatale ;
- une sélection par code ne crée aucune règle spécifique par construction ;
- les diagnostics non sélectionnés restent best-effort ;
- une erreur globale reste une exception typée ;
- aucune spécification ne transforme automatiquement tous les diagnostics en fatal.

## Récupération textuelle

Les anomalies locales doivent respecter les règles suivantes :

- conserver le texte visible identifiable autour de l'anomalie ;
- ne pas retirer du texte innocent situé après la construction concernée ;
- remplacer ou omettre seulement les données dont la dégradation est mesurable ;
- ajouter au moins un diagnostic pour chaque perte ou remplacement ;
- éviter plusieurs diagnostics pour une seule anomalie simple ;
- conserver l'ordre des diagnostics dans l'ordre de lecture.

Les anomalies locales du même cycle peuvent produire plusieurs diagnostics si elles représentent plusieurs pertes distinctes.

## Position source

La position reste temporaire jusqu'à une spécification API publique.

Les offsets temporaires suivent les règles déjà approuvées :

- pour `Stream`, l'offset est compté en octets depuis le début du flux ;
- pour `TextReader` et `string`, l'offset est compté en caractères depuis le début ;
- les octets précédant le premier `{` ne sont pas comptés comme contenu RTF ;
- `SourceOffset` reste nullable lorsqu'il ne peut pas être déterminé.

## Construction concernée

Le champ `Construction` identifie la zone générale du modèle :

- `control-word` ;
- `control-symbol` ;
- `group` ;
- `binary` ;
- `unicode` ;
- `code-page` ;
- `stream` ;
- `text`.

Cette valeur décrit une famille, pas une liste exhaustive de control words.

## Migration des codes internes

Les anciens codes internes ne sont pas conservés comme alias.

Le remplacement immédiat utilise les quatre nouveaux codes.
Les anciens détails restent disponibles dans `Message`, `Action` et `Construction`.

## Erreurs globales

Les erreurs globales ne sont pas représentées comme des diagnostics locaux.

Elles restent des exceptions typées :

- source invalide ;
- taille ou profondeur dépassée ;
- lecture I/O ;
- payload binaire tronqué ;
- entrée globalement non exploitable.

Une entrée globale ne produit pas de tableau de diagnostics contractuel dans cette spécification.

Un payload binaire tronqué reste global : il utilise `RtfParseException` et aucun `RtfDocument` partiel n'est retourné.

Un payload binaire valide mais omis reste local : il utilise `UNSUPPORTED-CONSTRUCTION` et `Warning`.

Une longueur binaire négative reste locale : elle utilise `TEXT-DEGRADATION` et `Error`.

Le mode strict sélectionné lance une exception sans tableau de diagnostics contractuel. Aucun `RtfDocument` partiel n'est transporté par cette exception.

## Tests attendus

Chaque cas suivant doit produire une perte mesurable et un diagnostic :

- control word ou groupe inconnu ;
- page de code inconnue ;
- apostrophe hexadécimale invalide ;
- surrogate isolé ;
- groupe non fermé ;
- payload binaire omis ;
- séquence UTF-8 incomplète.

Le texte suivant le diagnostic doit rester visible.

Tests obligatoires :

- `Fin` reste visible après un groupe inconnu ;
- `café` reste récupérable après une apostrophe valide ;
- un groupe non fermé conserve le texte identifiable ;
- un diagnostic connaît son code, sa construction, son action et son offset ;
- l'ordre des diagnostics suit l'ordre de lecture ;
- un code strict sélectionné peut être testé comme fatal ;
- un code non sélectionné reste récupérable ;
- une erreur globale ne devient pas un diagnostic local.

## Contraintes techniques

- C# 12 ;
- `net8.0` et `net472` ;
- aucun nouveau package ;
- aucun type public à figer ;
- aucune dépendance au writer HTML ;
- aucun texte brut injecté ;
- aucune normalisation nouvelle des espaces ou retours à la ligne ;
- aucune API publique ajoutée tant que la spécification suivante ne la valide pas.

## Validation

La spécification est acceptée lorsque :

1. les quatre codes initiaux sont utilisés ;
2. chaque diagnostic expose sévérité, code, message, action, construction et offset ;
3. les diagnostics sont produits dans l'ordre de lecture ;
4. une perte locale conserve le texte suivant ;
5. aucune perte locale ne crée une exception globale ;
6. la sélection stricte fonctionne uniquement par code ;
7. les erreurs globales restent typées ;
8. les tests existants continuent de passer ;
9. `net8.0` et `net472` restent verts ;
10. aucun fichier de code HTML ou API publique n'est ajouté.

## Décisions retenues

- le catalogue initial contient quatre codes larges ;
- les détails restent dans le message, l'action et la construction ;
- une omission ou remplacement local produit au moins un diagnostic ;
- les erreurs globales restent des exceptions ;
- le mode strict rend fatal uniquement les codes sélectionnés ;
- les positions restent temporaires ;
- le modèle reste interne.

## Éléments reportés

- noms publics définitifs ;
- liste exhaustive des sévérités ;
- codes de haute précision ;
- traduction des messages ;
- sérialisation ;
- options strictes par catégorie combinée ;
- diagnostics d'images, objets et champs ;
- unité publique des offsets.
