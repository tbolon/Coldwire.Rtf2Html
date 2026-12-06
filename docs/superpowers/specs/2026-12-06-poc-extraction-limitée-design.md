# Spécification — POC d'extraction limitée du moteur RTF

**Statut :** approuvé le 2026-12-06

## Intent

Créer un premier POC jetable mais représentatif du pipeline RTF afin de valider :

- l'organisation du dépôt ;
- la séparation entre source binaire, lexer, AST interne et sortie ultérieure ;
- la gestion des encodages RTF ;
- la récupération sur les anomalies locales ;
- les frontières nécessaires aux futurs diagnostics.

Le POC reprend une partie du moteur de référence, mais ne constitue pas encore l'API publique du produit.

## Approches examinées

### 1. Extraction limitée — recommandée

Extraire uniquement les composants nécessaires à la lecture de la source, au découpage des tokens, à la construction d'une arborescence minimale de groupes et à la production de texte visible.

**Avantages :**

- permet de valider rapidement les structures attendues ;
- limite les risques de sécurité liés au HTML actuel ;
- évite de figer trop tôt une API publique ;
- conserve des éléments réutilisables pour les spécifications suivantes.

**Inconvénients :**

- ne teste pas encore le writer HTML ;
- nécessite une seconde intégration pour les éléments sémantiques.

### 2. Tranche verticale minimale

Réutiliser aussi le modèle et le writer pour produire du HTML pour du texte, des paragraphes et les styles simples.

**Inconvénients :**

- mélange les décisions de lecture, de sécurité HTML et d'API ;
- augmente fortement le périmètre du premier POC ;
- rend plus difficile l'isolation d'une régression d'encodage.

### 3. Scanner indépendant

Écrire un nouveau lexer sans importer RtfPipe.

**Inconvénients :**

- ne valide pas suffisamment la compatibilité avec le moteur de référence ;
- risque d'omettre les détails déjà traités par RtfPipe ;
- reprend une partie du travail d'analyse avant l'extraction autorisée.

**Décision :** option 1.

## Objectifs

Le POC doit accepter une entrée RTF :

- sous forme de `string` ;
- sous forme de `TextReader` ;
- sous forme de `Stream`.

Il doit produire uniquement une structure interne utilisable dans les tests :

- une représentation hiérarchique minimale ;
- du texte visible récupérable ;
- une liste structurée ou au minimum observable des anomalies locales ;
- des informations suffisantes pour distinguer les données omises.

La sortie initiale peut être limitée à du texte avec paragraphes élémentaires. Elle ne constitue pas la signature finale de l'API.

## Non-objectifs

Le POC ne doit pas encore :

- publier une API de conversion stable ;
- produire du HTML ;
- implémenter les images, objets, champs ou tableaux ;
- implémenter les styles complets ;
- implémenter le mode strict ;
- connecter QuestPDF ou un moteur HTML ;
- nettoyer ou rendre du HTML encapsulé ;
- figer les types publics de diagnostic ;
- installer ou modifier des dépendances de production.

## Contraintes techniques

- C# 12.
- `net8.0` comme cible de test.
- `net472` conservé comme cible de compatibilité.
- Aucun code dépendant de `System.Drawing`, QuestPDF, WinForms ou WPF.
- Aucun HTML brut.
- Aucun port réel tant que la provenance, les notices de licence et les modifications locales ne sont pas vérifiées.
- Les types internes importés ne doivent pas être exposés comme API publique.

## Fonctionnement prévu

### 1. Source

Une source interne uniformise les entrées :

- `Stream` : entrée complète recommandée ;
- `TextReader` : entrée texte, sans garantie de frontières multioctets ;
- `string` : adaptateur pratique principalement pour les tests.

Pour le POC, le flux fourni reste ouvert après conversion. Cette règle est également retenue pour les lecteurs.

Le POC applique temporairement les limites suivantes :

- taille maximale de la source : 16 Mo ;
- profondeur maximale des groupes : 256 ;
- nombre maximal de tokens : 500 000.

Un dépassement produit une exception globale typée distincte de l'entrée RTF invalide. Ces limites ne sont pas encore contractuelles et peuvent être réduites ou supprimées dans une spécification ultérieure.

### 2. Lecture binaire

Le lecteur de flux doit :

- démarrer sur la première séquence de données RTF valide ;
- ignorer les octets précédant le premier `{` ;
- maintenir un encodage courant ;
- prendre en charge les changements d'encodage au milieu du flux ;
- gérer les frontières de `Stream.Read` ;
- ne pas supposer qu'un buffer contient une séquence de caractères complète ;
- éviter les conversions partielles au changement d'encodage ;
- respecter une annulation coopérative si elle est ajoutée à l'API interne.

Les limites de lecture et de complexité ne sont pas encore publiées. Pour éviter un POC erratique, une limite temporaire doit être définie par test et portée par une exception typée en cas de dépassement.

### 3. Encodage

Comportement initial proposé :

- encodage RTF par défaut : ANSI ;
- `\ansicpgN` sélectionne une page de code ;
- `\cpgN` est reconnu comme variante de sélection de page de code ;
- `\binN` donne exactement `N` octets et non des caractères ;
- `\uN` produit un caractère Unicode ;
- `\ucN` détermine le nombre de caractères Unicode de substitution ;
- les caractères Unicode hors BMP sont représentés lorsqu'ils sont disponibles sur la cible ;
- un caractère de substitution remplace un caractère Unicode non directement portable ;
- les apostrophes hexadécimales sont décodées dans l'encodage courant ;
- une page de code inconnue produit un diagnostic local et utilise l'encodage de remplacement du POC ;
- les octets invalides ne provoquent pas une exception globale si une récupération sûre reste possible.

Une entrée `TextReader` est traitée comme du texte déjà décodé : elle ne reconstruit pas les changements de code page à partir d'octets absents. Les changements `\ansicpgN` ou `\'hh` restent utilisables uniquement comme information textuelle RTF fournie au lexer. Les données binaires ou dépendantes d'une page de code doivent être fournies par `Stream`.

Les limites exactes des substitutions doivent être vérifiées avec des fixtures Unicode.

### 4. Lexer

Le POC reconnaît au minimum :

- `{` et `}` ;
- control words ;
- control words numériques ;
- control symbols ;
- texte ;
- `\'hh` ;
- `\binN` ;
- groupes imbriqués ;
- fin prématurée de groupe ;
- groupes inconnus.

Les nombres hors limites raisonnables doivent être rejetés ou remplacés par un diagnostic selon leur valeur locale.

### 5. AST interne

L'arborescence minimale représente :

- les groupes ;
- les control words ;
- les runs de texte ;
- les échappements ;
- les payloads binaires ;
- une profondeur de groupe.

Le modèle interne reste interne au projet. Il ne doit pas devenir une API publique.

### 6. Récupération et erreurs

Le POC doit différencier :

- les anomalies locales récupérables ;
- les erreurs globales d'entrée ou d'E/S.

Les anomalies locales doivent être observables au moins dans une liste interne contenant :

- un code stable ;
- une sévérité ;
- un message ;
- une action appliquée ;
- la construction concernée ;
- une position source lorsque disponible.

Une destination ignorée, une image omise, un objet non rendu ou une construction inconnue ne doit pas supprimer silencieusement le texte qui suit.

Les anomalies globales utilisent une exception typée. Le POC peut introduire une exception interne `RtfParseException` et la remplacer ultérieurement par la façade publique approuvée.

Les exceptions locales strictes ne font pas partie du POC.

## Résultat du POC

Le POC doit valider au moins les cas suivants :

```rtf
{\rtf1\ansi Bonjour}
```

```rtf
{\rtf1\ansi\ansicpg1252 caf\'e9}
```

```rtf
{\rtf1\ansi\uc1\u945?}
```

```rtf
{\rtf1\ansi{\fonttbl{\f0 Arial;}}Texte}
```

```rtf
{\rtf1\ansi{\*\unknown\bin8 ABCDEFGH}Fin}
```

Les textes visibles attendus sont :

- première fixture : `Bonjour` ;
- deuxième fixture : `café` ;
- troisième fixture : le caractère Unicode produit par `\u945` ;
- quatrième fixture : `Texte` ;
- cinquième fixture : `Fin`.

Pour chaque fixture, les tests vérifient :

- le texte visible attendu ;
- la construction reconnue ou ignorée ;
- l'encodage utilisé ;
- les octets binaires consommés ;
- la profondeur des groupes ;
- les anomalies observables ;
- l'ouverture du flux après conversion.

Une fixture Unicode, une fixture code page et une fixture avec payload `\binN` sont obligatoires.

## API temporaire

Pour éviter de figer les futurs types publics, l'implémentation reste interne au POC :

- aucun projet consommateur ne doit dépendre de nouveaux types publics ;
- la façade temporaire peut être interne au projet de tests ;
- l'API publique définitive sera créée dans une spécification ultérieure.

La structure interne doit toutefois commencer à séparer :

- `RtfSource` ;
- `RtfStreamReader` ;
- `Lexer` ;
- `Parser` ;
- `Document`/AST minimal ;
- `Diagnostic`.

## Tests

Ajouter des tests ciblés dans `tests/Coldwire.Rtf2Html.Tests` :

- chargement de l'assembly ;
- `string` ASCII ;
- `Stream` ANSI/code page ;
- Unicode RTF ;
- payload binaire ;
- groupes imbriqués ;
- groupe non fermé ;
- contrôle inconnu ;
- groupe ignoré avec texte après ;
- octets avant le premier `{` ;
- frontière de lecture artificielle ;
- lecture conservée après erreur locale ;
- source laissée ouverte.

Les tests Microsoft.Testing.Platform/MSTest ou xUnit existants sont les seuls frameworks autorisés pour ce POC.

## Validation minimale

Le POC est accepté lorsque :

1. `dotnet restore` réussit ;
2. `dotnet build --configuration Release --no-restore` compile `net8.0` et `net472` ;
3. `dotnet test --configuration Release --no-build` passe sur Microsoft.Testing.Platform ;
4. les fixtures prioritaires conservent le texte visible attendu ;
5. une page de code, Unicode et `\binN` sont réellement testés ;
6. les anomalies locales restent observables ;
7. les exceptions globales sont typées ;
8. aucune API publique ne dépend de QuestPDF ou de `System.Drawing` ;
9. les fichiers importés sont attribués et leur licence est vérifiée ;
10. aucun fichier binaire, généré ou dépendance inutile n'est ajouté.

## Questions à trancher avant l'implémentation

### Décisions retenues pour ce POC

- **Visibilité de la façade temporaire :** interne, afin de ne pas figer une API publique.
- **Propriété des sources :** ne pas disposer les flux ni les readers fournis.
- **Encodage fallback :** remplacement explicite plus diagnostic, jamais échec silencieux.
- **Lecture brute :** privilégier `Stream` pour les fixtures binaires.
- **Portée HTML :** aucune pour ce POC.
- **Limites temporaires :** 16 Mo, 256 niveaux de groupes et 500 000 tokens.
- **TextReader :** texte déjà décodé uniquement, sans reconstruction des pages de code absentes.
- **Position source :** offset temporaire en caractères pour toutes les sources du POC.
- **Control words :** reconnaître uniquement les constructions nécessaires aux fixtures prioritaires, plus les deux variantes de page de code, Unicode, binaires et groupes inconnus.
- **Exceptions internes :** `RtfParseException` est la base globale ; `RtfLimitException` représente les dépassements temporaires.
- **Invalidité et limite :** une entrée invalide exploitable reste récupérée localement ; une limite dépassée utilise `RtfLimitException`.

### Décisions encore nécessaires

Toutes les décisions nécessaires à l'exécution du POC sont fixées. Toute extension des fixtures peut nécessiter une nouvelle spécification isolée.

## Hors de cette spécification

Cette spécification ne fige pas :

- les balises HTML autorisées ;
- les propriétés CSS ;
- les schémas d'URI ;
- les handlers d'images ;
- les fixtures RichTextBox/RichEdit complètes ;
- le packaging NuGet ;
- les sévérités publiques ;
- les codes publics des diagnostics ;
- le mode strict ;
- la conservation exacte des sauts de ligne et espaces.

## Points de décision qui pourront être reportés

- Nom exact des classes internes.
- Format exact des offsets.
- Format exact du texte visible intermédiaire.
- Limites finales de profondeur, taille et complexité.
- Comportement de la conversion Unicode sur les plateformes non .NET modernes.

