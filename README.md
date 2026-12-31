# Kram

## TL;DR

A private place for everything you learn: write it down, link it, remember it. Encrypted on your own computer, with an AI that runs there too. So far for Windows.

## Start

Needs the .NET 11 SDK.

```powershell
dotnet run --project src/Kram.Desktop
```

- [Ollama](https://ollama.com) is needed for suggestions and drafted flashcards. Everything else works without it.
- [Hinkelstein](https://github.com/binerdy/hinkelstein) is needed to open Kram with a YubiKey. The recovery code always works.

## Read on

- [What Kram is](CONCEPT.md)
- [How it is built](openspec/project.md)
- [What the first trials showed](NOTES.md)
