# How Kram is built

What Kram does: [CONCEPT.md](../CONCEPT.md).

## TL;DR

Same technology and same rules as Hinkelstein. Code is written for people to read: general building blocks at the bottom, features on top.

## Technology

- .NET 11 and Avalonia, on desktop and Android, with CommunityToolkit.Mvvm
- xUnit v3 for tests
- AI models run locally on the desktop, never over the internet
- Devices sync directly with each other, without a server
- Notes are Markdown, encrypted on the disk and decrypted only in memory
- Markdown is read by a small reader of our own, because notes need only a small part of it
- Later, with syncing: putting two versions of a note together: DiffPlex is the first candidate (open source, Apache 2.0, compares both versions with the last common one)
- No special work for quantum computers
- Ollama runs the AI models. Kram talks to it only on this computer and leaves out its cloud models. One model writes and suggests, another one finds similar notes by meaning. Without the second, Kram compares words.

## Rules taken over

From Hinkelstein: `.editorconfig`, `BannedSymbols.txt`, `stylecop.json`, `external.globalconfig` and the `Directory.*` files, without the parts that only concern Hinkelstein's own projects. Idefix shares the same base. Warnings count as errors.

## Structure

The higher, the more specific. The lower, the more general. A layer uses only what is below it.

```text
      Remembering   Tidying   Exporting     what a person does
      ---------------------------------
      Notes   Links   Models   Opening      what Kram is made of
      ---------------------------------
                 Foundation                 knows nothing about Kram
```

- `Kram.Core`: everything without a user interface
- `Kram.App`: pages and texts, the same on every platform
- `Kram.Desktop`: only what a desktop can do. `Kram.Android` follows.
- A folder is named after a feature, never after a kind of class. No `Services`, `Helpers`, `ViewModels`.

## Data

Everything lies in `%LOCALAPPDATA%\KramData`. Set `KRAM_DATA` to another folder to try things without touching real notes.

- `door.json`: the key of all notes, locked once for each way to open Kram
- `notes`, `cards`, `answers`, `meanings`: encrypted, with disguised file names
- `waiting.json`: how many cards fall due on which day. The only thing about the notes that is readable, because the reminder needs it while Kram is closed.

## Code

- CUPID: composable, does one thing, predictable, idiomatic, named in the language of the domain.
- Names say it. Comments only for a reason the code cannot show, two lines at most.
- One type per file. Tests are sentences: `A_known_card_comes_back_later`.
- Renames with `git mv` in a commit of their own.

## Commands

- `tools/check.sh`: builds everything and runs the tests. Pictures of every page land in `.artifacts/screenshots`.
- `dotnet run --project src/Kram.Desktop`: starts Kram
