# Conception — writer HTML sécurisé découplé du modèle sémantique

**Statut :** approuvé le 2026-12-07
**Dépendance :** spécifications approuvées de lecture/encodage, diagnostics/récupération et architecture stateful du parser

## Intent et pourquoi

Produire un fragment HTML sûr à partir d'un modèle sémantique indépendant du RTF, sans exposer l'AST RTF, construire un DOM complet ni ajouter AngleSharp au runtime.

Le writer est la frontière finale de sécurité : les données RTF décodées, les résultats de champs, les URI et les données issues de handlers externes doivent y être encodées ou rejetées selon le même contexte.

## Objectifs

- séparer le modèle sémantique du moteur RTF et des détails d'émission HTML ;
- fournir une interface de rendu indépendante des balises concrètes et des bibliothèques DOM ;
- produire initialement du HTML direct avec `TextWriter`, sans dépendance HTML tierce ;
- permettre plus tard un adaptateur AngleSharp ou DOM sans modifier le modèle sémantique ;
- utiliser uniquement une allowlist explicite de balises, attributs, propriétés CSS et schémas d'URI ;
- encoder chaque valeur dans le contexte exact où elle apparaît ;
- conserver un fragment HTML autonome utilisable pour l'insertion dans une page ;
- rendre observable toute omission, remplacement ou URI rejeté ;
- préserver la compatibilité `net8.0`/`net472` sans nouvelle dépendance runtime ;
- garder les types du modèle interne hors de l'API publique jusqu'à une spécification séparée.

## Non-objectifs

- aucune implémentation AngleSharp maintenant ;
- aucun nettoyage générique d'une chaîne HTML encapsulée ;
- aucun DOM HTML obligatoire ;
- aucun support complet de HTML vers PDF ;
- aucune fidélité visuelle complète pour marges, sections, colonnes, en-têtes, pieds de page ou sauts de page ;
- aucun support complet des polices, couleurs riches, pseudo-classe CSS ou scripts ;
- aucune image ou objet transformé en données embarquées ;
- aucun JavaScript inline, gestionnaire d'événement ou attribut expérimental ;
- aucune API publique finale stabilisée ;
- aucune dépendance de production à QuestPDF, WinForms, WPF, `System.Drawing`, HTML-to-PDF ou AngleSharp ;
- aucune modification de code de production dans cette tranche de conception.

## Anti-objectifs

Ces comportements rendraient la spécification invalide même s'ils produisent du HTML valide :

- concaténer des chaînes RTF ou des URI dans du HTML brut ;
- exposer une méthode « écrire du HTML brut » à la chaîne de conversion normale ;
- effectuer un nettoyage seulement après émission d'une chaîne contenant du HTML encapsulé ;
- appliquer l'encodage texte à une valeur d'attribut, ou l'encodage HTML à une propriété CSS ;
- utiliser une balise ou un attribut accepté par son nom en ignorant son contexte ;
- accepter implicitement `javascript:`, `vbscript:`, `data:`, les schémas inconnus ou les références protocol-relatives ;
- rendre silencieusement une destination, une image ou un objet omis ;
- rendre le writer dépendant de types RTF, de `RtfPipe`, de styles RTF ou de l'AST lexical ;
- utiliser l'HTML généré comme source de vérité pour un futur nettoyage DOM.

## Contraintes

- C# 12, `net8.0` et `net472` ;
- aucune nouvelle dépendance runtime inutile ;
- les entrées et sorties restent sans effet sur la propriété des flux externes ;
- les données inconnues sont omises ou remplacées avec diagnostic ;
- les diagnostics locaux restent récupérables sauf sévérité ou mode strict déjà approuvé ;
- les limites de profondeur et de taille du parser restent valides dans la construction sémantique ;
- les adaptateurs ne peuvent pas contourner l'encodage, l'allowlist ou les validations du writer ;
- le texte visible reste prioritaire sur la reproduction exacte des mises en page ;
- un fragment ne contient ni `<html>`, ni `<head>`, ni `<body>`, sauf si une spécification ultérieure les ajoute explicitement.

## Modèle sémantique minimum

Le modèle sémantique est interne. Il représente une intention de rendu, pas du HTML déjà sérialisé ni des structures RTF.

Le noyau minimum comprend :

- `Document` : liste ordonnée de blocs racines ;
- `Paragraph` : bloc avec une liste ordonnée d'inlines ;
- `Heading` : bloc portant un niveau entre 1 et 6 ;
- `LineBreak` : saut de ligne explicite ;
- `Text` : texte visible déjà décodé ;
- `Run` : inline portant une liste limitée de caractéristiques ;
- `Link` : inline portant une URI validée ultérieurement par le writer ;
- `Image` : ressource portant une URI, un texte alternatif optionnel et une action d'omission ou de remplacement ;
- `List` : liste ordonnée ou non ordonnée ;
- `ListItem` : bloc ou liste d'inlines ;
- `Table`, `TableRow`, `TableHeaderCell` et `TableCell` : tables simples ;
- `Field` : paire représentant le résultat visible, le code source éventuellement conservé comme donnée diagnostique et le résultat de remplacement éventuel.

Chaque caractéristique est modélisée comme une valeur sémantique :

- gras ;
- italique ;
- souligné ;
- éventuellement barré seulement si une spécification ultérieure l'approuve ;
- niveau de paragraphe ou de titre ;
- alignement lorsqu'il est identifiable et supporté ;
- texte alternatif ;
- URI avec son contexte d'utilisation : lien ou ressource.

Les caractéristiques de style ne portent pas de chaîne CSS arbitraire. Une couleur, une police nommée, une taille ou une propriété CSS inconnue reste hors du modèle minimum jusqu'à une spécification dédiée.

Les champs rendent leur résultat visible. Le code du champ n'est pas traité comme du HTML encapsulé. Une image ou un objet non rendu devient un inline alternatif ou une omission accompagnée d'un diagnostic.

Les classes du modèle ne contiennent aucun marqueur de balise HTML, aucune propriété `style` libre, aucune URI déjà échappée et aucun gestionnaire AngleSharp.

### Frontière sémantique

Le parser fournit au constructeur sémantique des données déjà décodées, des diagnostics initiaux et des états de portée résolus.

Le constructeur sémantique produit un modèle de blocs/inlines. Il ne connaît ni la syntaxe RTF restante ni l'encodage de source.

Le writer traite le modèle comme une arborescence éphémère ou un flux de commandes. Il ne doit pas devenir responsable de la reconstruction des styles RTF, de l'évaluation des champs ou du décodage des octets.

## Approches considérées

### 1. Writer direct avec modèle sémantique — retenue

Le constructeur sémantique appelle une interface interne. Le writer direct encode les commandes sur `TextWriter`.

Avantages : aucune dépendance runtime, faible mémoire, contrôle direct des contextes, comportement déterministe. Inconvénients : plus de commandes à stabiliser pour les balises autorisées et moins de normalisation DOM automatique.

### 2. HTML brut puis nettoyage AngleSharp

Produire une chaîne riche puis la parser et la nettoyer.

Décision : exclue comme chemin normal. Elle conserve des entrées non fiables dans une chaîne intermédiaire, rend difficile la distinction des contextes, peut masquer une injection derrière une normalisation et ajoute AngleSharp en plus d'une seconde validation.

### 3. DOM complet comme modèle central

Utiliser AngleSharp ou une structure de nœuds comme modèle sémantique.

Décision : exclue. Le modèle dépendrait d'une bibliothèque tierce, augmenterait la mémoire et forcerait son API, ses exceptions et ses règles de sérialisation dans le cœur.

### 4. Sérialisation directe depuis l'AST RTF

Faire lire au writer les groupes, control words ou scopes RTF.

Décision : exclue. Elle couplerait fortement sécurité, encodage et moteur RTF, rendrait les champs ou handlers difficiles à substituer et empêcherait les autres producteurs sémantiques.

## Approche retenue

```text
RtfLexer
  -> RtfParserContext
  -> Document sémantique interne
  -> IHtmlFragmentWriter
       -> DirectHtmlFragmentWriter
            -> TextWriter
       -> Adaptateur AngleSharp futur optionnel
  -> résultat HTML + diagnostics
```

Le chemin direct ne reçoit jamais de HTML brut. Il connaît une allowlist finie et applique la validation à chaque écriture.

Le résultat reste un fragment autonome. Chaque implémentation fournit les mêmes garanties et retourne des diagnostics pour les mêmes pertes sémantiques.

## Interface abstraite de writer

Une interface interne unique constitue l'interface de rendu minimale :

- `WriteDocumentStart` / `WriteDocumentEnd` ;
- `WriteParagraphStart` / `WriteParagraphEnd` ;
- `WriteHeadingStart(level)` / `WriteHeadingEnd(level)` ;
- `WriteText(text, characteristics)` ;
- `WriteLineBreak` ;
- `WriteLinkStart(uri)` / `WriteLinkEnd` ;
- `WriteListStart(isOrdered)` / `WriteListEnd(isOrdered)` ;
- `WriteListItemStart` / `WriteListItemEnd` ;
- `WriteTableStart` / `WriteTableEnd` ;
- `WriteTableRowStart` / `WriteTableRowEnd` ;
- `WriteTableCellStart(isHeader)` / `WriteTableCellEnd(isHeader)` ;
- `WriteImage(image)` ;
- `WriteDiagnosticReplacement(replacement)` pour une perte locale rendue comme texte visible.

Les noms exacts et les types exacts restent des décisions du builder. L'interface doit respecter ces invariants :

- aucune méthode n'accepte une chaîne HTML complète ou un fragment déjà sérialisé ;
- aucune méthode n'accepte une propriété CSS arbitraire ;
- chaque URI est passée comme donnée typée avec son contexte `Link` ou `Image` ;
- les styles sont passés comme valeurs discriminées ou objet fortement typé ;
- l'implémentation peut être directe ou basée sur un DOM ultérieur ;
- les diagnostics sont produits par le writer ou agrégés dans le résultat partagé ;
- l'appelant ne reçoit pas d'exception liée à AngleSharp, au DOM ou à une bibliothèque tierce ;
- la portée des balises est fermée ou validée avant la commande suivante.

Cette interface est interne à la première tranche. Elle n'expose pas l'AST RTF ni les classes de lexing. Une API publique de rendu optionnelle pourra être spécifiée séparément. Elle ne doit pas rendre les classes sémantiques internes disponibles comme API publique par effet de bord.

Un adaptateur doit pouvoir recevoir un flux de construction ou une représentation sémantique séquentielle. Il ne doit pas être forcé de construire des lignes ou des nœuds DOM non nécessaires au format.

## Writer direct

Le writer direct écrit uniquement sur `TextWriter` ou une abstraction compatible synchronement disponible sur les deux frameworks.

Règles d'émission :

- commencer chaque document sans document wrapper ;
- fermer tous les éléments ouverts dans l'ordre inverse ;
- empêcher l'écriture d'un élément déséquilibré ;
- ne pas ajouter d'espaces invisibles destinés à masquer une omission ;
- utiliser les balises autorisées avec des minuscules ASCII fixes ;
- ajouter les attributs autorisés dans un ordre stable ;
- ne produire aucun `style` vide ou inutile ;
- ne produire aucun attribut absent à partir d'une valeur inconnue ;
- ne produire aucun HTML brut issu d'un handler.

L'écriture reste best-effort : une anomalie locale omet ou remplace l'élément concerné et ajoute un diagnostic. Une erreur globale d'I/O ou de limite suit les exceptions typées définies par les spécifications précédentes.

Le writer ne dispose pas `TextWriter`. Il n'utilise pas `WriteLine` pour insérer des retours de formatage, afin d'éviter des espaces visibles inattendus.

## Allowlist

### Balises

Initialement autorisées :

- structure : `p`, `br`, `h1` à `h6` ;
- emphase : `strong`, `em`, `u` ;
- liens : `a` ;
- listes : `ul`, `ol`, `li` ;
- tableaux : `table`, `thead`, `tbody`, `tr`, `th`, `td` ;
- images : `img`.

Interdites par défaut :

- `script`, `style`, `link`, `meta`, `base`, `iframe`, `object`, `embed`, `svg`, `math`, `template`, `form`, `input`, `button`, `video`, `audio`, `foreignObject` ;
- toute autre balise non explicitement autorisée ;
- tout commentaire HTML ;
- toute déclaration ou instruction de traitement ;
- toute chaîne HTML encapsulée.

Une balise inconnue du modèle sémantique ne doit pas être convertie en balise approchante sans diagnostic.

### Attributs

Attributs autorisés :

- `a` : `href`, uniquement après validation URI ;
- `img` : `src`, `alt`, uniquement après validation URI et encodage textuel ;
- `ol` : aucun attribut spécial dans le modèle initial ;
- tableaux : aucun attribut ;
- éléments de texte : aucun attribut sémantique arbitraire.

Attributs interdits :

- tous les gestionnaires d'événements commençant par `on` ;
- `style` issu d'une chaîne libre ;
- `srcdoc`, `ping`, `target`, `download`, `sandbox`, `formaction`, `contenteditable`, `autofocus` ;
- toute donnée non définie par la spécification.

Le texte alternatif est encodé comme valeur d'attribut. Il ne doit pas contenir une balise interprétable.

### Styles autorisés

Les caractéristiques suivantes ont une représentation sémantique autorisée :

- gras -> `strong` ;
- italique -> `em` ;
- souligné -> `u`.

Autres règles :

- aucune `font-family`, `font-size`, `color`, `background`, `position`, `width`, `height`, `url()`, `expression()`, `@import` ou `@property` ;
- aucune chaîne non validée ;
- aucun `;` dans une valeur produite ;
- aucune concaténation entre plusieurs sources de styles non contrôlées ;
- l'ordre des éléments imbriqués doit être stable ;
- aucune propriété CSS n'est émise dans le chemin initial.

Pour éviter deux autorités de rendu, la règle retenue est d'émettre les éléments sémantiques `strong`, `em` et `u` pour les caractéristiques simples lorsque le contexte le permet. Le style inline reste réservé aux caractéristiques qui n'ont pas d'élément sémantique autorisé. Dans cette tranche, les caractéristiques simples sont donc normalisées en éléments, tandis que les alignements, tailles ou couleurs restent hors périmètre.

## Encodage contextuel

Chaque contexte possède sa propre opération :

### Texte

Encoder au minimum :

- `&` -> `&amp;` ;
- `<` -> `&lt;` ;
- `>` -> `&gt;` ;
- les caractères de contrôle invalides -> remplacement observable ou omission avec diagnostic ;
- `U+0000` -> remplacement ou omission selon la politique commune du texte.

Le guillemet n'a pas besoin d'être encodé dans le texte. Les apostrophes ne sont jamais interprétées comme du début ou de la fin de balise.

### Valeur d'attribut

Encoder au minimum :

- `&` -> `&amp;` ;
- `"` -> `&quot;` ;
- `'` -> `&#39;` ;
- `<` -> `&lt;` ;
- `>` -> `&gt;` ;
- supprimer ou remplacer les caractères de contrôle invalides.

Les attributs sont toujours ajoutés entre guillemets doubles. Leur contenu ne passe pas par l'opération d'encodage du texte.

### Style

Produire uniquement des valeurs constantes issues de l'énumération des caractéristiques autorisées. L'ordre des propriétés est fixe. Aucun nom ou contenu provenant d'une chaîne RTF ne devient une propriété CSS.

### URI

Les URI sont validées séparément pour `href` et `src`.

Pour `href` :

- schémas autorisés : `http`, `https`, `mailto` ;
- URI relatives autorisées si elles ne commencent pas par `//`, `\\` ou une autre convention de référence réseau ;
- fragments relatifs autorisés ;
- schémas inconnus ou non autorisés rejetés ;
- `javascript:`, `vbscript:`, `data:`, `file:`, `blob:`, ainsi que les schémas contenant des contrôles ou des espaces rejetés.

Pour `src` :

- schémas autorisés : `http`, `https` ;
- URI relatives autorisées si elles ne commencent pas par `//`, `\\` ou une autre convention de référence réseau ;
- `data:`, `javascript:`, `vbscript:`, `blob:`, `file:` et les schémas inconnus rejetés ;
- aucune URI de police, feuille de style ou objet secondaire n'est déduite.

Pour les deux contextes :

- les caractères Unicode de contrôle, les espaces ordinaires, retours de ligne et tabulations causent rejet ;
- une backslash ne transforme pas une référence relative en référence réseau ;
- les URI protocol-relatives sont rejetées ;
- les encodages HTML ont lieu après la validation ;
- une URI valide est encodée comme valeur d'attribut ;
- une URI non valide produit un diagnostic stable et applique l'action « lien rendu sans ancre » ou « image omise », selon le contexte ;
- un lien valide ne doit pas être rendu avec `target` ou `download` implicite ;
- l'autorité doit être valide pour une URI absolue selon `Uri.TryCreate` sur les deux frameworks.

Une politique `mailto` doit être limitée à une chaîne sans caractères de contrôle contenant exactement un schéma `mailto`. Les adresses multiples, paramètres d'en-tête ou URI imbriquées peuvent être rejetées jusqu'à une spécification dédiée.

## Styles

Le modèle sémantique ne contient pas de CSS arbitraire. Chaque implémentation de writer valide les caractéristiques avant leur émission.

Les styles autorisés sont réduits au gras, à l'italique et au soulignement. Toute autre propriété doit produire un diagnostic `UnsupportedStyle` et être ignorée, jamais transmise en texte ou en style.

Les combinaisons sont rendues par des éléments imbriqués dans un ordre stable ou par des propriétés normalisées. Aucun ordre dépendant du dictionnaire, du hash ou de l'état de l'entrée ne doit modifier le HTML.

Dans le chemin initial, les éléments `strong`, `em` et `u` sont les seules sorties autorisées pour ces trois caractéristiques. Aucun attribut `style` inline n'est ajouté dans cette tranche.

## Diagnostics

Le writer ajoute au résultat commun des diagnostics structurés avec au minimum :

- code stable ;
- sévérité ;
- message ;
- action appliquée ;
- construction concernée ;
- position source lorsqu'elle est disponible.

Codes initiaux proposés :

- `UnsafeUri` : URI rejetée ;
- `UnsupportedTag` : élément sémantique sans représentation autorisée ;
- `UnsupportedAttribute` : attribut hors allowlist ;
- `UnsupportedStyle` : propriété ou combinaison hors périmètre ;
- `InvalidTextCharacter` : caractère texte invalide ou non encodable ;
- `HtmlRawRejected` : tentative de donnée HTML brut refusée ;
- `MalformedSemanticTree` : portée ou structure sémantique invalide ;
- `ImageOmitted` : image omise après validation ou perte externe ;
- `FieldReplacementApplied` : remplacement du résultat visible d'un champ.

Les codes sont des noms stables internes proposés. Le builder ne peut pas les remplacer par des messages locaux sans stabilité ni test.

Une omission produit un diagnostic même si la structure HTML reste valide. Un remplacement visible produit également un diagnostic. Un caractère ambigu encodé sans perte ne crée pas nécessairement de diagnostic ; un caractère supprimé, invalidé ou rendu par `U+FFFD` en crée un.

Une tentative d'écrire du HTML brut ou un type sémantique hors allowlist ne doit jamais être transformée en succès silencieux.

## HTML encapsulé

La chaîne HTML encapsulée provenant d'une source RTF ou d'un handler n'est pas rendue par défaut.

Comportement :

- le contenu est traité comme texte littéral si son visuel peut être conservé ;
- si son rendu comme texte rendrait le document trompeur ou impossible à segmenter, il est omis avec diagnostic ;
- aucun parser, nettoyage ou adaptation DOM n'est exécuté au writer direct ;
- une spécification future pourra ajouter un mode opt-in de nettoyage, mais la sortie finale repassera toujours par l'allowlist du writer.

Le résultat d'un handler reste soumis à ces mêmes validations. Une URL, du texte alternatif, une valeur de champ ou une chaîne HTML fournie par un handler ne reçoit aucun privilège.

## Stratégie future AngleSharp

AngleSharp reste une dépendance optionnelle future, sans lien avec le chemin direct actuel.

L'adaptateur futur devra :

- accepter uniquement les commandes ou éléments du modèle sémantique interne ;
- créer les nœuds via l'API DOM ;
- utiliser la même allowlist que le writer direct ;
- appliquer une validation URI identique ;
- réutiliser l'encodeur contextuel défini par la spécification ;
- produire les mêmes diagnostics qu'une perte équivalente du writer direct ;
- sérialiser uniquement le fragment autorisé ;
- ne jamais désactiver la validation finale pour exploiter une sérialisation AngleSharp ;
- ne pas utiliser AngleSharp pour nettoyer une entrée avant que cette politique ne soit approuvée ;
- rester hors du cœur du package tant qu'une spécification dédiée ne l'approuve pas.

Le modèle sémantique ne doit pas exposer des nœuds AngleSharp. L'adaptateur AngleSharp ne doit pas devenir la source des données sémantiques.

## Mémoire et performance

- le writer direct utilise une écriture séquentielle sur `TextWriter` ;
- aucune copie complète du modèle HTML ni chaîne intermédiaire complète n'est requise ;
- le fragment final peut être matérialisé dans une `StringBuilder` par la façade publique ;
- les modèles temporaires restent proportionnels aux blocs, inlines et scopes ouverts ;
- aucun arbre HTML complet ni cache persistant n'est requis ;
- les piles de balises ouvertes sont bornées par la profondeur sémantique validée ;
- les URI sont validées sans cache global mutable ;
- aucune liste globale de diagnostics HTML n'est dupliquée ;
- les données déjà encodées ne sont jamais encodées une seconde fois ;
- les sorties volumineuses sont évitées avant la validation exacte du contexte ;
- l'interface permet une implémentation sans allocation par caractère lorsque l'opération peut écrire directement.

Les limites exactes de taille, profondeur HTML et nombre de diagnostics peuvent reprendre les limites du parser ou être spécifiées séparément. Elles ne doivent pas être obtenues par une concaténation de chaînes non bornée.

## Compatibilité

- les API internes ne référencent ni `System.Drawing`, ni QuestPDF, ni WinForms, ni WPF ;
- `TextWriter`, `Uri`, les collections BCL et les chaînes simples restent disponibles sur les deux cibles ;
- le code ne dépend pas de `Span<T>`, `ReadOnlySpan<T>`, regex de génération récente ou API absentes de `net472` dans une signature publique ou interne partagée ;
- les tests doivent être compatibles avec les conventions existantes sur les deux frameworks ;
- une méthode publique récente doit avoir un shim ou rester interne ;
- `C# 12` reste autorisé sous les outils actuels tant que les API utilisées existent sur les deux frameworks ;
- l'implémentation AngleSharp future doit être un package séparé ou un adaptateur expérimental opt-in, jamais une dépendance transitive forcée ;
- les noms publics restent différés jusqu'à la spécification API.

## Tests

Les tests ciblés devront vérifier :

- chaque balise autorisée et le rejet de toute balise inconnue ;
- aucune méthode de rendu brut accessible dans le chemin normal ;
- encodage texte de `&`, `<`, `>`, apostrophe, guillemet et caractères Unicode ;
- encodage attribut séparé de l'encodage texte ;
- injection via nom d'attribut, nom de balise, style, URI ou texte alternatif ;
- URI autorisées/refusées pour `href` et `src` ;
- références relatives sûres, protocol-relatives, backslashes et schémas obscurs ;
- données HTML encapsulées traitées comme texte ou omises avec diagnostic ;
- styles autorisés, styles inconnus et absence de `expression()`/`url()`/`@import` ;
- fermeture correcte des balises, imbriquées ou déséquilibrées ;
- `TextWriter` fourni conservé et erreurs d'I/O propagées selon le contrat ;
- aucun `TextWriter.Dispose()` implicite ;
- ordre stable des balises, attributs, propriétés et diagnostics ;
- résultats identiques pour plusieurs implémentations de writer partageant le même modèle ;
- aucune dépendance HTML tierce dans le cœur ;
- compilation nette `net8.0`/`net472` lors de la tranche d'implémentation ;
- tests adversariaux issus du corpus RichTextBox, lorsqu'ils existent.

Le builder ne doit pas remplacer ces assertions par une comparaison de chaîne unique sans cas adversariaux. Il doit vérifier la structure produite par AngleSharp uniquement dans les tests futurs, si cette dépendance est ajoutée, sans utiliser AngleSharp comme validation d'encodage du writer direct.

## Décisions du builder

Le builder pourra décider :

- les noms exacts des types internes du modèle sémantique ;
- la représentation concrète des caractéristiques comme flags ou objet immutable ;
- les noms exacts des méthodes de l'interface interne ;
- l'utilisation de `IEnumerable`, d'une énumération paresseuse ou de nœuds éphémères ;
- l'ordre exact des balises fortes/italique/souligné ;
- l'ordre exact des assertions et des helpers de test ;
- la politique exacte de caractère nul ou de contrôle Unicode restant à encadrer par les diagnostics existants ;
- la matérialisation finale comme `StringBuilder` ou abstraction de `TextWriter` interne ;
- l'inclusion initiale des cellules de tableau si elles restent nécessaires au corpus.

Le builder ne peut pas rouvrir :

- l'obligation de sécurité ;
- l'interdiction de HTML brut ;
- l'interdiction de CSS arbitraire ;
- l'interdiction des schémas URI dangereux ;
- la séparation modèle sémantique/writer ;
- l'interdiction d'une dépendance AngleSharp runtime initiale ;
- l'exposition publique de l'AST RTF ;
- la suppression des diagnostics pour les données omises ;
- le contournement du writer par un adaptateur HTML futur ;
- l'ajout implicite de balises, attributs, styles ou URI hors allowlist.
