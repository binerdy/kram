# Kram: concept

Approved on 2026-12-31.

## TL;DR

Kram is a private place for everything you learn, in any field, for life. You write down one thing at a time, link it to what you already know, and Kram makes sure you don't forget it. An AI on your own machine helps you link, tidy up and make things out of your notes. It suggests, you decide. Nothing leaves your devices, unless you connect an AI service yourself. English and German, light and dark.

## The idea

Two movements run through everything:

- **Dig down:** what does this rest on? Down to first principles.
- **Zoom out:** what is this part of? Up to the whole system.

## What Kram does

**Write.** Add, edit, delete and find notes, on the desktop and on the phone, by typing or speaking. A note is one thing you learned, in your own words, or the summary of a whole book or film.

Where it comes from is an ordinary line in the note: `Source: book, Introduction to Logic, Irving Copi, 1953`. If the book has its own note, write `Source: @` and pick it. Then everything you learned there is listed at the book.

Every note can say a little about itself. All of it is optional:

- **Type:** thought, principle, question, how-to or source. Without a choice, it is a thought.
- **Description:** one sentence that says what the note is about. The list shows it under the name.
- **Tags:** ordinary words in the text with `#` in front, such as `#exam`. Kram offers the ones you already use, so the same thing does not get two tags. They are for what a note is *for*. What it is *about* stays a *part of* link.
- **Last change:** Kram keeps it by itself.

The list shows topics like folders: first the topics with what is part of them, which can be folded, then the notes without a topic, newest first. It can be narrowed to one type and one tag; then, and while searching, it is a plain list. Tapping a tag shows every note that has it.

**Link.** A link says how two notes belong together:

- *builds on*: digs down
- *part of*: zooms out
- *contradicts*
- *comes from*: the book, film or course where you learned it
- *related*, with a few words why

A link is written down once, in the note where you made it. Kram shows it from the other side by itself.

**Tidy up.** While you write, Kram shows notes that are close to this one: link them, or continue in the note you already have. This works across languages: a German note finds an English one. In a long summary it points out thoughts that deserve a note of their own. It never joins two notes or rewrites one by itself.

**Remember.** Pick a note or a topic and Kram drafts flashcards from it. You check them, then Kram reminds you to go through them. A card you know well comes back after a longer and longer time, but never stops coming back. A daily limit keeps it doable when there are thousands of cards.

**Play.** Some things are learned by doing them. This is for extras, which you add in the settings. The first two are [chess](#chess) and [finances](#finances).

## Extras

Not everyone needs everything, so what goes beyond notes and flashcards is an extra. A new Kram starts without any.

- **Settings → Extras** adds or removes one, on each device by itself.
- Removing deletes nothing. What an extra made stays in the notes, its flashcards wait, and both are back when you add it again.
- If a note holds something an extra could show, the note offers to add it.
- All extras come with Kram. The rest of Kram knows them only by one small description, `IExtra`, so that real plugins from other people could use it one day. That needs answers first: who may be trusted with unlocked notes, and how they come onto a phone.

**Create.** Make something out of your own notes: a mind map, timeline, paper, book, presentation or picture. Kram shows which notes it used and marks what the AI added.

## Chess

Chess is an [extra](#extras). A game is part of a note. You get it from a PGN file, which almost every chess program and website can save.

- **Look:** step through the game and all its variations on a board. Of a very large game, Kram writes out only the line you are in, and a tap on a branch leads into it.
- **Write:** add a note to any position. It is saved inside the game, so other chess programs show it too.
- **Practise:** choose a side and answer by moving the piece.
  - *Whole line*: Kram plays the other side and picks one of the known replies each time. You have to recognise the variation and play it to the end.
  - *Single moves*: ten positions from anywhere in the games, one move each.

Kram remembers every position on its own. What you get wrong comes up more often, and so do the lines that lead there. It also becomes a flashcard, so the daily reminder brings it back. What you find at once comes back later and later.

- Only the first try counts. A hint counts as a miss.
- If several moves are written down as good, each of them is right. Moves marked as mistakes are never asked for.
- A topic practises all games beneath it together. The same position counts once, whatever order of moves led there.
- Right is what the games say. Kram does not judge moves by itself.

## Finances

An [extra](#extras) that shows how your wealth changes from year to year. You enter what each account held at the end of a year, nothing else.

- **Accounts:** bank accounts, investments such as the total of a Swissquote portfolio, pension fund and pillar 3a. Together they are your wealth.
- **No AHV:** it keeps no savings for anyone, so there is no balance to enter. What matters there is having no gaps, and that fits as a sentence in the note.
- **See:** the wealth at the end of the latest year, a bar for every year, and how much it changed.
- **Going back is quick:** a new year starts with the accounts of the year next to it. An account that stood at 0 is closed and not asked for again.
- Everything stands in one note, encrypted and synced like any other. An AI never gets to see the numbers.

## Instead of one big graph

A picture of all notes at once turns into a ball of mud. Kram puts one note in the middle:

```text
          part of: Informal fallacies
                      |
contradicts ---- Red herring ---- related
                      |
          builds on: Relevance, Argument
```

Click a neighbour and it moves to the middle. Zoom out and you see topics instead of notes, then fields instead of topics.

Topics and fields are ordinary notes, and the *part of* links alone decide:

- A **topic** is a note that others are part of.
- A **field** is a topic that is part of nothing else.
- A note without any links is neither. It waits in a list of notes still to be linked.

## Everything stays on your devices

Decided on 2026-12-31.

- No server and no account.
- No AI over the internet, unless you connect a service yourself (decided on 2027-01-02). It then drafts and suggests first, on the phone too, and the AI on the computer takes over when it does not answer. Similar notes are always found on the computer. The key is encrypted like the notes and stays on that device.
- Your devices pass notes directly to each other, encrypted, as in Hinkelstein. In the same network this happens by itself while Kram is open on both. Over the internet, the computer shows a code and the phone scans it.
- Each device keeps its own key, passkey and recovery code.
- Knowledge from work may be in Kram too, also on private devices.
- The AI runs on the desktop. It drafts flashcards and looks for similar notes there, and the phone gets the results.
- The phone is for writing, reading and flashcards, and works without the desktop nearby.

## When two devices changed the same note

- Changes in different places are put together without asking.
- Changes in the same place are a conflict, as in Git. Kram shows both versions side by side: keep one, or keep both and tidy up afterwards. A decision on one device counts on all.
- Until you decide, both versions stay and the note stays readable.
- Deleted on one device, changed on the other: the note stays, and Kram asks.
- Flashcards are never asked about: the version you checked last counts.

## Names and links

Every link has two parts:

```markdown
[Formal fallacies](formal-fallacies-7k3m.md)
```

- **Soft:** the text in front. It is what you read, and you can change it freely.
- **Hard:** the ID behind it. In an export it is also the file name of the note. Kram gives it once, and it never changes.

The ID is the first name of the note plus a few random characters. So it stays readable, and two devices never give the same one.

When *Formal fallacies* becomes *Errors of form*:

- Only the name inside that note changes. Its ID and every link to it stay as they are.
- Where a link still uses the former name, Kram shows **Formal fallacies (Errors of form)**. Your own wording stays as you wrote it.
- The former name is free again for another note.

You never type an ID: write `@` and the beginning of a name, pick the note, and Kram fills in the rest. `[[` works too.

## Opening and closing

- Hinkelstein opens Kram with a passkey: PIN and touch of the YubiKey.
- Kram stays open until you close it. It does not lock itself after a while.
- On the phone, Android ends apps in the background by itself. As long as you have not closed Kram, your fingerprint or phone lock brings it back. After you close it or restart the phone, it needs the YubiKey.
- On the disk, notes are always encrypted, also while Kram is open. File names are disguised too, because they would give away what you write about. Readable text exists only in memory, so a crash or an empty battery leaves nothing behind.
- While Kram is closed, a reminder only says how many cards are waiting.
- A recovery code from the start: without it, a deleted passkey would lock the notes for good.
- If the recovery code is lost, the YubiKey is enough to make a new one. The old code then no longer opens Kram, except in older copies and backups of its folder.

## Made to last

A note is plain Markdown. What Kram adds is readable text too, so a note still makes sense without Kram:

```markdown
# Red herring

An argument that distracts from the question instead of answering it.

## Links

- part of: [Informal fallacies](informal-fallacies-2p8x.md)
- builds on: [Relevance](relevance-9d4t.md)
- comes from: [Introduction to Logic](introduction-to-logic-5h1w.md)
- related: [Straw man](straw-man-3c6r.md), because both avoid the real argument
```

Flashcards are readable text as well. When you answered them is kept apart from the notes, so going through cards on the phone never changes a note.

All notes can be exported at any time as a folder of ordinary Markdown files. The links in it work in other programs too.

The export follows the [Open Knowledge Format](https://okf.md/spec/), so other programs and AIs know what each file is. Every note says its type, title, description, tags and last change on top, and `index.md` leads to all of them.

## What Kram is not

- Not a part of Hinkelstein. Hinkelstein only opens it.
- Not an AI that writes your notes. Putting things in your own words is part of learning.
- Not a tool for teams.
- Not an importer: it starts empty, without old notes or flashcards.

## First version

The full circle of write, link and remember. All five points are built, for Windows and Android. Devices sync and conflicts can be settled. Still missing: opening with a fingerprint on the phone, and what the AI found on the computer also showing on the phone.

1. Notes on the desktop: write, edit, delete, find, including summaries of books and films
2. Links with a meaning, and the view with one note in the middle
3. Suggestions for links and similar notes
4. Flashcards drafted from notes, with reminders
5. The phone: notes and flashcards

## Later

- A note in two languages: one idea with an English and a German side and a switch between them. You write the translation, or check a draft from the AI. Flashcards can ask in one language and answer in the other.
- Stockfish on the computer, to check whether the move in a game really is the best one
- More extras than chess, and plugins that other people write
- Mind map and timeline
- Papers, books and presentations
- Pictures
- Kram's own voice input on the desktop
- Mac and iPhone

How it is built: [openspec/project.md](openspec/project.md).

## Open questions

- After a break, many cards are waiting: which come first?
