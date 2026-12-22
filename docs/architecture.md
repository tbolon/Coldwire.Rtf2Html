# Architecture

## Pipeline retenu

Le projet extrait puis durcit le pipeline RtfPipe internalisé dans `QuestPDFExtensions`.

```text
Source RTF
  -> lecteur conscient des octets
  -> tokens RTF
  -> modèle intermédiaire
  -> éléments sémantiques
  -> writer HTML contraint
  -> fragment HTML + diagnostics
```

Le pipeline reste interne tant que les types intermédiaires n'ont pas de valeur de contrat public.

## Composants

### Source

Lire une chaîne ou un flux binaire, suivre l'encodage et la position, respecter la cancellation et la propriété des ressources définies par l'API.

### Lexer et parseur RTF

Reconnaître les groupes, control words, symbols, texte, hexadécimal, payloads `\binN`, changements de code page et contexte Unicode.

Construire le modèle intermédiaire en un seul passage.

En mode best-effort, récupérer après une anomalie locale lorsqu'une suite de texte reste identifiable ; les anomalies globales lèvent l'exception prévue par le contrat.

### Modèle intermédiaire

Représenter les runs, styles, paragraphes, listes, tableaux, champs, liens, images et objets sans exposer cet AST comme API publique.

### Construction sémantique

Transformer le modèle RTF en éléments HTML, privilégier les résultats visibles des champs et préparer les appels de handlers pour les données externes.

### Writer HTML

Émettre uniquement les éléments, attributs, styles et URI autorisés, puis encoder chaque valeur dans son contexte.

Le writer est le point final de contrôle de sécurité.

Il ne dépend pas d'AngleSharp pour assurer l'encodage ou la validation.

### Diagnostics

Collecter les diagnostics produits par les étapes précédentes dans un ordre stable, avec une position source comparable et des codes indépendants des exceptions.

Les mises en forme ignorées (texte conservé) sont classées `Info` / `IgnoredFormatting` puis regroupées par construction à la fin de la conversion ; les pertes ne sont ni reclassées ni regroupées.

## Génération HTML

Un writer contraint évite de construire un DOM complet pour produire les nœuds déjà connus.

AngleSharp pourra être utilisé dans les tests pour analyser le fragment dans son contexte d'insertion.

Un adaptateur optionnel pourra plus tard nettoyer de l'HTML encapsulé sans contourner la validation finale du writer.

## Défis connus du moteur de départ

1. Le chemin d'HTML encapsulé utilise actuellement `WriteRaw`.
2. Certaines opérations supposent des groupes ou des piles équilibrés.
3. Certains nombres RTF sont convertis sans borne explicite.
4. La conversion normale peut analyser deux fois la même source.
5. Le lecteur binaire doit être vérifié aux frontières multioctets et aux changements d'encodage.
6. La propriété des streams, readers et writers n'est pas uniforme.
7. Les collections et callbacks des settings sont mutables.
8. WMF/EMF peut lever une exception sur certaines plateformes.
9. Aucun corpus dédié au contrôle WinForms `RichTextBox` n'est encore validé.

## Provenance

Le sous-module RtfPipe précédemment internalisé dans `QuestPDFExtensions` pointait vers `tbolon/RtfPipe` au commit `ab760a31af9b735caf5502597f6b6aca61384d25`.

Cette information est conservée comme piste de traçabilité ; elle ne vaut pas validation complète de provenance.

Cette piste est vérifiée en partie dans [docs/provenance/rtfpipe-inventory.md](provenance/rtfpipe-inventory.md), [docs/provenance/local-modifications.md](provenance/local-modifications.md) et [docs/provenance/third-party-notices.md](provenance/third-party-notices.md). Toute extraction ultérieure reste soumise à une comparaison exacte avec la révision réellement copiée.

## Compatibilité

La façade publique est validée par des projets consommateurs ciblant `net8.0` et `net472`.

Les API récentes utilisées publiquement doivent disposer d'un shim compatible ou rester internes.

## Spécifications isolées prévues

1. provenance et extraction autorisée ;
2. lecture, encodage et erreurs globales ;
3. diagnostics et récupération textuelle ;
4. sécurité du writer HTML ;
5. éléments sémantiques ;
6. images et objets ;
7. champs ;
8. corpus RichTextBox/RichEdit ;
9. API publique et packaging.
