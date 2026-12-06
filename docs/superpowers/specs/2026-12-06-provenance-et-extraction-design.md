# Spécification — Provenance et extraction autorisée du moteur RTF

**Statut :** approuvé le 2026-12-06
**Dépendance :** POC d'extraction limitée approuvé le 2026-12-06

## Intent

Transformer le POC interne RTF existant en une extraction autorisée, traçable et juridiquement documentée du moteur RtfPipe, en conservant uniquement les composants nécessaires au futur convertisseur RTF vers HTML.

Cette tranche ne vise pas encore une API publique complète, un writer HTML final ou le support de toutes les constructions RTF. Elle doit établir une base de code dont l'origine, les modifications et les droits d'utilisation peuvent être vérifiés.

## Approches examinées

### 1. Extraction interne de RtfPipe — recommandée

Copier puis durcir les composants nécessaires depuis le moteur RtfPipe connu, avec attribution des fichiers tiers, inventaire des modifications locales et séparation des dépendances historiques.

**Avantages :**

- réduit le risque de régression par rapport au comportement déjà utilisé par `QuestPDFExtensions.Rtf` ;
- réutilise l'analyse des encodages, groupes, control words et structures déjà validée ;
- permet une comparaison directe avec le POC et les fixtures historiques ;
- préserve le rythme d'implémentation prévu par les spécifications ultérieures.

**Inconvénients :**

- exige une vérification complète de provenance ;
- peut inclure du code dont l'origine ou les modifications locales sont difficiles à retracer ;
- implique de retirer ou isoler des parties liées à l'ancien écosystème.

### 2. Extraction Git directe

Construire un sous-projet uniquement à partir du commit RtfPipe connu ou d'une capture vérifiée du dépôt amont.

**Avantages :**

- la provenance initiale est directement comparable à une révision Git ;
- les licences du dépôt peuvent être copiées telles quelles.

**Inconvénients :**

- importe des composants inutiles ;
- rend plus difficile la séparation des modifications locales déjà présentes dans `QuestPDFExtensions.Rtf` ;
- ne garantit pas que tous les fichiers soient couverts par la même licence.

### 3. Réimplémentation propriétaire

Conserver le POC comme base et réécrire progressivement un moteur RTF indépendant.

**Avantages :**

- réduit les obligations liées à une extraction tierce ;
- donne une maîtrise totale du modèle interne.

**Inconvénients :**

- augmente fortement le risque d'omission de détails RTF ;
- demande plus de travail avant de disposer d'une compatibilité comparable ;
- duplique des décisions déjà étudiées dans RtfPipe.

**Décision :** option 1. Les modifications locales déjà présentes doivent être identifiées fichier par fichier ; une provenance connue ne bloque pas l'extraction tant que les notices nécessaires peuvent être régularisées avant publication.

## Objectifs

- confirmer la révision amont de RtfPipe ou documenter précisément l'impossibilité de la confirmer ;
- vérifier les licences applicables et les notices présentes dans les fichiers ou révisions importés ;
- établir un inventaire des fichiers RtfPipe réellement réutilisables ;
- distinguer le code amont, les modifications locales historiques et les adaptations nouvelles ;
- extraire uniquement les composants nécessaires à la lecture, au parsing, au modèle interne et aux futurs diagnostics ;
- rendre toute dépendance historique externe visible et retirée du cœur ;
- conserver une voie de comparaison avec les fixtures du POC ;
- préparer la publication ultérieure des fichiers d'attribution requis.

## Non-objectifs

Cette spécification ne comprend pas :

- l'implémentation finale de l'API publique ;
- le writer HTML sécurisé ;
- les handlers d'images et d'objets ;
- les champs RTF complets ;
- les tableaux complets ;
- les éléments HTML sémantiques ;
- le mode strict ;
- le packaging NuGet ;
- la prise en charge complète de WinForms ou RichEdit ;
- toute modification du comportement non liée à l'extraction autorisée.

## Contexte actuel

Le dépôt contient déjà un POC interne capable de :

- lire `string`, `TextReader` et `Stream` ;
- reconnaître les groupes, control words, symboles, texte et payloads binaires ;
- construire une arborescence minimale ;
- extraire du texte visible pour les fixtures prioritaires ;
- conserver les diagnostics locaux et les exceptions de limites internes ;
- compiler pour `net8.0` et `net472`.

Ce POC est uniquement une base de conception. Il ne vaut pas validation de provenance ni autorisation de port intégral.

## Provenance attendue

### Révision de référence

L'architecture conserve déjà comme piste la révision RtfPipe précédemment internalisée :

```text
tbolon/RtfPipe
ab760a31af9b735caf5502597f6b6aca61384d25
```

Cette révision doit être vérifiée comme référence historique, sans être considérée comme une validation automatique. L'audit doit identifier :

- le dépôt amont correspondant ;
- la révision exacte ;
- le versionnement ou tag associé, lorsqu'il existe ;
- le contenu des licences à cette révision ;
- les éventuels fichiers dont la licence diffère ;
- les auteurs ou notices déjà présents.

### Historique local

Toute modification locale connue dans `QuestPDFExtensions.Rtf` doit être cartographiée :

- ajout ;
- suppression ;
- adaptation ;
- réécriture ;
- correction spécifique ;
- dépendance introduite.

Une modification locale sans origine vérifiable doit être traitée comme un ajout nouveau, sans prétendre qu'elle provient automatiquement de RtfPipe.

## Inventaire de l'extraction

### Composants candidats

Les composants peuvent être étudiés dans l'unique but d'en extraire :

- la lecture de source et les frontières d'encodage ;
- les control words, symbols, hexadécimaux et payloads `\binN` ;
- le traitement des groupes ;
- les pages de code et Unicode ;
- le modèle interne de document, styles ou éléments ;
- les routines de récupération ;
- les utilitaires utilisés directement par ces composants.

### Composants exclus

Les éléments suivants doivent être retirés de l'extraction dès qu'ils sont identifiés :

- références à QuestPDF ;
- références à `QuestPDFExtensions.Html` ;
- références à WinForms, WPF ou `System.Drawing` ;
- renderers PDF ;
- dépendances HTML tierces utilisées uniquement pour la sortie historique ;
- options, callbacks ou collections propres à l'ancien adaptateur ;
- types publics qui exposeraient le modèle RTF historique.

### Frontière du cœur

Le cœur extrait doit dépendre au plus :

- des APIs BCL nécessaires ;
- des composants internes du dépôt ;
- des licences tierces dont les notices sont conservées.

Il ne doit pas dépendre de bibliothèques de rendu ou d'une plateforme graphique.

## Gouvernance juridique

La règle retenue est :

- une provenance connue autorise l'étude et l'extraction ;
- les licences et notices doivent être vérifiées avant toute publication ;
- les mentions légales manquantes peuvent être régularisées ;
- une pièce dont la provenance reste incertaine doit être exclue plutôt que copiée sur supposition ;
- une licence incompatible ou non confirmée fait échouer la validation de cette tranche.

La régularisation peut prendre l'une des formes suivantes :

- conservation intégrale de la licence amont ;
- ajout d'une notice de copyright ;
- attribution dans `NOTICE` ou le fichier d'attribution prévu ;
- transformation en nouveau code lorsque le maintien du texte source n'est pas autorisé ou n'est pas nécessaire ;
- exclusion explicite du bloc concerné.

Aucun fichier de licence, attribution ou notice ne doit être ajouté avant que son contenu ne soit vérifié contre les sources réelles utilisées.

## Procédure d'extraction

1. Vérifier la révision amont, ses tags, ses licences et ses fichiers.
2. Comparer cette révision au code précédemment internalisé dans `QuestPDFExtensions.Rtf`.
3. Produire un inventaire binaire/texte des fichiers candidats.
4. Classifier chaque fichier comme :
   - provenance RtfPipe confirmée ;
   - modification locale confirmée ;
   - adaptation nouvelle ;
   - provenance incertaine ;
   - dépendance externe exclue.
5. Extraire seulement les chemins nécessaires au POC et aux prochaines spécifications isolées.
6. Conserver les modifications légales ou attributionnelles dans des fichiers dédiés.
7. Comparer les résultats aux fixtures du POC avant toute suppression de code historique.
8. Documenter les écarts observés au lieu de les masquer.

## Format minimal de l'inventaire

Chaque élément ou groupe de fichiers doit disposer au minimum des champs suivants :

- chemin source ;
- révision ou identifiant historique ;
- dépôt ou archive d'origine ;
- licence applicable ;
- auteur ou titulaire du copyright identifié ;
- type : copie, modification locale ou réécriture ;
- décision d'extraction : conserver, adapter, remplacer ou exclure ;
- empreinte ou identifiant permettant de retrouver le contenu vérifié.

Les champs peuvent être regroupés dans un document de provenance ou dans des métadonnées versionnées. Ils ne doivent pas être remplacés par des notes informelles hors du dépôt.

## Sortie attendue de la tranche

La tranche doit produire au minimum :

- un inventaire de provenance vérifiable ;
- une matrice licence/fichier ou source ;
- une liste des composants exclus ;
- des adaptations nouvelles clairement identifiées ;
- les notices ou attributions requises ;
- une séparation démontrée du cœur RTF par rapport aux moteurs externes ;
- une comparaison des fixtures qui prouve que l'extraction n'altère pas les comportements du POC.

Cette tranche ne doit pas produire ni publier de nouvelle API publique.

## Contraintes techniques

- C# 12 ;
- `net8.0` et `net472` ;
- aucun port réel avant vérification de la provenance ;
- aucun type interne extrait exposé en API publique ;
- aucun type du cœur dépendant de QuestPDF, HTML-to-PDF, WinForms, WPF ou `System.Drawing` ;
- aucun HTML brut ajouté dans le cœur ;
- aucun package de publication ou automatisation de release ;
- aucun fichier binaire, dossier `bin`, dossier `obj`, résultat de test ou artefact local suivi.

## Compatibilité avec le POC

L'extraction doit conserver les garanties déjà approuvées :

- `Stream` reste l'entrée complète recommandée pour les données binaires ;
- `TextReader` représente du texte déjà décodé ;
- les flux fournis restent ouverts ;
- les pages de code, Unicode et `\binN` restent testés ;
- les anomalies locales restent observables ;
- les dépassements restent des exceptions typées ;
- les offsets restent temporaires jusqu'à une spécification publique.

Toute différence entre l'ancien moteur, le POC et l'extraction doit être accompagnée d'un diagnostic ou d'un cas de test explicite.

### Baseline d'équivalence

La comparaison minimale doit couvrir les cinq fixtures approuvées par la spécification du POC :

- `{\rtf1\ansi Bonjour}` : `Bonjour` ;
- `{\rtf1\ansi\ansicpg1252 caf\'e9}` : `café` ;
- `{\rtf1\ansi\uc1\u945?}` : caractère Unicode correspondant à `945` ;
- `{\rtf1\ansi{\fonttbl{\f0 Arial;}}Texte}` : `Texte` ;
- `{\rtf1\ansi{\*\unknown\bin8 ABCDEFGH}Fin}` : `Fin`.

Pour chaque fixture, l'extraction doit conserver le texte visible attendu, les encodages utilisés, les octets binaires consommés, les diagnostics locaux et le comportement de récupération. Les écarts supplémentaires doivent être documentés sans modifier silencieusement la baseline.

## Validation

La tranche est acceptée lorsque :

1. la révision ou la source historique est identifiée et documentée, ou le code concerné est exclu après échec vérifiable de traçabilité ;
2. chaque fichier extrait possède une provenance connue ;
3. les notices nécessaires sont présentes ou une exclusion documentée est appliquée ;
4. les modifications locales sont distinguées du code amont ;
5. les dépendances externes et les renderers sont absents du cœur ;
6. les fichiers ajoutés ne sont pas des copies dont la licence reste inconnue ;
7. les fixtures du POC passent après extraction ;
8. `net8.0` et `net472` compilent sans aucun avertissement nouveau par rapport à la baseline actuelle ;
9. les tests passent sous Microsoft.Testing.Platform ;
10. aucun fichier binaire, généré ou artefact local n'est ajouté.

## Questions résolues

- **Approche retenue :** extraction interne de RtfPipe.
- **Règle juridique :** une provenance connue est acceptable si les licences et notices peuvent être régularisées avant publication.
- **Périmètre :** provenance, inventaire, séparation et attribution ; pas de port HTML complet ni d'API publique.
- **Comparaison :** les fixtures du POC servent de référence.
- **Décision sur l'incertitude :** exclure plutôt que supposer.

## Éléments reportés

- noms de fichiers finaux de l'inventaire de provenance ;
- format exact du fichier `NOTICE` ou des attributions ;
- liste exhaustive des modifications locales ;
- quantité exacte de code RtfPipe à conserver ;
- API publique résultant de l'extraction ;
- stratégie finale de publication du package.
