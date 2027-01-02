# Kram

## TL;DR

A private place for everything you learn: write it down, link it, remember it. Encrypted on your own computer, with an AI that runs there too. For Windows and Android.

## Install

Take the file for your device from the [releases](https://github.com/binerdy/kram/releases): `Kram-win-Setup.exe` for Windows, `Kram.apk` for Android 14 or newer. Windows warns on the first start, because the installer has no paid certificate.

- On the phone, turn on Hinkelstein for passwords and passkeys in the settings of Android. Then the YubiKey opens Kram there too.
- Every device has its own recovery code.
- Once a day Kram looks on GitHub for a new version. It downloads and installs one only when you say so, and only if it is signed with the developer's YubiKey. You can turn the daily look off in **Settings**. Android asks once whether Kram may install apps.
- The AI runs only on the computer. In **Settings** you can also connect an AI service that works like OpenAI, on the phone too. What you ask it about leaves your device. If it does not answer, the AI on the computer takes over; the phone has none of its own.

## Sync

1. On the computer: **Devices**, **Show code**.
2. On the phone: **Devices**, **Scan code**. Confirm on the computer.

- In the same network, both stay the same by themselves while Kram is open on both.
- On the way: **Sync now** on both, and scan the code. The computer needs [cloudflared](https://github.com/cloudflare/cloudflared) for this; Kram offers to install it. Cloudflare passes on only encrypted data.
- If Windows asks whether Kram may use the network, allow private networks.

## Start from the source

Needs the .NET 11 SDK.

```powershell
dotnet run --project src/Kram.Desktop
```

- The AI for suggestions and flashcards is set up in **Settings**. It downloads [llama.cpp](https://github.com/ggml-org/llama.cpp) and two models. Everything else works without it.
- [Hinkelstein](https://github.com/binerdy/hinkelstein) is needed to open Kram with a YubiKey. The recovery code always works, and with the YubiKey you can make a new one in **Settings**.

## Release

1. Run the workflow **Release** on GitHub. It builds a draft.
2. Start Hinkelstein, plug in the YubiKey, sign and publish:

```powershell
./tools/sign-release.ps1 -Tag 2027-01-01.1
```

This signs twice:

- The Android app, with the key pair in Hinkelstein.
- The list of all files, with the release keys in `~/.hinkelstein-release/main`. Kram installs only what is on a list signed with both: one key inside the YubiKey and one that also holds against quantum computers. They are the keys of Hinkelstein, but a release of one app never passes as one of the other. Windows asks for PIN and touch twice.

The first time, also choose the key pair in Hinkelstein: with `-Thumbprint`, or with `-Key` and the name of its entry. For the thumbprint, copy the certificate from the entry and run:

```powershell
[Security.Cryptography.X509Certificates.X509Certificate2]::CreateFromPem((Get-Clipboard -Raw)).GetCertHashString('SHA256')
```

The script writes down the fingerprint of the Android key in `tools/android-certificate.txt`; commit that file. From then on it accepts no other key.

## Read on

- [What Kram is](CONCEPT.md)
- [How it is built](openspec/project.md)
- [What the first trials showed](NOTES.md)
