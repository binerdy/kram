# How Kram is built

What Kram does: [CONCEPT.md](../CONCEPT.md).

## TL;DR

Same technology and same rules as Hinkelstein. Code is written for people to read: general building blocks at the bottom, features on top.

## Technology

- .NET 11 and Avalonia, on desktop and Android, with CommunityToolkit.Mvvm
- xUnit v3 for tests
- AI models run locally on the desktop, never over the internet
- Devices sync directly with each other, without a server: TCP 47475 in the same network, or a Cloudflare tunnel over the internet, both inside an encryption of our own
- Notes are Markdown, encrypted on the disk and decrypted only in memory
- Markdown is read by a small reader of our own, because notes need only a small part of it
- DiffPlex compares two versions of a note. Putting them together is our own code, because its three-way merge loses changes that overlap.
- Chess has small rules and a PGN reader of our own. The .NET libraries we found skip variations and comments, or are no longer maintained. Stockfish knows the rules but reads no PGN and adds about 80 MB per device. `ChessTests` compares the rules with published numbers.
- The phone reads codes with CameraX and ZXing.Net, the computer draws them with QRCoder
- No special work for quantum computers, except for the signature of updates, which comes from Hinkelstein
- Velopack installs and updates Kram on Windows
- llama.cpp runs the AI models, as in Waygate. **Settings** sets it up with one click: Gemma 4 writes and suggests, bge-m3 finds similar notes by meaning. Without them, Kram compares words.
  - Version and files are fixed in `ModelCatalog`, with a fingerprint for each. A newer one comes with a new Kram.
  - Files that Waygate or Ollama already has are shared, not downloaded again.
  - A model runs only while it is needed, and only this computer can reach it.

## Rules taken over

From Hinkelstein: `.editorconfig`, `BannedSymbols.txt`, `stylecop.json`, `external.globalconfig` and the `Directory.*` files, without the parts that only concern Hinkelstein's own projects. Idefix shares the same base. Warnings count as errors.

## Structure

The higher, the more specific. The lower, the more general. A layer uses only what is below it.

```text
  Remembering  Tidying  Exporting  Syncing  Updates   what a person does
  -------------------------------------------
       Notes   Links   Models   Opening           what Kram is made of
  -------------------------------------------
        Chess   Finances   Foundation                knows nothing about Kram
```

- `Kram.Core`: everything without a user interface
- `Kram.App`: pages and texts, the same on every platform
- `Kram.Desktop`, `Kram.Android`: only what one kind of device can do
- A folder is named after a feature, never after a kind of class. No `Services`, `Helpers`, `ViewModels`.

## Syncing

- Two devices compare what they have with what both agreed on last time. What only one changed is taken over, what both changed is put together.
- What cannot be put together waits in `versions` until the person decides. It is synced like a note, so one decision counts everywhere.
- A deletion is remembered for good, together with fingerprints of the deleted text. So a device that was away for long cannot bring it back, and a text nobody has seen is never deleted.
- `SyncTests` lets three devices change, delete and sync in random order until all have the same.

- Both devices must speak the same version of the protocol (`SyncConversation`). It goes up whenever a note can hold something that an older Kram would lose.

## Extras

- `IExtra` is all the rest of Kram knows about an extra: its name, its first page, its part of a note, its kind of flashcard. `BuiltInExtras` is the only place that lists them.
- An extra keeps what it makes as a fenced block in a note or card, in a language of its own. So it is synced, exported and still there when the extra is not. `ExtraText` lists these languages.
- `ExtraDesk` decides once per device and extra: on if the notes already hold something of it, otherwise off.

## Chess

- A game is a `pgn` block in the text of a note. `Pgn.Annotate` changes only the one comment, so everything else stays as the file had it, and two devices can write at different positions.
- `Theory` puts several games together by position, not by order of moves.
- The id of a position is made from the position itself. So its flashcard and all tries on every device share one history, `MoveMemory`. It uses the same `answers` and the same `Schedule` as other cards.
- `ChessPractice` draws replies and positions by chance, weighted by `MoveMemory.NeedFor`.

## Finances

- A `finance` block holds one line per year and account: `2026;Bank;48200.50;UBS`. Two devices can fill in different accounts at the same time. Lines that `Ledger` cannot read stay as they are.
- `Note.Words`, the only text an AI gets, leaves the block out like every `ExtraText`.

## Exporting

- The export has its own header, written by `OpenKnowledge` for version 0.3 of the Open Knowledge Format. How Kram stores a note can therefore change without touching the export.
- What the format has no word for starts with `x-kram-`.

## Updates

- `release.json` on GitHub lists every file of a release with its size and fingerprint. Two signatures cover it: one from a key inside the YubiKey, one that also holds against quantum computers. Kram trusts only the keys in `release-signers.txt`, never GitHub or the network.
- The signatures name their purpose, `kram-release`. So a release of Hinkelstein, signed with the same YubiKey, is refused here.
- Only files on the signed list reach Velopack or Android. Android also checks its own signature.
- A program built from the source has no version and never updates itself.

## Data

Everything lies in `%LOCALAPPDATA%\KramData`, on a phone in the folder of the app that Android never backs up. Set `KRAM_DATA` to another folder to try things without touching real notes.

- `door.json`: the key of all notes, locked once for each way to open Kram
- `notes`, `cards`, `answers`, `versions`, `meanings`: encrypted, with disguised file names. All but `meanings` are shared with linked devices.
- `folded`, `service`, `extras`: what this device alone remembers: folded topics, the AI service, the extras in use. Encrypted as well.
- `devices`: the linked devices, their keys and what was last in common with each, encrypted as well
- `updates`: the last update that was downloaded
- `tools`: cloudflared, if the person agreed to install it
- `%LOCALAPPDATA%\KramModels` (or `KRAM_MODELS`): llama.cpp and the models, apart from the notes so that a backup stays small
- `waiting.json`: how many cards fall due on which day. The only thing about the notes that is readable, because the reminder needs it while Kram is closed.

## Code

- CUPID: composable, does one thing, predictable, idiomatic, named in the language of the domain.
- Names say it. Comments only for a reason the code cannot show, two lines at most.
- One type per file. Tests are sentences: `A_known_card_comes_back_later`.
- Renames with `git mv` in a commit of their own.

## Commands

- `tools/check.sh`: builds everything and runs the tests. Pictures of every page land in `.artifacts/screenshots`.
- `tools/build.sh src/Kram.Android/Kram.Android.csproj`: builds the Android app
- `dotnet run --project src/Kram.Desktop`: starts Kram
