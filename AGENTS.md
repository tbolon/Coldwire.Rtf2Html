# Agent guidance

This repository builds a .NET library that converts RTF to an HTML fragment.
Read `README.md` and the documents under `docs/` before changing behavior.

## Build and test

```bash
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test --configuration Release --no-build
```

Tests run with Microsoft.Testing.Platform.

## Repository rules

- Keep the core independent from QuestPDF, HTML-to-PDF engines, WinForms, WPF and `System.Drawing`.
- The library targets `net8.0` and `net472`; verify every public API on both targets.
- Do not commit generated package output. NuGet publishing stays a manually triggered workflow: no publication on push, tag or schedule.
- Preserve visible RTF text and make unsupported data observable through the documented contract.
- Keep public APIs small and avoid exposing the internal RTF model.
- Add focused tests for new behavior and use the smallest targeted command first.
- Follow `.editorconfig` and keep changes surgical.
- Do not commit secrets, local configuration, `bin`, `obj`, test results or package artifacts.
- Markdown documentation is currently written in French.

## Structure

- `src/Coldwire.Rtf2Html/`: library.
- `tests/Coldwire.Rtf2Html.Tests/`: tests.
- `tools/RichTextBoxCorpus/`: outil Windows hors solution et hors paquet, qui essaie la bibliothèque sur du RTF produit par `RichTextBox`.
- `docs/introduction.md`: project history and context.
- `docs/requirements.md`: cross-feature product requirements.
- `docs/architecture.md`: technical direction and known risks.

## Current status

The repository is still in the design phase.
Do not implement a feature until its isolated specification has been approved.
