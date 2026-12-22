# RichTextBoxCorpus

Outil de développement, Windows uniquement, hors solution et hors paquet publié.

Il instancie un vrai `RichTextBox` (thread STA), fabrique des documents en pilotant `SelectionFont`, `SelectionColor`, `SelectionBullet`, `SelectedText`, `SelectedRtf`…, puis convertit `Rtf` avec la bibliothèque et compare le texte du HTML au texte attendu de chaque cas.
Le contenu est entièrement inventé et les RTF sont générés à l'exécution : aucun fichier RTF n'est versionné.

```bash
dotnet run --project tools/RichTextBoxCorpus -c Release                # corpus complet
dotnet run --project tools/RichTextBoxCorpus -c Release -- --filter puces --out artifacts/corpus
dotnet run --project tools/RichTextBoxCorpus -c Release -- --stress    # ajoute un document de 6 Mio
dotnet run --project tools/RichTextBoxCorpus -c Release -p:UsePublishedPackage=true   # paquet NuGet publié
```

Pour chaque cas : statut (`OK`, `BLANCS` si seuls des blancs diffèrent, `PERTE/ALTERATION`), taille, nombre de diagnostics (occurrences, regroupées par message) et durée.
Le code de sortie est 1 si un texte est perdu ou altéré, ou si une exception de conversion est levée.
`--out` écrit aussi le RTF (avant la conversion, en UTF-8) et le HTML (si la conversion réussit) de chaque cas ; ne pas les versionner.
Après un changement de `-p:UsePublishedPackage`, supprimer `obj` et `bin` de l'outil.
Le récapitulatif final donne aussi le nombre de documents avec au moins un `Warning` ou `Error`, les diagnostics listés et leurs occurrences, et le total par sévérité. Avec `-p:UsePublishedPackage=true` (0.1.0-preview.1), tout est `Warning` et chaque occurrence est listée : c'est la mesure « avant ».
