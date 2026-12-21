# Spécification — Lecture, encodage et erreurs globales

**Statut :** approuvé le 2026-12-06
**Dépendance :** POC d'extraction limitée approuvé le 2026-12-06

> **Révision approuvée le 2026-12-21** par la [première version utilisable](2026-12-21-premiere-version-utilisable-design.md), qui prévaut sur ce document :
>
> - les pages de code Windows, asiatiques comprises, et le `\fcharset` des polices sont décodés ;
> - sur `string` et `TextReader`, `\binN` ne consomme aucun caractère ;
> - une valeur numérique trop grande est une anomalie locale, sauf pour `\binN` ;
> - les exceptions globales dérivent de `RtfConversionException`, publique.

## Intent

Définir une couche de lecture RTF robuste capable de conserver exactement les données textuelles récupérables lors de lectures `Stream` morcelées, tout en différenciant clairement les données localement remplacées des erreurs globales.

Cette spécification porte sur la source, le décodage, les frontières d'octets et les exceptions globales. Elle ne fige ni l'API publique finale, ni le modèle sémantique complet, ni le writer HTML.

## Approches examinées

### 1. Lecture streaming avec décodage différé — recommandée

Lire les octets en blocs, conserver les octets et caractères décodables incomplets entre les lectures, appliquer la page de code courante aux données RTF textuelles, puis conserver les payloads `\binN` séparément.

**Avantages :**

- gère les flux dont `Stream.Read` retourne moins d'octets que demandé ;
- évite de charger tout le document avant le parsing ;
- supporte les caractères Unicode sur plusieurs octets coupés entre deux lectures ;
- permet de récupérer après un octet invalide sans perdre le reste du document ;
- conserve les limites temporaires liées à la source.

**Inconvénients :**

- le lecteur doit gérer explicitement les états du `Decoder` ;
- les changements d'encodage nécessitent une transition contrôlée ;
- les tests doivent simuler les tailles de blocs et les séquences coupées ;
- les offsets restent plus difficiles à normaliser entre `Stream`, `TextReader` et `string`.

### 2. Lecture complète du flux puis décodage

Lire intégralement le `Stream`, puis découper et décoder la source.

**Avantages :**

- simplifie l'implémentation initiale ;
- rend les changements d'encodage faciles à observer sur une suite d'octets complète ;
- évite certains effets des lectures partielles.

**Inconvénients :**

- charge jusqu'à 16 Mo ou plus avant traitement ;
- ne démontre pas la robustesse aux flux réseau ou aux wrappers partiels ;
- déplace les limites mémoire vers un buffer intermédiaire inutile ;
- complique une future API de streaming ou d'annulation.

**Décision :** option 1.

### 3. Décodage indépendant de chaque bloc

Convertir chaque résultat de `Stream.Read` sans conserver l'état décodage.

**Avantages :**

- implémentation courte ;
- facile à comprendre.

**Inconvénients :**

- coupe les caractères UTF-8 ou Unicode multioctets entre les blocs ;
- peut produire des caractères de remplacement à tort ;
- ne conserve pas correctement l'état d'un changement de code page ;
- incompatible avec la priorité de préservation du texte.

**Décision :** exclue.

## Objectifs

- accepter `Stream`, `TextReader` et `string` sans imposer une API publique ;
- recommander `Stream` pour les contenus binaires ;
- lire les streams par blocs tout en tolérant une livraison d'un octet à la fois ;
- conserver les octets incomplets jusqu'à leur résolution ;
- supporter le texte ANSI, Windows-1252 et UTF-8 RTF ;
- reconnaître `\ansicpg1252`, `\ansicpg65001`, `\cpg1252` et `\cpg65001` ;
- consommant exactement `N` octets pour `\binN` ;
- distinguer les anomalies locales récupérables des erreurs globales ;
- conserver les sources fournies par l'appelant ouvertes ;
- appliquer les limites temporaires déjà approuvées.

## Encodages supportés dans cette spécification

### Encodage par défaut

Le document RTF commence en ANSI. Dans cette spécification, l'ANSI implicite est représenté par Windows-1252.

### Page de code minimale

Les seuls basculements obligatoires sont :

- `1252` : Windows-1252 ;
- `65001` : UTF-8.

Tout autre nombre de page de code produit un diagnostic local et conserve l'encodage courant.

Cette spécification n'inclut pas les pages de code chinois, japonaises, coréennes ou autres pages Windows étendues. Elles pourront être ajoutées dans une spécification ultérieure après validation de dépendances et corpus.

### Contrôle d'encodage

Lorsqu'un contrôle reconnu change l'encodage :

1. les octets déjà décodés restent visibles ;
2. les octets textuels encore disponibles sont décodés avec le nouvel encodage ;
3. les octets partiels de l'ancien encodage sont résolus ou remplacés avant le changement ;
4. les octets appartenant à `\binN` ne passent jamais par le décodage textuel.

L'échec ou l'abandon d'un octet incomplet après l'arrivée d'un nouvel encodage produit un diagnostic local lorsqu'un remplacement peut être observé.

## Entrées

### Stream

`Stream` est l'entrée complète pour les octets RTF, les apostrophes hexadécimales, les changements de page de code et les payloads `\binN`.

Le lecteur doit :

- tolérer un buffer de sortie vide temporaire ;
- tolérer `Stream.Read` retournant moins d'octets que demandé ;
- traiter une lecture de zéro octet comme fin du flux ;
- ignorer les octets précédant le premier `{` ;
- respecter la limite temporaire de 16 Mo ;
- ne pas disposer le `Stream`.

Une sortie partielle ne doit pas être confondue avec une erreur globale tant que la lecture peut continuer.

À la fin du flux, tout octet incomplet déjà introduit par un encodage est résolu avec `U+FFFD` et `INVALID-UTF8-SEQUENCE` ou le code local équivalent. Cette résolution ne déclenche pas une erreur globale.

### TextReader

`TextReader` représente du texte déjà décodé. Il ne reconstruit aucune frontière binaire absente.

Pour `TextReader` :

- `\binN` doit produire un diagnostic local `BINARY-TEXT-INPUT` ;
- aucun octet RTF ne doit être inventé ;
- `\'hh` reste interprété uniquement comme texte RTF fourni ;
- `\ansicpg1252` ou `\ansicpg65001` peut changer les métadonnées textuelles reconnues, mais ne doit pas rétro-définir des octets absents ;
- le reader fourni reste ouvert.

### string

`string` est adapté uniquement par le même chemin que `TextReader`, comme séquence Unicode déjà décodée.

Les limites temporaires s'appliquent à sa taille en caractères.

## Apostrophes hexadécimales

Une séquence `\'hh` utilise l'encodage courant.

Cas obligatoires :

- `\'e9` sous Windows-1252 produit `é` ;
- `\'e9` sous UTF-8 est interprété comme octet UTF-8 incomplet ;
- `\'e9` suivi d'autres octets forme une séquence UTF-8 valide lorsque le résultat est disponible ;
- une séquence hexadécimale invalide produit un diagnostic local ;
- les caractères sans remplacement RTF sûr utilisent le caractère de remplacement documenté ;
- la séquence hexadécimale ne doit jamais injecter les deux caractères source `e9`.

Pour `TextReader` et `string`, une séquence `\'hh` reste un texte RTF fourni à partir de caractères déjà décodés. Elle ne doit pas produire une rétro-décodification d'octets absents. Une séquence invalide produit `U+FFFD` et `INVALID-HEX-ESCAPE`.

## Unicode RTF

Les règles temporaires déjà approuvées restent :

- `\uN` représente un caractère Unicode valide ;
- `\ucN` définit le nombre de caractères de substitution ;
- les caractères hors BMP sont représentés lorsqu'ils sont disponibles ;
- deux valeurs `\uN` consécutives formant une paire haute/basse valide représentent un caractère hors BMP ;
- une valeur UTF-16 haute doit être comprise entre 0xD800 et 0xDBFF et une valeur basse entre 0xDC00 et 0xDFFF ; le caractère est obtenu avec `0x10000 + ((high - 0xD800) * 0x400) + (low - 0xDC00)` ;
- jusqu'à `\ucN` caractères de substitution peuvent suivre chacun des deux composants, comme dans `\u-10179?\u-8704?` ; ils sont retirés sans séparer la paire ;
- tout autre texte, symbole, mot de contrôle ou frontière de groupe entre les deux composants sépare la paire (révision approuvée le 2026-12-21) ;
- une paire incomplète ou un surrogate isolé est remplacé par `U+FFFD` avec diagnostic `INVALID-SURROGATE` ;
- `\ucN` doit être compris entre 0 et 32 inclus ;
- une valeur négative ou supérieure à 32 produit `INVALID-UNICODE-FALLBACK` ;
- une valeur `\uN` négative qui ne représente pas un unsigned UTF-16 valide est ignorée avec diagnostic `INVALID-UNICODE-VALUE` ;
- le texte de substitution suivant `\uN` est retiré jusqu'à `\ucN` caractères ;
- une valeur numérique hors des limites `0..0x10ffff` produit un diagnostic et ne devient pas du texte ;
- les substitutions ne sont pas cumulées au-delà du nombre attendu.

## Payload binaire

Pour `\binN` :

- `N` est limité à une valeur non négative raisonnable ;
- `N` ne peut pas dépasser 16 Mo ;
- une valeur négative produit un diagnostic local `INVALID-BINARY-LENGTH` ;
- une valeur numérique supérieure à 16 Mo produit `RtfLimitException` ;
- exactement `N` octets sont consommés depuis un `Stream` ;
- les octets suivants doivent être traités comme syntaxe RTF normale ;
- les octets lus avant `N` ne sont pas décodés ;
- les octets après `N` ne sont pas avalés ;
- un payload tronqué déclenche `RtfParseException` sans résultat partiel ;
- un payload dans un `TextReader` ou `string` produit `BINARY-TEXT-INPUT`, le contrôle `\binN` est ignoré et tout le texte suivant reste visible ;
- un payload binaire non rendu produit toujours un diagnostic local.

## Découpage des octets

Le lecteur doit être testé avec au moins :

- un octet disponible par lecture ;
- deux octets disponibles par lecture ;
- un caractère UTF-8 dont tous les octets sont coupés ;
- un caractère Windows-1252 entouré de texte ASCII ;
- un changement `\ansicpg1252` puis `\'e9` ;
- un changement `\ansicpg65001` puis une séquence UTF-8 ;
- un caractère coupé juste avant une fin de flux ;
- un payload `\binN` dont les limites tombent entre plusieurs lectures ;
- des octets invalides ou tronqués suivis de texte RTF valide.

Les tests doivent vérifier que chaque flux fourni reste ouvert après conversion.

## Pages de code inconnues

Une page de code inconnue ou non disponible ne doit pas arrêter l'intégralité du document.

Comportement requis :

- conserver l'encodage courant ;
- produire un diagnostic local stable ;
- conserver le texte identifiable qui suit ;
- ne pas injecter silencieusement les octets bruts ;
- ajouter une mesure des données remplacées ou omises.

Le fallback final d'octets invalides est le caractère de remplacement `U+FFFD`, sauf si le contexte RTF permet une récupération plus précise.

## Erreurs globales

Une erreur globale est typée et distingue au minimum :

- `RtfParseException` : entrée RTF invalide ou globalement non exploitable ;
- `RtfLimitException` : dépassement de limite temporaire ;
- `RtfIoException` : erreur d'entrée/sortie lors de la lecture.

Pour cette spécification :

- un octet binaire tronqué dans `\binN` est une erreur globale ;
- une lecture d'un flux qui échoue est une erreur globale ;
- une taille supérieure à 16 Mo est une erreur globale ;
- une profondeur supérieure à 256 groupes est une erreur globale ;
- plus de 500 000 tokens constitue une erreur globale ;
- une source ne contenant aucun `{` exploitable est une `RtfParseException` ;
- des octets invalides récupérables restent locaux ;
- une page de code inconnue reste locale ;
- un groupe non fermé reste une récupération locale, sauf si une limite globale est dépassée.

Les exceptions doivent être internes à ce stade et ne doivent pas exposer le contenu RTF complet ni des secrets dans leurs messages.

## Diagnostics locaux

La structure temporaire doit permettre au minimum :

- un code stable ;
- une sévérité ;
- un message ;
- une action appliquée ;
- la construction concernée ;
- une position source lorsque disponible.

Codes minimaux prévus :

- `UNKNOWN-CODEPAGE` ;
- `INVALID-HEX-ESCAPE` ;
- `INVALID-UNICODE-VALUE` ;
- `INVALID-UNICODE-FALLBACK` ;
- `INVALID-BINARY-LENGTH` ;
- `INVALID-UTF8-SEQUENCE` ;
- `INVALID-SURROGATE` ;
- `BINARY-IGNORED` ;
- `BINARY-TEXT-INPUT` ;
- `UNBALANCED-GROUP`.

Le format et les noms publics de ces diagnostics restent hors périmètre.

## Propriété des sources

- `Stream`, `TextReader` et `string` fournis par l'appelant ne sont pas disposés ;
- les wrappers internes peuvent être disposés, mais pas la source sous-jacente ;
- la conversion avance jusqu'à la fin du document RTF exploité ;
- après une conversion normale, la position finale peut se trouver après le dernier octet utilisé ;
- après une exception globale, aucune garantie de position finale ne doit être promise ;
- le comportement avec une position initiale du stream est celui déjà documenté : ignorer les octets jusqu'au premier `{`.

## Positions source

Les positions internes restent temporaires :

- pour `Stream`, l'offset est compté en octets depuis le début du flux ;
- pour `TextReader` et `string`, l'offset est compté en caractères depuis le début de la source ;
- les offsets sont optionnels dans les diagnostics ;
- aucune unité publique n'est ajoutée par cette spécification ;
- les positions avant le premier `{` ne sont pas comptées comme contenu RTF.

Les limites temporaires utilisent aussi des unités explicites :

- pour `Stream`, 16 Mo sont comptés en octets lus ;
- pour `TextReader` et `string`, 16 Mo sont approximés par 16 Mo de caractères UTF-16 disponibles ;
- un dépassement inclusif à 16 Mo utilise la limite existante avant lecture du 16 777 217e octet ou caractère ;
- un flux sans position peut être compté pendant les lectures successives.

## Non-objectifs

Cette spécification ne définit pas :

- les pages de code étendues ;
- le mode strict ;
- les catégories strictes transformées en exceptions ;
- les handlers asynchrones ;
- l'annulation publique ;
- les erreurs partielles transportées dans une exception ;
- l'API publique ;
- les offsets publics ;
- les limites définitives ;
- le writer HTML ;
- les champs, images, objets, tableaux ou styles ;
- la normalisation finale des espaces ou retours à la ligne.

## Validation

La spécification est acceptée lorsque :

1. les blocs d'octets artificiels sont testés avec 1, 2 et plusieurs octets ;
2. Windows-1252 et UTF-8 sont réellement décodés ;
3. `\binN` consomme exactement les octets attendus ;
4. les pages de code inconnues restent locales ;
5. les octets invalides restent récupérables ;
6. les flux restent ouverts ;
7. les troncatures binaires et les erreurs d'I/O deviennent des exceptions typées ;
8. les limites temporaires restent typées ;
9. les deux frameworks compilent ;
10. aucune API publique n'est ajoutée ;
11. aucune dépendance de rendu ou de page de code externe n'est ajoutée ;
12. toutes les fixtures POC existantes continuent de passer.

## Rulings retenus

- **Approche retenue :** lecture streaming avec décodage différé.
- **Étendue minimale :** Windows-1252 et UTF-8.
- **Décodage multioctet :** l'état incomplet est conservé entre les lectures.
- **Sources :** rester ouvertes après conversion.
- **Payload binaire :** lecture brute hors décodage.
- **TextReader/string :** texte déjà décodé, sans reconstruction d'octets absents.
- **Payload tronqué :** `RtfParseException` sans résultat partiel.
- **Position du stream :** avance jusqu'à la fin du document RTF exploité.
- **Pages inconnues :** diagnostic local et maintien de l'encodage courant.
- **Erreurs récupérables :** diagnostics locaux ;
- **Erreurs globales :** exceptions typées.

## Décisions encore nécessaires

- nom exact des exceptions internes finales ;
- format public des positions source ;
- limites définitives remplaçant les seuils temporaires ;
- comportement exact de la lecture après troncature globale ;
- politique exacte de `FlushFinalBlock` pour les caractères de remplacement ;
- corpus minimal des pages de code 1252/65001.
