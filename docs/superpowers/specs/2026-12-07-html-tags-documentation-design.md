# Conception — documentation centralisée des balises HTML

**Statut :** approuvé le 2026-12-07
**Dépendance :** spécification approuvée du writer HTML sécurisé

## Intent et pourquoi

Documenter précisément la structure actuellement implémentée du writer HTML direct et centraliser les représentations des balises fréquentes afin d'éviter les interpolations, concaténations et allocations répétées.

Cette tranche est documentaire et architecturale. Elle ne modifie pas le code de production, ne lance aucun build ni test et ne publie aucune API publique. Elle fixe les décisions à vérifier dans une tranche d'implémentation ultérieure.

## Objectifs

- documenter le modèle sémantique interne déjà utilisé pour construire les commandes du writer ;
- documenter les contrats internes de `IHtmlFragmentWriter` et `DirectHtmlFragmentWriter` ;
- décrire le traitement des URI, des diagnostics, de l'encodage contextuel, de l'HTML encapsulé et des limites de performance ;
- conserver les noms, ouvrants, fermants et formes vides des balises allowlistées dans une structure centralisée interne ;
- éviter les allocations fréquentes dues aux interpolations, concaténations ou constructions répétées ;
- conserver une construction dynamique limitée aux niveaux de titre `h1` à `h6` et aux valeurs d'attribut encodées ;
- préciser les garanties communes pour `net8.0` et `net472` ;
- préparer une adaptation future vers AngleSharp sans modifier maintenant le writer ni ses dépendances ;
- fournir des critères de tests ciblés pour une implémentation TDD ultérieure.

## Non-objectifs

- aucune modification du comportement HTML observable ;
- aucune nouvelle méthode ou classe publique ;
- aucune exposition du modèle RTF ou du modèle sémantique HTML ;
- aucune dépendance runtime à AngleSharp, QuestPDF, HTML-to-PDF, WinForms, WPF ou `System.Drawing` ;
- aucun nettoyage ou parsing DOM de l'HTML encapsulé ;
- aucune implémentation immédiate d'un adaptateur AngleSharp ;
- aucune stabilisation ou publication de package ;
- aucune modification des diagnostics, codes, valeurs d'URI ou règles d'encodage approuvés ;
- aucun changement des politiques de texte, attribut, style ou sécurité ;
- aucun build ou test dans cette phase.

## Anti-objectifs

Ces comportements invalideraient la documentation ou la future implémentation :

- remplacer une balise par une chaîne HTML arbitraire ;
- ajouter une API publique pour exposer les noms ou structures internes ;
- rendre les tableaux ou dictionnaires mutables depuis le writer ou les tests ;
- utiliser une correspondance dépendante du `CultureInfo`, de la casse ou de données locales ;
- générer les balises fréquentes par interpolation ou concaténation à chaque appel ;
- utiliser une chaîne `"</" + tag + ">"` pour masquer une fermeture incorrecte ;
- ajouter `HtmlTags` comme dépendance transitive ou chemin de nettoyage HTML ;
- contourner l'encodage ou la validation URI dans une forme de balise préconstituée ;
- utiliser AngleSharp comme source de vérité pour le modèle sémantique ;
- faire varier les sorties selon les capacités du framework cible ;
- ignorer les diagnostics pour une balise ouverte, déséquilibrée ou refusée.

## Contraintes

- C# 12, `net8.0` et `net472` ;
- aucune nouvelle dépendance runtime ;
- la documentation reste en français ;
- la classe centrale reste interne ;
- les représentations sont sûres uniquement pour les balises de l'allowlist approuvée ;
- les écritures restent séquentielles sur `TextWriter` ;
- les URI et le contenu texte restent encodés dans leur contexte propre ;
- les fermetures suivent exactement la portée sémantique ouverte ;
- les structures centralisées sont initialisées une fois et peuvent être utilisées concurremment ;
- aucune donnée mutable partagée n'est exposée au writer ou aux tests.

## Approches considérées

### 1. Classe centrale `HtmlTags`

Centraliser les noms, ouvrants, fermants et formes vides dans une classe interne statique.

Avantages : points uniques pour les chaînes autorisées, moins de répétitions, mise en forme identique sur toutes les écritures, possibilité de vérifier les couples ouvrant/fermant. Inconvénients : risque d'accroître l'API interne et besoin de tests garantissant l'immuabilité et les correspondances.

### 2. Énumération et méthode `switch`

Identifier chaque balise par une valeur interne et convertir l'énumération en chaîne.

Avantages : typage plus explicite et centralisation des sorties. Inconvénients : chaque appel doit encore choisir ou construire une chaîne ; le `switch` répète la correspondance et ne couvre pas naturellement les formes vides attribuées.

### 3. Dictionnaires statiques par famille

Associer les noms sémantiques à des objets ouvrant/fermant.

Avantages : flexibilité et recherches centralisées. Inconvénients : allocations à l'initialisation, coût de recherche, mutabilité et ordres de dictionnaire inutiles pour les écritures directes.

### 4. Chaînes locales constantes

Conserver les constantes actuelles directement dans `DirectHtmlFragmentWriter`.

Avantages : aucune nouvelle structure. Inconvénients : noms et fermants restent dupliqués dans plusieurs méthodes, les interpolations restent présentes pour les titres et les chaînes composées, et les contrôles de cohérence restent dispersés.

## Approche retenue

Une classe interne statique `HtmlTags` centralise les données constantes de l'allowlist.

Elle conserve, pour chaque balise fréquente :

- un nom ASCII stable ;
- une chaîne ouvrante préconstituée ;
- une chaîne fermante préconstituée ;
- une forme vide préconstituée lorsque la balise est sans contenu dans son usage initial ;
- les informations nécessaires au pairage avec la pile des balises ouvertes.

Les exemples suivants décrivent le contrat documentaire, pas une exigence sur les signatures exactes du builder :

```text
HtmlTags.Paragraph.Open   -> "<p>"
HtmlTags.Paragraph.Close  -> "</p>"
HtmlTags.LineBreak.Empty  -> "<br />"
HtmlTags.Image.Empty      -> forme construite dynamiquement avec src et alt encodés
HtmlTags.Heading(level)   -> "<hN>" / "</hN>" pour N compris entre 1 et 6
```

Les balises constantes sont utilisées directement. Les titres restent dynamiques uniquement pour le niveau entre 1 et 6, et les valeurs d'attribut restent encodées avant d'être insérées dans les formes nécessaires aux liens et images.

Les caractéristiques de texte `strong`, `em` et `u` peuvent également utiliser des ouvrants et fermants préconstitués. Leur ordre d'imbrication reste stable : gras, puis italique, puis soulignement, conformément au comportement actuel.

## Modèle sémantique

Le modèle sémantique reste interne et représente les intentions de rendu sans stocker de chaîne HTML déjà sérialisée. Il comprend notamment les paragraphes, titres, listes, tableaux, liens, images, textes, sauts de ligne, champs et caractéristiques de texte.

Le writer reçoit uniquement ces données ou ses commandes internes. Il ne connaît ni les groupes RTF, ni les control words, ni les types issus de RtfPipe.

Chaque implémentation future du writer devra produire les mêmes garanties que `DirectHtmlFragmentWriter` :

- aucune balise hors allowlist ;
- aucun attribut interdit ;
- aucune propriété CSS arbitraire ;
- aucune URI dangereuse ;
- aucune sortie HTML brute ;
- un diagnostic pour chaque perte locale observable.

## Interface interne `IHtmlFragmentWriter`

`IHtmlFragmentWriter` reste interne au package.

Elle sépare le moteur sémantique de l'émission concrète par les opérations suivantes :

- début et fin de document ;
- début et fin de paragraphe ;
- début et fin de titre avec niveau ;
- écriture de texte avec caractéristiques ;
- saut de ligne ;
- début et fin de lien ;
- début et fin de liste ordonnée ou non ordonnée ;
- début et fin d'élément de liste ;
- début et fin de tableau, ligne et cellule ;
- écriture d'une image ;
- écriture d'un remplacement visible pour diagnostic.

Les invariants restent ceux de la spécification du writer sécurisé :

- aucune méthode ne reçoit de HTML brut complet ;
- aucune méthode ne reçoit de chaîne CSS libre ;
- les URI restent typées avec leur contexte ;
- les caractéristiques sont limitées aux valeurs autorisées ;
- les diagnostics sont accessibles dans le résultat ou agrégés au niveau du rendu ;
- l'appelant ne connaît pas le moteur DOM ou AngleSharp utilisé par une implémentation future ;
- une commande de fin correspond à l'ouverture attendue.

Aucune méthode de cette interface n'est implicitement destinée à devenir publique. Une future API publique nécessitera une spécification séparée.

## `DirectHtmlFragmentWriter`

`DirectHtmlFragmentWriter` est l'implémentation directe interne du contrat. Il écrit séquentiellement sur le `TextWriter` fourni et conserve également le fragment dans son buffer interne.

Ses responsabilités sont :

- émettre les ouvrants et fermants préconstitués ;
- construire dynamiquement les six seuls niveaux de titre valides ;
- encoder le texte et les attributs dans leur contexte ;
- maintenir les piles des balises ouvertes et des états de lien ;
- détecter les fins déséquilibrées ou inattendues ;
- fermer les scopes ouverts lors de la finalisation ;
- rendre les URI sûres ou diagnostiquer leur rejet ;
- ajouter les diagnostics sans masquer les pertes locales ;
- ne jamais disposer le `TextWriter` fourni.

Les structures centralisées ne doivent pas devenir une seconde source de vérité de portée. La pile actuelle peut rester une pile de noms internes tant que chaque fin est vérifiée contre l'ouverture attendue. Une représentation plus fortement typée peut remplacer ce mécanisme si elle ne modifie ni les sorties ni les diagnostics.

## Structures de tags

La documentation distingue quatre usages :

1. **balise fixe** : nom, ouvrant et fermant préconstitués ;
2. **balise vide** : forme complète préconstituée ;
3. **balise dynamique à niveau** : uniquement `h1` à `h6` ;
4. **balise avec attribut encodé** : lien ou image, construite après validation et encodage.

| Famille | Balises | Traitement |
|---|---|---|
| Structure | `p`, `h1` à `h6`, `br` | constantes fixes, titres dynamiques, forme vide pour `br` |
| Emphase | `strong`, `em`, `u` | ouvrants/fermants constants |
| Liens | `a` | ouvrant/fermant constants avec `href` encodé dynamiquement |
| Listes | `ul`, `ol`, `li` | constantes fixes |
| Tableaux | `table`, `tr`, `th`, `td` | constantes fixes dans l'implémentation actuelle |
| Tableaux réservés | `thead`, `tbody` | balises allowlistées par la spécification générale, mais sans commande d'interface dans le writer direct actuel |
| Images | `img` | forme construite dynamiquement après validation de `src` et encodage de `alt` |

Toutes les constantes utilisent des minuscules ASCII fixes. Aucun dictionnaire n'est nécessaire pour les couples fixes : un accès directement typé évite les recherches, mutations et coûts de hash.

La prise en charge effective doit être explicitée dans le plan d'implémentation : soit `thead` et `tbody` sont ajoutés aux commandes internes avec leurs débuts/fins correspondants, soit ils restent réservés hors du modèle émis. Leur absence ne doit pas produire silencieusement une balise approchante.

## URI

La centralisation des balises ne modifie pas `HtmlUriValidator`.

- `href` accepte `http`, `https`, `mailto` et les références relatives sûres ;
- `src` accepte `http`, `https` et les références relatives sûres ;
- les références protocol-relatives, les backslashes, les contrôles, les espaces et les schémas inconnus restent refusés ;
- une URI valide est encodée comme valeur d'attribut ;
- une URI de lien refusée rend du texte sans ancre ;
- une URI d'image refusée omet l'image ;
- chaque rejet produit un diagnostic stable `UnsafeUri` ou `ImageOmitted` selon le contexte approuvé.

La future centralisation ne doit pas stocker d'URI ni conserver une validation globale mutable.

## Diagnostics

La centralisation des balises doit rendre les erreurs plus faciles à vérifier, pas les supprimer.

Les diagnostics structurés restent indépendants des chaînes de balises. Les cas suivants restent observables :

- fin de document avec scopes ouverts ;
- fin de balise inattendue ;
- fin déséquilibrée ;
- niveau de titre hors limites ;
- style non pris en charge ;
- caractère invalide ;
- URI unsafe ;
- image omise ;
- texte placé directement sous une structure de tableau ;
- remplacement visible ;
- type sémantique ou attribut hors allowlist.

Le nom d'une balise interne ne remplace jamais le code stable du diagnostic ni son message et son action applicables.

## HTML encapsulé

Une chaîne HTML encapsulée provenant d'une source RTF ou d'un handler reste du contenu non privilégié.

Le chemin direct la traite comme texte si elle peut être conservée visiblement, sinon comme une omission diagnostiquée. Il n'y a aucun nettoyage, parser HTML ni adaptation DOM dans le writer direct.

Une politique future devra repasser chaque résultat par la même allowlist, l'encodage contextuel et les validations URI avant émission.

## Performance et mémoire

L'objectif de la centralisation est une réduction nette des allocations, pas une optimisation prématurée de chaque opération.

Règles :

- les chaînes fréquentes sont des propriétés statiques préinitialisées ;
- les tableaux de balises sont statiques et ne sont jamais modifiés ;
- les dictionnaires ne sont utilisés que si une recherche nommée apporte une nécessité démontrée ;
- les tableaux/dictionnaires mutables ne sont exposés à aucun appel interne ;
- les caractéristiques de texte ne construisent pas une liste de chaînes à chaque écriture ;
- les formes `h1` à `h6` sont préconstituées ou mises en cache selon une petite table statique ;
- les caractéristiques `strong`, `em` et `u` n'utilisent pas de liste temporaire pour chaque écriture ;
- les wraps autorisés peuvent être décrits par une petite structure statique ou par des embranchements constants ;
- les titres utilisent une représentation courte basée sur un niveau validé ;
- les attributs encodés restent les seules chaînes ajoutées pour les liens et images ;
- le fragment final reste dans `StringBuilder` et peut être écrit séquentiellement ;
- les piles restent proportionnelles à la profondeur sémantique ;
- les diagnostics restent proportionnels aux pertes observées ;
- aucun cache global mutable ni URI normalisée persistante n'est ajouté ;
- aucun encodage UTF-8, DOM ou sérialiseur complet n'est ajouté au chemin direct.

Les allocations restantes concernent principalement l'encodage des valeurs dynamiques, le texte encodé, les diagnostics, les collections de portée et la matérialisation finale du fragment.

## Compatibilité `net8.0` / `net472`

Les structures centralisées utilisent uniquement des API disponibles sur les deux frameworks :

- chaînes constantes ;
- classes statiques ;
- tableaux ou structures readonly ;
- `TextWriter`, `StringBuilder` et collections BCL existantes ;
- `Uri` et `CultureInfo.InvariantCulture` pour toute construction numérique de titre.

La conception exclut dans le code partagé :

- `Span<T>` ou `ReadOnlySpan<T>` dans des API internes récentes ;
- APIs d'interpolation ou d'encodage absentes de `net472` ;
- dépendances HTML tierces ;
- références à QuestPDF, WinForms, WPF ou `System.Drawing`.

Les noms publics restent inchangés ou absents. Toute API exposée sur les deux cibles devra être vérifiée séparément dans une spécification API.

## Thread-safety

Les données centrales sont immuables après l'initialisation.

Chaque instance de `DirectHtmlFragmentWriter` possède son propre `TextWriter`, fragment, pile de balises, pile de liens et liste de diagnostics. Aucun état partagé de conversion n'est requis.

Les propriétés statiques sont de lecture seule. Si une structure expose un tableau ou une liste, elle doit être inaccessible à l'extérieur de la classe centrale ou être retournée sous une forme réellement immuable.

L'utilisation simultanée de plusieurs writers ne partage aucune chaîne mutable ni aucune pile. Une même instance n'est toutefois pas implicitement conçue pour des appels concurrents : son `StringBuilder`, ses piles et ses diagnostics exigeraient une synchronisation avant tout usage multi-threadé, ce qui n'est pas prévu dans le chemin direct.

## Documentation utilisateur

La documentation distingue clairement :

- contrat public futur encore non stabilisé ;
- API interne et modèle sémantique ;
- comportement du fragment HTML ;
- allowlist et encodage ;
- diagnostics ;
- HTML encapsulé ;
- limites de performance ;
- compatibilité des frameworks ;
- stratégie future AngleSharp.

Les documents existants `README.md`, `docs/architecture.md` et `docs/requirements.md` restent la source de vérité pour les capacités produit. Cette spécification ajoute la structure interne du writer sans annoncer une API publique.

Une documentation utilisateur pourra ultérieurement expliquer que le projet produit un fragment autonome, que les données non prises en charge produisent des diagnostics et que le HTML encapsulé n'est pas rendu brut par défaut.

## Stratégie future AngleSharp

AngleSharp reste hors du runtime actuel.

Un adaptateur futur pourra accepter les mêmes commandes internes que `IHtmlFragmentWriter` et construire des nœuds DOM. Il devra :

- utiliser les mêmes noms de balises centralisés ;
- utiliser la même allowlist ;
- réutiliser les mêmes encodeurs texte et attribut ;
- appliquer les mêmes validations URI ;
- produire les mêmes diagnostics ;
- sérialiser uniquement les nœuds autorisés ;
- effectuer une validation finale après toute opération DOM ;
- ne jamais recevoir du HTML brut comme source ;
- rester dans un package ou adaptateur séparé.

Cette centralisation ne rend pas AngleSharp obligatoire et ne crée aucune dépendance transitive.

## Tests

Une tranche d'implémentation ultérieure devra ajouter des tests ciblés qui échoueraient si les invariants sont cassés :

- chaque balise fixe possède exactement l'ouvrant et le fermant attendus ;
- les niveaux `h1` à `h6` utilisent les formes dynamiques exactes ;
- les niveaux hors limites restent diagnostiqués sans sortie ;
- les balises strong, italic et underline conservent l'ordre attendu ;
- les sauts de ligne et formes vides restent exacts ;
- les couples ouvrant/fermant suivent l'ordre inverse de la pile ;
- une fin déséquilibrée produit un diagnostic et ne ferme pas une autre balise ;
- les écritures non autorisées n'existent pas dans le contrat normal ;
- les écritures constantes ne dépendent pas du contenu mutable ;
- plusieurs instances peuvent être utilisées sans état statique partagé ;
- les URI sûres/refusées conservent les comportements approuvés ;
- les attributs encodés échappent `&`, `"`, `'`, `<`, `>` et les caractères invalides ;
- les textes encodés échappent les caractères HTML nécessaires ;
- les tables, listes, liens, images et styles restent identiques aux sorties actuelles ;
- aucune référence d'assemblage AngleSharp, QuestPDF, WinForms, WPF ou `System.Drawing` n'est ajoutée ;
- les types HTML restent internes ;
- aucune méthode nommée `WriteRaw` n'est ajoutée ;
- les tests peuvent être exécutés sur les conventions existantes des deux frameworks.

La sortie exacte doit continuer à être vérifiée sans utiliser AngleSharp comme substitut à l'encodeur du writer.

## Builder-check

La vérification du document répond aux points suivants :

- les structures centralisées réduisent les allocations sans changer les sorties ;
- les tableaux ou dictionnaires statiques ne peuvent pas être mutés ou exposés ;
- les formes constantes sont compatibles avec `net472` ;
- chaque instance conserve son propre état ;
- chaque ouvrant possède exactement un fermant correspondant ;
- les niveaux dynamiques ne produisent que `h1` à `h6` ;
- les XML docs restent optionnelles et ne décrivent aucun contrat public implicite ;
- la documentation distingue clairement les API internes et toute éventuelle API future ;
- aucune dépendance runtime ni code AngleSharp n'est introduit ;
- les tests du plan ultérieur couvrent les couples, les déséquilibres, les attributs encodés et les URI.

## Décisions du builder

Le builder pourra décider :

- le nom exact de la classe centrale entre `HtmlTags` et un équivalent interne ;
- la représentation entre propriétés statiques, structure de constantes ou méthodes statiques ;
- l'utilisation d'un `readonly struct` pour un couple ouvrant/fermant ;
- l'intégration des caractéristiques strong, em et u dans les mêmes constantes ;
- la représentation exacte des niveaux de titre dynamiques ;
- l'emplacement précis des constantes dans `Internal/Html` ;
- les noms exacts des tests internes ;
- la stratégie de mesure d'allocation qui sera retenue, sans seuil arbitraire non approuvé ;
- la limite exacte des assertions XML docs, qui ne doit pas exposer un contrat public.

Le builder ne peut pas rouvrir :

- l'interdiction d'une API publique implicite ;
- l'obligation d'utiliser exclusivement les balises allowlistées ;
- l'interdiction du HTML brut ;
- l'interdiction du CSS arbitraire ;
- les schémas URI dangereux ;
- la séparation modèle sémantique/writer ;
- la suppression des diagnostics ;
- l'ajout anticipé d'une dépendance AngleSharp ;
- l'exposition du modèle RTF ou sémantique en API publique ;
- le changement hors scope de la sortie ou des conventions existantes.
