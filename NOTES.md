# Kram: where we start

Kram is an app for taking notes, linking ideas and learning. Desktop and Android first, maybe Mac and iPhone later. What it does: [CONCEPT.md](CONCEPT.md).

## Settled

- Kram is its own app with its own repository. It is not part of Hinkelstein.
- It opens with Hinkelstein: PIN and touch of the YubiKey, then Kram gets a key of its own and decrypts the notes. It never sees the vault.

## What the trial showed (2026-12-31)

Tried on an Android emulator with a simulated YubiKey, not yet on a real phone.

- Kram asks through Android's Credential Manager for a passkey with the WebAuthn extension **PRF**. The answer contains a secret that is the same every time. Kram derives its encryption key from it.
- After a complete restart, the same key came back and the encrypted note opened.
- An app signed with another key got no key, even though it named the same site.
- No website is needed with Hinkelstein. Other password managers may want one.

`sample/MainActivity.cs` is the whole test app: create, encrypt, unlock. It is a trial, not a base to build on.

## Watch out

- **Hinkelstein needs a release with PRF.** Version 2026-12-31.12 does not have it. The change is commit `a2e4229`, not pushed on 2026-12-31.
- **Android 14 or newer** is needed.
- **Hinkelstein knows Kram by its signing certificate.** If Kram gets signed with another key, it no longer gets its key. So choose the final signing key before real notes are in it. A debug build counts as another app.
- **Deleting the passkey in Hinkelstein locks the notes for good**, so Kram needs its own recovery code from the start.

## Still open

- Desktop: the direct connection that Hinkelstein's `hink` uses could work. Not tried.
- iPhone: once Hinkelstein runs there.
