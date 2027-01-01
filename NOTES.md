# Kram: where we start

Kram is an app for taking notes, linking ideas and learning. Desktop and Android first, maybe Mac and iPhone later. What it does: [CONCEPT.md](CONCEPT.md).

## Settled

- Kram is its own app with its own repository. It is not part of Hinkelstein.
- It opens with Hinkelstein: PIN and touch of the YubiKey, then Kram gets a key of its own and decrypts the notes. It never sees the vault.

## What the trial showed (2026-12-31)

### Android

Tried on an emulator with a simulated YubiKey, not yet on a real phone.

- Kram asks through Android's Credential Manager for a passkey with the WebAuthn extension **PRF**. The answer contains a secret that is the same every time. Kram derives its encryption key from it.
- After a complete restart, the same key came back and the encrypted note opened.
- An app signed with another key got no key, even though it named the same site.
- No website is needed with Hinkelstein. Other password managers may want one.

`sample/MainActivity.cs` is the whole test app: create, encrypt, unlock. It is a trial, not a base to build on.

### Desktop

Tried with Hinkelstein's own code from commit `a2e4229` and a simulated YubiKey, not yet with a real one.

- Kram uses the direct connection that `hink` and the browser use as well.
- It gets a key, and the same key again after both were closed and opened.
- After a touch, Kram can make a new recovery code. The old one then opens nothing, the YubiKey still does.
- If Hinkelstein is closed, too old, or no longer has the passkey, Kram says so. The recovery code works in every case.

### Kram for Android (2027-01-01)

Tried on an emulator with Hinkelstein 2027-01-01.13 and a simulated YubiKey, not yet on a real phone.

- Connecting, opening after a complete end, a new recovery code: all through Hinkelstein.
- What you are writing is saved when you leave Kram, also if Android ends it afterwards.
- The daily reminder comes on time while Kram is closed.
- After Android ended Kram, it needs the YubiKey or the recovery code again.

### Passkeys on the phone (2027-01-01)

- Android may ask Google instead of Hinkelstein. Google refuses, because Kram has no website: "RP ID cannot be validated". Kram therefore asks for Hinkelstein by name, and offers the right page of Android's settings if Hinkelstein is not turned on there.
- Android waits only 3 seconds for an answer. Hinkelstein can take longer to start, so Kram wakes it first.

### Syncing (2027-01-01)

Tried between a computer and an emulator through a real Cloudflare tunnel, not yet with a real phone, a real camera or in a real home network.

- Linking, syncing, a conflict and the decision on the phone all went over the internet.
- Cloudflare needs half a minute or more until a tunnel works.
- Since Android 17, an app needs permission to talk to devices in the same network. Kram asks for it. Not tried yet, as the emulator had Android 16.

## Watch out

- **Hinkelstein 2027-01-01.13 or newer** is needed. Older versions cannot give Kram a key.
- **Android 14 or newer** is needed.
- **Hinkelstein knows Kram by its signing certificate.** If Kram gets signed with another key, it no longer gets its key. So choose the final signing key before real notes are in it. A debug build counts as another app.
- **Deleting the passkey in Hinkelstein locks the notes for good**, so Kram needs its own recovery code from the start.
- **The phone needs a passkey of its own.** Hinkelstein gives an Android app only the keys of passkeys that this app created. So every device has its own key, and syncing passes on notes, never keys.

## Still open

- Desktop and Android: with the real YubiKey.
- iPhone: once Hinkelstein runs there.
