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
- Putting two versions of a note together: DiffPlex is the first candidate (open source, Apache 2.0, compares both versions with the last common one)
- No special work for quantum computers
- Still open: which AI models and what runs them (Ollama or llama.cpp)

## Rules taken over

From Hinkelstein: `.editorconfig`, `BannedSymbols.txt`, `stylecop.json`, `external.globalconfig` and the `Directory.*` files, without the parts that only concern Hinkelstein's own projects. Idefix shares the same base. Warnings count as errors.

## Structure

The higher, the more specific. The lower, the more general. A layer uses only what is below it.

```text
      Remembering   Creating        what a person does
         Linking   Tidying
      ------------------------
         Notes   Links   AI         what Kram is made of
      ------------------------
             Foundation             knows nothing about Kram
```

- `Kram.Core`: everything without a user interface
- `Kram.App`: pages and texts, the same on every platform
- `Kram.Desktop`, `Kram.Android`: only what that platform can do
- A folder is named after a feature, never after a kind of class. No `Services`, `Helpers`, `ViewModels`.

## Code

- CUPID: composable, does one thing, predictable, idiomatic, named in the language of the domain.
- Names say it. Comments only for a reason the code cannot show, two lines at most.
- One type per file. Tests are sentences: `A_known_card_comes_back_later`.
- Renames with `git mv` in a commit of their own.
