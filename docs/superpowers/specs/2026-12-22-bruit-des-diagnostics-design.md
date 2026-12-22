# Conception — réduire le bruit des diagnostics

**Statut :** approuvé le 2026-12-22, avec une modification : `Info = 0`, `Warning = 1`, `Error = 2`
**Dépendances :** diagnostics et récupération, éléments sémantiques, paquet `0.1.0-preview.1`, corpus RichTextBox

## Intent et pourquoi

Le corpus `tools/RichTextBoxCorpus` convertit 54 documents produits par un vrai `RichTextBox` : 47 ont des diagnostics.
Sur 3010 diagnostics, 2799 viennent de `\cf` (couleur de texte) ; viennent ensuite `\pntext`, `\li`/`\fi`, `\strike`, `\qc`, les champs de liens et les tableaux.
Aucun texte n'est perdu : ce sont presque tous des mises en forme ignorées.

Le signal est noyé. Le client convertit à la volée, de façon tolérante, et ne peut pas distinguer « un document ordinaire dont la couleur est ignorée » d'un « document dont une image ou un payload binaire est omis ».
Un document ordinaire doit donner peu ou pas de diagnostics.

## Constat dans le code

- Tout control word absent de `KnownControlWords` et de `SilentControlWords` produit `Warning` / `UnsupportedConstruction` / `ControlWord`, un diagnostic par occurrence (`RtfTokenHandlers.cs`).
- Un même code `UnsupportedConstruction` couvre aussi des pertes réelles : image `\pict`, payload `\bin`, valeur numérique trop grande.
- `RtfDiagnosticSeverity` ne contient que `Warning` et `Error` ; le client ne peut filtrer que par code ou par texte du message (non contractuel).
- `docs/requirements.md` dit déjà « une mise en page sans effet sur le texte est ignorée sans diagnostic » (l. 22) et « chaque construction non prise en charge produit un diagnostic » (l. 32). Les deux phrases se contredisent pour `\cf` ; cette spécification tranche.
- La spécification des éléments sémantiques a laissé l'agrégation en question ouverte.

## Contraintes

- `0.1.0-preview.1` est publié : `RtfDiagnosticSeverity`, `RtfDiagnosticCode`, `RtfDiagnosticConstruction` et `RtfDiagnostic` sont de l'API publique.
- Le texte visible n'est jamais perdu ; les diagnostics restent informatifs.
- Une perte de données (image, binaire, texte remplacé) doit rester visible.
- API petite, `net8.0` et `net472`, pas d'exposition du modèle interne.

## Options examinées

### A. Silence sur `\cf0` et la couleur par défaut

Ne rien émettre pour `\cf0` (ou `\cfN` désignant la couleur par défaut de la table).

- Pour : aucun changement d'API.
- Contre : traite un seul mot. `RichTextBox` écrit `\cf1`, `\cf2`… dès qu'une couleur est utilisée ; `\pntext`, `\qc`, `\strike`… restent. La part réellement couverte est à mesurer, elle sera partielle.
- Seule, insuffisante ; utile comme cas particulier d'une autre option.

### B. Regroupement : un diagnostic par construction et par document, avec un compteur

Fusionner les occurrences d'un même control word en un diagnostic, positionné sur la première occurrence, avec un nombre d'occurrences.

- Pour : réduit le volume (3010 → quelques dizaines) sans rien perdre d'informatif.
- Contre : ajoute une propriété publique (`Occurrences`) ; la liste n'est plus « un diagnostic par occurrence » ; l'ordre de lecture devient l'ordre de première occurrence. Ne règle pas le tri : un `\cf` reste un `Warning`.
- Reprend la question laissée ouverte par la spécification des éléments sémantiques.

### C. Niveau `Info` séparé de `Warning`

Ajouter `RtfDiagnosticSeverity.Info` pour « mise en forme ignorée, texte intact ».

- Pour : le client filtre sur `Severity >= Warning` et obtient zéro bruit pour un document ordinaire.
- Contre : nouvelle valeur d'énumération (voir compatibilité) ; le niveau dit l'importance mais pas la nature ; ne réduit pas le volume.

### D. Catégories de mise en forme ignorée

Ajouter un code stable `RtfDiagnosticCode.IgnoredFormatting` pour les constructions de mise en forme ou de structure dont le texte est conservé (couleur, retrait, barré, alignement, numéros de liste, liens, tableaux), en gardant `UnsupportedConstruction` pour les vraies pertes (image, binaire, valeur invalide).

- Pour : sépare par la nature ; filtrage stable sans lire le message ; garde un contrat clair pour un futur mode strict.
- Contre : nouvelle valeur d'énumération ; ne réduit pas le volume ; deux codes à documenter. Un sous-détail par catégorie (couleur, retrait…) multiplierait les valeurs : écarté, le nom du control word reste dans le message.

### E. Option de filtrage côté appelant

`RtfConverter.ToHtml(string, RtfConversionOptions)` avec un seuil ou une liste de codes à ignorer.

- Pour : le client décide.
- Contre : nouveau type et nouvelle surcharge publics, alors que le filtre est déjà faisable par LINQ sur `Code` ou `Severity` ; le bruit reste produit puis jeté ; un défaut raisonnable reste de toute façon à choisir. Prématuré : à rouvrir avec le mode strict.

## Comparaison

| Option | Bruit retiré | Nouvelle API publique | Risque de compatibilité | Effort |
| --- | --- | --- | --- | --- |
| A. `\cf0` silencieux | partiel | aucune | aucun | faible |
| B. Regroupement | volume | propriété `Occurrences` | sémantique de la liste | moyen |
| C. `Info` | tri par sévérité | valeur d'énumération | `switch` exhaustifs | faible |
| D. `IgnoredFormatting` | tri par nature | valeur d'énumération | `switch` exhaustifs | faible |
| E. Options côté appelant | à la demande | type + surcharge | faible | moyen |

## Recommandation : D, puis C, puis B

D + C ensemble, B ensuite, A en cas particulier ; E reportée.

1. **Classer (D + C).** Les control words de mise en forme dont le texte est conservé produisent `Info` / `IgnoredFormatting` / `ControlWord`. Les champs de liens et les tableaux, dont le texte reste visible mais la structure est ignorée, y sont rangés aussi. `\pict`, `\bin`, valeurs invalides et toutes les dégradations de texte gardent leur sévérité et leur code.
   Un document ordinaire ne produit alors aucun `Warning` ni `Error`, et le client écarte le reste avec un seul test sur `Severity`.
2. **Silence ciblé (A).** `\cf0`, les remises à zéro (`\plain`, `\pard`) restent sans diagnostic, comme les tables de métadonnées : revenir à l'état par défaut ne perd rien.
3. **Regrouper (B).** Un diagnostic `Info` par control word et par document, avec un compteur, positionné sur la première occurrence. Les `Warning` et `Error` restent unitaires : chacun correspond à un endroit précis du texte.

Pourquoi cet ordre : D + C règlent le tri sans toucher au modèle d'un diagnostic ; B supprime le volume, mais change la forme de la liste et se justifie seulement pour `Info`. L'étape 3 peut être livrée dans un second temps si la décision 3 ci-dessous est refusée.

## Impact sur l'API publique (`0.1.0-preview.1`)

- **Aucun type, membre ou signature retiré.** `RtfConverter.ToHtml` et `RtfConversionResult` ne changent pas.
- `RtfDiagnosticSeverity` : ajouter `Info` et renuméroter explicitement `Info = 0`, `Warning = 1`, `Error = 2`. L'ordre numérique suit la gravité et `Severity >= Warning` fonctionne. La renumérotation change les valeurs numériques de `Warning` et `Error` : acceptable car `0.1.0-preview.1` n'est utilisé par personne ; les valeurs sont figées par un test.
- `RtfDiagnosticCode` : ajouter `IgnoredFormatting` en dernier, sans renumérotation.
- `RtfDiagnostic` : ajouter `int Occurrences { get; }` (1 pour un diagnostic unitaire).
- Compatibilité source : un `switch` exhaustif sur ces énumérations côté client reçoit un cas non traité ; la renumérotation de `Warning` et `Error` rompt la compatibilité binaire avec `0.1.0-preview.1` (les clients doivent être recompilés). Le paquet n'est qu'en prerelease et l'API y est déclarée instable : cela justifie `0.1.0-preview.2`, sans changement de version majeure.
- Compatibilité de comportement : un client qui comptait ou affichait tous les diagnostics en verra beaucoup moins et d'un autre niveau. À signaler dans les notes de version.
- Le mode strict interne (`strictCodes` par code) n'est pas public. Rendre un code strict fatal ne doit pas viser `IgnoredFormatting` par défaut ; décision reportée avec le mode strict.
- `net8.0` et `net472` : vérifier les deux cibles, la validation de compatibilité d'API de l'empaquetage couvre l'ajout.

## Règles

- Un diagnostic de mise en forme ignorée ne signifie jamais une perte de texte ; une perte de texte ne l'utilise jamais.
- Les messages restent non contractuels ; le code et la sévérité sont le contrat de filtrage.
- Le critère de classement est : « le texte visible est-il identique avec et sans cette construction ? » Oui : mise en forme ignorée. Non : perte.
- La liste des control words concernés est interne ; un control word inconnu non classé garde `Warning` / `UnsupportedConstruction`, pour que l'inconnu reste observable.
- `docs/requirements.md` : remplacer la phrase de la ligne 22 par la règle ci-dessus (les mises en forme ignorées sont signalées en `Info`, ou en silence pour l'état par défaut), pour lever la contradiction avec la ligne 32.

## Tests

- **Unitaires** : `\cf1`, `\cf0`, `\strike`, `\qc`, `\li`/`\fi`, `\pntext` donnent `Info`/`IgnoredFormatting` (ou rien pour `\cf0`) et conservent le texte ; `\pict`, `\bin`, un control word inconnu et une dégradation Unicode gardent leur sévérité et leur code.
- **Regroupement** (si approuvé) : N occurrences d'un même mot → un diagnostic, `Occurrences == N`, `SourceOffset` de la première ; `Warning`/`Error` jamais regroupés ; ordre stable.
- **API publique** : `PublicApiTests` (types exportés inchangés) ; test des valeurs numériques figées des énumérations ; `net8.0` et `net472`.
- **Corpus RichTextBox** : l'outil affiche en plus le nombre de documents avec au moins un `Warning` ou `Error`, et le compteur d'`Info`.
  Seuils visés, à confirmer à l'approbation : 0 `Error` et 0 `Warning` sur les documents ordinaires du corpus (texte, styles de base, listes, retraits, couleurs, liens, tableaux) ; `Warning` autorisés seulement pour les cas qui perdent des données (images, objets) ; le statut `PERTE/ALTERATION` reste le critère d'échec.
  Le corpus n'est pas dans la solution et ne tourne pas en CI : le résultat avant/après est collé dans la PR d'implémentation.

## Documentation

- README et `PACKAGE.md` : expliquer `Info` et le filtrage, avec un exemple `Where(d => d.Severity >= RtfDiagnosticSeverity.Warning)` ; mettre à jour la phrase « une anomalie locale garde le texte et produit un diagnostic ».
- Commentaires XML des trois énumérations et de `Occurrences`.
- `docs/requirements.md` (section Diagnostics et l. 22) et `docs/architecture.md` (section Diagnostics) : catégories, niveaux, regroupement.
- `tools/RichTextBoxCorpus/README.md` : nouvelles colonnes.

## Non-objectifs

Options d'appel, mode strict public, traduction des messages, sérialisation, prise en charge réelle de la couleur, des retraits ou des tableaux (spécifications séparées).

## Décisions

Les huit décisions sont approuvées le 2026-12-22, avec une seule modification : numérotation `Info = 0`, `Warning = 1`, `Error = 2` (au lieu de `Info = 2`), pour que l'ordre numérique suive la gravité.

| # | Décision | État |
| --- | --- | --- |
| 1 | D + C, puis B ; A en cas particulier ; E reportée | approuvée |
| 2 | `Severity.Info` et `Code.IgnoredFormatting`, version `0.1.0-preview.2` | approuvée, `Info = 0`, `Warning = 1`, `Error = 2` |
| 3 | Regroupement des `Info` avec `Occurrences` | approuvée |
| 4 | Silence pour `\cf0` et les remises à zéro | approuvée |
| 5 | Champs de liens et tableaux en `Info` | approuvée |
| 6 | Control word inconnu non classé : `Warning` | approuvée |
| 7 | Remplacer la phrase de `docs/requirements.md` l. 22 | approuvée |
| 8 | Seuils du corpus : 0 `Warning`/`Error` sur les documents ordinaires | approuvée |

## Réalisation

- Les remises à zéro silencieuses sont tout control word classé de valeur 0 (`\cf0`, `\li0`, `\strike0`…), plus `\plain` et `\pard`.
- `\pn` (descripteur de puce) produit un seul `Info` et rend silencieux son contenu ; le texte de repli `\pntext` reste signalé.
- Les tables d'en-tête `\listtable`, `\listoverridetable` et `\mmathPr` sont des métadonnées, ignorées sans diagnostic. Les propriétés d'un `\pict` ne produisent rien de plus que le `Warning` de l'image.
- `\footnote` et `\chftn` ne sont pas classés : ils restent `Warning`, la note déplace du texte.
- Le regroupement se fait en fin de conversion, par code, construction et message (donc par control word).
