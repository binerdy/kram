# Kram

## TL;DR

A private place for everything you learn: write it down, link it, remember it. Encrypted on your own computer, with an AI that runs there too. So far for Windows.

## Start

Needs the .NET 11 SDK.

```powershell
dotnet run --project src/Kram.Desktop
```

- The AI for suggestions and flashcards is set up in **Settings**. It downloads [llama.cpp](https://github.com/ggml-org/llama.cpp) and two models. Everything else works without it.
- [Hinkelstein](https://github.com/binerdy/hinkelstein) is needed to open Kram with a YubiKey. The recovery code always works, and with the YubiKey you can make a new one in **Settings**.

## Read on

- [What Kram is](CONCEPT.md)
- [How it is built](openspec/project.md)
- [What the first trials showed](NOTES.md)
