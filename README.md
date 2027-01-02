# Post-it Note (v1.18.0)

[![License](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](LICENSE)
![AI Assisted](https://img.shields.io/badge/Development-AI_Assisted-purple)

Small Windows application: a post-it shaped icon in the tray bar;
with a **double click on the icon** a post-it appears on the desktop.

## Current features
- Tray bar icon drawn at runtime (small yellow square with a folded corner).
- Left double click on the icon → new post-it (260×260 px), positioned
  in the CENTER of the screen (on PCs with more than one monitor, the one where
  the pointer is) and brought in front of all other windows open at that moment
  (it can still be covered afterwards; it does not stay pinned on top).
- Post-it without borders: drag it from the top strip (the title one, anywhere
  except on the two small icons at its ends) or from the outer edge; resize it
  from the right edge, the bottom edge or the bottom-right
  corner (minimum size 140x44). While dragging, the post-it snaps to the screen
  edges and to the sides of other post-it notes ("Finestre magnetiche" option in
  the tray menu). The post-it **never moves by itself**: growing with the text it
  stops at the edge of the screen, where the vertical scrollbar takes over, and
  the height given to it by hand is kept (see New in v1.16.11).
- Scroll on the strip (top left): one click **rolls up** the post-it
  (only the title strip stays visible) and the icon changes from an open
  scroll to a rolled scroll; a second click **reopens** it at the original size
  and the icon goes back to open (see New in v1.16.4).
- "x" on the strip (top right): one click **closes** that post-it, exactly what
  "Chiudi post-it" does in the right-click menu; the content of the note goes
  into the history of deleted notes (see New in v1.16.10).
- Writing area: the vertical scrollbar appears by itself when the
  text does not fit, and disappears when the text fits again (see New in v1.5).
- Tray menu: "Nuovo post-it", "Proprieta" (settings for NEW windows),
  "Finestre magnetiche (aggancio ai bordi)", "Mostra i post-it su tutti i
  desktop" (stays greyed out if the PC has only one virtual desktop),
  "Registro di debug" (turns the debug.log diagnostics on/off),
  "Note cancellate (storico: N)", **"Informazioni (versione 1.18.0)"** (release
  number, data folder and counts: see New in v1.6), "Esci". The icon
  tooltip shows the version number ("Post-it v1.18.0 - doppio clic per un
  nuovo biglietto").
- Properties window (from the tray): pastel colour (yellow, green, light blue,
  purple) chosen by clicking the **dot or the coloured square next to it**,
  transparency slider, font name/size, bold/italic,
  live preview, "Mantieni la trasparenza al riavvio" checkbox (see New in
  v1.16.3) and "Esegui automaticamente all'avvio di Windows" checkbox.
- Right click on a post-it → menu with "Proprieta..." (settings for that
  note, title included - the title appears drawn in the top
  strip, centred, with the "Grassetto" checkbox in Properties),
  "Adatta altezza automaticamente" (checked: the window follows the text, and if
  the text is taller than the screen the vertical bar appears) and
  "Adatta altezza al testo" (single step), "Sempre in primo piano"
  (checked: the note is not covered by any window), "Duplica nota" (makes an
  identical copy of the note, see New in v1.16.10) and
  "Chiudi post-it".
- Right click ON SELECTED TEXT (the click must land on the selection) →
  menu with the relevant commands: "Taglia", "Copia", "Incolla" (grey if the
  clipboard has no text), "Elimina" (deletes the selection), "Seleziona tutto";
  below, the usual formatting of the selection only: "Font" (typeface),
  "Misura" (size), "Stile" (bold, italic, underline), "Colore
  testo" and "Colore sfondo" (colour tables + "Altri colori..."), "Inserisci
  URL" (turns the selection into a link to a web address, mail or file).
- Over linked text the mouse cursor becomes a "hand"; the link
  opens with CTRL+click (a normal click is still used to position the
  cursor for editing the text).
- Persistent notes: every change (text, formatting, moving,
  resizing, closing a note, exiting, logoff/shutdown) saves to
  %APPDATA%\PostItNote\notes.xml; on restarting the app or the PC the notes
  reappear where they were (text with formats and links, position, size,
  colour, transparency, font, title, "always on top").
- Automatic backup: every TWO minutes notes.xml is copied into three files in
  the same folder (%APPDATA%\PostItNote), which slide like a stack (LIFO):
  `notes_1_bck.xml` is the last one created (the most recent), `notes_2_bck.xml`
  the copy from 2 minutes ago, `notes_3_bck.xml` the one from 4 minutes ago (the
  oldest). Each round the 3 is deleted, the 2 becomes 3, the 1 becomes 2 and the
  new copy takes number 1. At startup, if copy 1 does not exist, it is
  created immediately with the file just read.
- As soon as a post-it is born, `notes.xml` and `notes_1_bck.xml` are rewritten
  INSTANTLY, without waiting for the periodic save: the most recent
  copy always contains the last note, even if the PC shuts down suddenly. If
  copy 1 is less than two minutes old it is updated without shifting the others:
  creating three notes in a row does not throw away the old copies and the
  distance between copies stays at two minutes.
- `notes.xml` is never written "in place": first `notes.xml.tmp` is written,
  the content is forced to disk and only then the new file replaces the
  old one in one go. If the PC shuts down suddenly while saving, the file that
  was there stays readable and no `.tmp` files are left behind.
- Daily archive: once a day (at the first useful write) a copy of `notes.xml` is
  set aside with the name `notes_giorno-AAAAMMGG.xml`; the last 14 are
  kept, the oldest delete themselves. It is used to look back days, not just
  minutes, and it is the last resort when `notes.xml`
  and the three backup copies cannot be read.
- History of deleted notes: closing a note (the window's X or
  "Chiudi post-it") moves its content into `notes_cestino.xml` and it is not lost.
  From the tray menu **"Note cancellate (storico: N)"** the list opens (date of
  deletion, title, content): from there the note can be reopened, removed
  from the history, or **delete the whole history in one go** (with confirmation).
  The number in the menu and in the window is always the one from the list, updated
  on the fly (see New in v1.2). At most 300 deleted notes are kept and
  in any case no older than 60 days; empty notes are not recorded.
- Single instance: a second copy of the exe is not started
  (`PostItNote.exe --esci` however asks the running instance to
  close properly, saving: handy for updates).

## New in v1.18.0 (02/01/2027) - the protection never gets in the way: damaged data is kept, not frozen

### What's new

- **A damaged note no longer freezes the app.** In 1.17.0 a single unreadable
  `<note>` inside `notes.xml` blocked every save, so no post-it could be closed
  any more and the changes stayed in memory. Now the unreadable element is kept
  in memory **exactly as it was** and written back at every save: the healthy
  notes work normally, nothing is dropped, and the "Informazioni" message says
  that N notes could not be read but are preserved in the file.
- **Same for the deleted-notes history.** One damaged entry in
  `notes_cestino.xml` no longer prevents closing the notes: the entry is kept
  verbatim in the file and the history window says how many entries are
  unreadable but preserved.
- **Saves are suspended only in the one case that really matters**: when a
  damaged `notes.xml` could not even be copied aside as
  `notes.xml.corrotto-...`. Then the app says it ONCE (window + log) instead of
  writing the same "blocked" line to `debug.log` every eight seconds.
- **A note closed from outside is no longer a ghost.** If a post-it window is
  killed by Task Manager (or by its owner window going away), the note now
  leaves the list of the open notes and goes into the deleted-notes history like
  with the "x": it does not reappear at the next start.
- **Typing inside a linked word no longer breaks the link.** Re-indexing now
  distinguishes an insertion from a replacement: text typed inside a link
  extends it, text typed before it shifts it; a link is dropped only when its
  text was really replaced.
- **Bold/italic on a selection with mixed fonts is fast again.** The old code
  changed one character at a time, and each step re-serialised the whole RTF,
  re-measured the height and added an undo step: on a long selection the
  interface froze and the real undo history was pushed out. Now the selection is
  split into runs of equal font (found by bisection) and the whole operation is
  ONE undo step.
- **Restoring notes from a daily archive is now a choice.** If `notes.xml` is
  simply missing, the app no longer silently brings back the notes of the most
  recent archive (they could have been closed months ago): it asks, showing the
  archive file and its date. Backups are still recovered automatically.
- **A note reopened from the history is not registered twice**: if the history
  entry could not be removed, the reopened note is marked and closing it again
  does not duplicate the entry.
- **Housekeeping**: the temporary files left by a write interrupted by a
  shutdown or a crash are removed at startup; the backup rotation no longer
  keeps a stale `notes_3_bck.xml` when nothing slid; the notes file parsed for
  the tray menu is reused by the loading (one read instead of two); the
  "always on top" state stays consistent after "aperta davanti a tutto"; links
  hiding a user (`http://qualcuno@host/`) are refused; a colour picker that
  fails to open releases its resources; the dead code left by 1.17.0
  (`NoteClosed`, `TakeFromTrash`, `SetTopMost`) is gone.
- **Test leftovers are recognised by a marker.** The automatic tests now write
  `[[TEST]] ` at the start of their filler text, so `--droptest` cleans up the
  leftovers of an interrupted run too (the flag of that run was long gone).

### How to check it

| What to verify | How | Expected result |
|---|---|---|
| A damaged note is preserved | put a `<note text="@@@">` line in `notes.xml`, start the app | the other notes open normally, the message says 1 note unreadable, the damaged element is still in the file after a save, the post-its close normally |
| Damaged history | corrupt one Base64 attribute in `notes_cestino.xml` | the notes still close; the history window says the entry is preserved |
| Task Manager close | close a post-it with "Termina attivita" | at the next start the note is gone and is in the deleted-notes history |
| Link while typing | put a link on a word, type a letter inside the word | the link is still there and covers the whole word |
| Mixed selection | select text with two fonts, press Grassetto | the change is immediate, one CTRL+Z undoes all of it |
| Archive restore | rename `notes.xml`, start the app | a question appears naming the archive and its date; with "No" the app starts empty |

## New in v1.17.0 (02/01/2027) - safer persistence, links and resources

### What's new

- **Notes are recovered even when `notes.xml` is missing.** At startup the app
  now tries the three backup copies and the daily archives before deciding that
  there are no notes. An unreadable or incomplete XML file is preserved and
  automatic saves are blocked instead of silently deleting data that could not
  be read. Corrupt Base64 text/RTF is treated as an error, not as empty text.
- **Close, restore and exit check the writes.** A note is removed from the open
  notes or from the deleted-notes history only after the relevant file has been
  saved. If a write fails, the close is cancelled or the history entry is kept;
  exiting asks before leaving without a successful save.
- **Backup and daily archive copies are atomic.** A new copy is written and
  flushed to a temporary file before the destination is replaced. Invalid daily
  archives are preserved rather than overwritten.
- **Links are restricted to HTTP, HTTPS and mailto.** `file:` and unknown
  protocols are rejected when inserting or restoring a link, and are not opened.
- **Formatting and window fixes.** Mixed-font selections keep their individual
  formatting when a style is toggled; links are restored even without RTF;
  partially replaced links are removed instead of keeping wrong coordinates.
  The formatting context menu works with negative multi-monitor coordinates and
  keyboard invocation. Resize limits now include width as well as height, and
  restored notes with too little space below are recentred. "Always on top" is
  reapplied after raising a note.
- **GDI+ resources are released more consistently.** Temporary fonts, icon
  paths, font-family enumerations and the color-picker dropdown are disposed;
  the test cleanup can no longer delete a real note merely because its text
  starts with the test filler phrase.

## New in v1.16.11 (28/12/2026) - a note never moves by itself: no more jumps to the top of the screen

### What's new

- **The note no longer jumps to the top of the screen.** With a lot of text the
  window used to be lifted to the top edge to make room for its own height, and
  that position was then saved: on reopening the note was at the top again, and
  dragging it back was useless because it happened again. Now the top-left
  corner **never moves**: not while typing, not with "Adatta altezza al testo",
  not when the note is restored or unrolled.
- **The height stops at the space really available** below the note (and at the
  height of the screen): the text that does not fit is handled by the **vertical
  scrollbar**, which appears by itself. This also happens with
  "Adatta altezza automaticamente" and "Adatta altezza al testo" turned off.
- **The window can always be resized again.** A note saved taller than the
  screen (for example on a bigger monitor) came back with its bottom edge, and
  therefore its resize grip, below the edge of the screen: it could no longer be
  grabbed. The saved height is now limited to what the screen really holds, and
  the same limit is given to Windows while resizing by hand, so the bottom edge
  always stays inside the screen. The width is limited the same way.
- **Positions are preserved**: closing and reopening a note brings it back
  exactly where it was, with the same size (within the limits above).
- **The height you set by hand is yours to keep.** At the end of a manual
  resize the automatic fitting used to lengthen the note again: a note with a
  lot of text went back to the bottom edge of the screen as soon as the mouse
  was released, so **reducing its height was impossible**. Now the height given
  by hand stays, it is saved in `notes.xml` (attribute `hman`) and survives a
  restart; the vertical scrollbar takes over the text that no longer fits. The
  automatic fitting takes over again when the text changes, when the width
  changes, or when "Adatta altezza al testo" is used.
- **The limit follows the work area**, that is the screen without the taskbar:
  if the taskbar becomes taller, the notes that would end under it are shortened
  to fit (their position does not move), and notes with a lot of text grow back
  by themselves when there is room again.

### Notes for the existing notes

The first start of this version rewrites the size of the notes that were saved
taller than the screen (their position is left untouched). The previous
`notes.xml` is always preserved in the backup copies and in the daily archive.

### Automatic tests

New switches in the test build: `--testbig` (a note near the bottom of the
screen filled with much more text than the space available: it must not move,
its bottom edge must stay on screen and the scrollbar must appear),
`--testresize` (a note whose bottom edge is dragged far below the screen: the
height must stop at the edge of the screen) and `--testshrink` (a note filled
with a lot of text, at its maximum height, whose bottom edge is dragged up: the
height must stay where the user left it, with the scrollbar taking over;
`--testshrink keep` leaves the note open so the saved `hman` attribute and the
restart can be checked). `--droptest` closes without a trace the notes left over
by the tests. None of them leaves anything in the history of deleted notes.

## New in v1.16.10 (21/12/2026) - "Duplica nota" in the menu and a small "x" on the title strip

### What's new

- **"Duplica nota"**: a new entry in the right-click menu of every post-it
  (between "Sempre in primo piano" and "Chiudi post-it"). It creates a
  "daughter" copy of the note, **exactly as it is at that moment**: the same
  text with all its formats and links, the same colour, transparency, font,
  size and rolled state. The copy opens next to the parent, offset by a few
  pixels so that both are visible, on the same screen (if the offset would
  push it off screen, it opens on the other side). From that moment on the
  two notes are completely independent: writing in one never changes the
  other. The copy is saved immediately in `notes.xml` and in the newest
  backup, like every new note.
- **A small "x" on the right of the title strip closes that post-it** with one
  click: no need to click on the note and pick "Chiudi post-it" from the menu.
  It does exactly the same thing, so the content of the note goes into the
  history of deleted notes and can still be recovered from the tray bar. The
  "x" stays visible also when the note is rolled up, follows the right edge
  when the note is resized, and shows a warm colour under the cross when the
  pointer goes over it. The rest of the strip keeps dragging the window as
  before, and the title is centered in the space left free between the scroll
  and the "x".

## New in v1.16.9 (18/12/2026) - code review: multi-monitor positions, history by id, resources released

### What's new

- **Notes on a second monitor stay there.** The "the saved position is no
  longer on screen, so centre it" check at startup only looked at the primary
  monitor: a note that was on another screen was dragged back to the primary at
  every start. Now ALL the connected screens are considered.
- **The history of deleted notes works by identifier, not by position.** Each
  entry of `notes_cestino.xml` now carries a stable `id`; "Riapri" and "Togli"
  act on the selected entry even if the history changed while the window was
  open (an old entry expiring, another note being closed). A note is removed
  from the history only after its window really reopened; if something fails,
  the entry stays in the history. Histories written by older versions (no id)
  are accepted and get an id at the first save.
- **One unreadable note no longer blocks the app.** If `notes.xml` is a valid
  XML file but contains a single damaged note, the healthy notes are loaded
  anyway: the bad one is skipped, reported in the message and in debug.log, and
  the original file is still preserved in the backups and in the daily archive.
  (Backups and archives are still read "strictly": at the first damaged note
  the app tries the next copy.)
- **The count of virtual desktops no longer freezes** on PCs that stay on for
  more than ~25 days: the Windows tick counter wraps around, and the wrong
  comparison made the 2-second cache never expire any more.
- **"Esegui automaticamente all'avvio di Windows" tells the truth**: the
  checkbox is on only if the Run key really points to the exe being run; after
  moving or renaming the program it shows "off" (and re-checking it updates
  the key to the new path).
- **Resources released**: the GDI handle of the icons drawn at runtime is
  destroyed after use, the fonts created for the preview and for the selection
  formatting are disposed, and on exit the app unhooks the system session
  events, closes the exit signal and disposes the tray icon. The undo history
  now has a memory budget (~8 MB of text) besides the 120 steps.
- **The exe is DPI-aware** (`app.manifest`, PerMonitorV2): on screens with
  scaling (125%, 150%) the program draws itself crisp instead of being
  stretched by Windows (blurry text). NOTE: the note sizes are in pixels, so
  on a scaled screen the windows look physically smaller than before (before,
  everything was bitmap-stretched and blurry). To go back to the old
  behaviour, remove the `/win32manifest` flag from the build command.
- **Housekeeping**: the release number is read from the assembly version (no
  longer written in three places); the Win32 calls Get/SetWindowLongPtr now
  also work on a 32-bit Windows (fallback to the 32-bit entry points); the
  test switches (`--new`, `--desktest`, `--dumpmenu`, `--top`, `--testtext`,
  `--testfit`, ...) are compiled only into the test build (`/define:DEBUG`):
  the production exe does not contain them (`--esci` stays in every build).

## New in v1.16.6 (14/12/2026) - the scroll becomes a real image: two colour icons embedded

### What's new

The strip icon is no longer a hand-drawn GDI+ figure: now there are two
real **colour images**, embedded in the exe as resources. The **unrolled**
scroll (the wooden rollers with the red ribbon) is shown when the post-it is
**open**; the **rolled-up scroll** with the ribbon and the seal when it is
**closed**. The gesture stays the same: one click rolls up, another reopens.

The images have a transparent background and are adapted to the strip
keeping the proportions, without distortion. If a resource fails to load,
the old hatched drawing would come back: the strip always stays readable.

### Measures taken (test copy with isolated data folder)

| What we wanted to verify | How | Result |
|---|---|---|
| The two images are clearly visible and have a transparent background | preview of the icons rendered as in the strip, zoomed | open scroll and closed scroll sharp, no halo |
| The roll/unroll toggle changes the icon | test copy with an isolated data folder and screenshot script | the two strips use the right icon |
| The images are really inside the exe | inspection of the compiled file's resources | `scroll_aperta.png` and `scroll_chiusa.png` present |

## New in v1.16.5 (14/12/2026) - the open scroll, lighter: thin rods and a wavy sheet

### What's new

The open scroll icon has been lightened (variant chosen among
graphic proposals): instead of the flat bars at the top and bottom there are now
two **very thin rods**, and the sheet has **curved top and bottom
edges** (wavy), like a scroll stretched out. The rolled-up state does not change.

### Measures taken (test copy with isolated data folder)

| What we wanted to verify | How | Result |
|---|---|---|
| The new open icon is drawn correctly | rendering of the two scrolls to png with a test script | wavy sheet + thin rods correct |
| The rolled-up state does not change | same rendering | identical to v1.16.4 |

## New in v1.16.4 (14/12/2026) - the scroll on the strip: one click rolls the post-it up, another reopens it

### What's new

On the title strip, at the top left, there is now a small **scroll-shaped
icon**:

- **open scroll** (the stretched sheet with the rollers at the top and bottom):
  the post-it is open. Clicking on it **rolls the post-it up**: only
  the title strip stays visible, like a note rolled up on
  itself;
- **rolled-up scroll** (the tube seen from the side with the spiral
  at the end): the post-it is rolled up. Clicking again **reopens** the post-it
  at its original size.

The icon changes shape by itself when you roll up or unroll, and its background
colour follows the post-it strip (so the colour chosen in
Properties). From the rolled-up state you can drag the post-it from the whole strip
(except from the icon, which stays clickable to reopen it).

Rolling up loses nothing: the post-it stays open (it is not closed nor
deleted) and, if you save it while rolled up, its full height is
stored, so on restart it reappears open as it was.

### Measures taken (test copy with isolated data folder)

| What we wanted to verify | How | Result |
|---|---|---|
| The icon is drawn in the two shapes | rendering of the drawing code to png magnified 10x | open scroll (sheet + rollers) and rolled-up (tube + spiral) correct |
| One click rolls up: only the strip stays | test switch that invokes roll/unroll | height 53 -> 18 px (only the strip), minimum size 140x18 |
| Another click reopens at the original size | same | height back to 53 px |
| From the rolled-up state the save stores the full height | save from the rolled-up state and read the file | notes.xml contains height=53 (not 18) |
| The icon is clickable even when rolled up | order of the controls in the hit-test | the icon is the first condition: clickable in both states |
| The title does not end up under the icon | offset of the title drawing rectangle | the title starts at x=20, the icon occupies x=2..18 |

## New in v1.16.3 (08/12/2026) - transparency is chosen only from the Properties window, and the checkbox decides whether it also applies after restart

### What's new

The **transparency slider has been removed from the tray bar menu** (it was the
new feature of v1.16.2): the transparency of new windows is now chosen only
from the **Properties** window (from the tray), where the slider already is.

In the Properties window (app context, not the single post-it) the
**"Mantieni la trasparenza al riavvio"** checkbox has appeared:

- **on** (default setting): the chosen transparency value is
  saved and stays valid even after the app restarts;
- **off**: the value applies only to the current session; on restart the new
  windows go back to the default transparency (100% opaque).

The checkbox choice is saved in `notes.xml` (`trasppersist`
attribute of the root). Already-open post-its do not change: each one keeps the
transparency it had.

### Measures taken (test copy with isolated data folder)

| What we wanted to verify | How | Result |
|---|---|---|
| The slider is no longer in the tray menu | search in the source | no occurrence: slider removed from menu, fields and methods |
| The checkbox is only in the app Properties | Properties window built in the two contexts | present only in app context, absent in the post-it one |
| Checkbox off: on restart transparency goes back to default | save with opacity 0.6 and checkbox off, then reread from the file | opacity 1.0 restored |
| Checkbox on: on restart the value stays | save with opacity 0.6 and checkbox on, then reread from the file | opacity 0.6 kept |

## New in v1.16.2 (08/12/2026) - transparency is chosen from the tray bar menu and applies to all new windows

### What's new

In the tray bar menu, right below "Proprieta", there is now the
**transparency slider** ("Trasparenza per le nuove finestre"). Drag it and the value:

- is **saved immediately** in the notes file;
- becomes the transparency of **all new windows** created from that moment
  on (double click on the icon, "Nuovo post-it", etc.);
- **stays valid even after the app restarts**.

Already-open post-its do not change: each one keeps the transparency it had.
The slider realigns itself to the saved value every time the menu opens,
and stays consistent with the "Proprieta" window (which shows and modifies the same
value).

### Measures taken (test copy with isolated data folder in `%LOCALAPPDATA%\Temp`)

| What we wanted to verify | How | Result |
|---|---|---|
| The slider value is saved | slider brought to 40%, then save | the notes file contains opacity 0.6 |
| New windows are born with that value | a window created after moving the slider | the new window has Opacity 0.6 |
| The value survives a restart | settings reset and reread from the file | the value 0.6 is restored |

## New in v1.16.1 (07/12/2026) - Undo and Redo also work after deleting text

### The problem

Selecting a portion of text and deleting it (DEL key, CTRL+X or
"Elimina" from the right-click menu), **CTRL+Z did not bring it back**: the
deleted text was lost.

### The cause

The application had no undo handling of its own: it
relied only on the internal memory of the text control (RichEdit). That
memory is fragile and is reset every time the content is reassigned
(loading a note, changing formatting, etc.): when that happened,
CTRL+Z could no longer find any state to restore.

### The fix

Now the application keeps the memory, with a dedicated stack for each
note:

- every change to the text (typing, deletion, cut, paste,
  formatting) stores the **complete RTF state** of the note;
- **CTRL+Z** goes back to the previous state, **CTRL+Y** redoes the undone one;
- the keys are intercepted at the post-it window level, so
  they also work with the focus on the text box;
- for each note the last **120 states** are kept; if after an
  undo you type again, the queue of undone steps is reset
  (as in a normal editor).

The memory is independent per note: undoing on one post-it does not touch
the others.

### Measures taken (test copy with isolated data folder in `%LOCALAPPDATA%\Temp`)

| What we wanted to verify | How | Result |
|---|---|---|
| CTRL+Z brings back a deletion | text written, a word selected and deleted, then CTRL+Z | the word returns to its place |
| CTRL+Y redoes what was undone | after CTRL+Z, CTRL+Y is pressed | the deletion is redone |
| The memory does not get mixed up between notes | two post-its open, undo on only one | the other stays unchanged |

## New in v1.6 (03/12/2026) - the "Informazioni" entry with the release number

In the tray bar menu, right above "Esci", **"Informazioni (versione
1.6)"** appears: the release number can be read from the entry label, and the click
opens a window with:

- app title and **version with the date** ("Versione 1.6 del 03/12/2026");
- the numbers of what is there at this moment: open notes, notes
  deleted in the history, backup copies present in the folder (maximum 3),
  daily archives (maximum 14), debug log on or off, number of
  virtual desktops;
- **data folder** and program path, in two read-only fields
  (double click on the field = select all, so you can copy with CTRL+C);
- **"Apri la cartella"** button, which opens in Explorer the folder where
  `notes.xml`, the backup copies, the archives and `debug.log` are.

The window is not resizable and closes with "Chiudi" or with Esc.

The release number lives in **a single point** of the source, the constant
`Program.Versione`, and is used in the title of the menu entry, in the icon
tooltip in the tray bar and in the log: the first line that `debug.log` writes
at startup reports the version and the path of the exe, so from the logs you can immediately
tell which release was running on that PC.

### Measures taken (test copy with isolated data folder in `%LOCALAPPDATA%\Temp`)

| What we wanted to verify | How | Result |
|---|---|---|
| The entry is there and in the right place | the test prints the tray bar menu entries | `Nuovo post-it \| -- \| Proprieta \| Finestre magnetiche (aggancio ai bordi) \| -- \| Mostra i post-it su tutti i desktop \| Registro di debug \| -- \| Note cancellate (storico: 0) \| -- \| Informazioni (versione 1.6) \| Esci` |
| The release number can also be read on the icon | the test prints the icon tooltip text | `Post-it v1.6 - doppio clic per un nuovo biglietto` |
| The window counts are real | two notes created, one closed after writing text | `biglietti aperti 1, cestino 1, backup 1, archivi 1` (the window shows the same numbers) |
| An empty note must not mislead the counts | closing a note that stayed empty | `cestino: nota vuota chiusa, non registrata` -> "note cancellate" stays 0 |
| The version ends up in the log | first line of `debug.log` after startup | `avvio Post-it versione 1.6  exe: ...\PostItNote-test24.exe` |

The window was also photographed (tray bar menu and
Info window): the path fields are fully readable at 440 pixels of
width, the "Apri la cartella" button does not end up outside the window.

## New in v1.5 (03/12/2026) - the copy commands in the menu, and the vertical bar when the text does not fit

### 1) "Taglia", "Copia", "Incolla", "Elimina", "Seleziona tutto" arrived in the text menu

Before, to work on a portion of text, only the keyboard
combinations remained (CTRL+A, CTRL+C, CTRL+V, CTRL+X): with the right button only
the formatting menu appeared. Now, selecting text and pressing the right button
**on the selection**, five entries appear at the top of the menu, separated
from the others by a line:

- **Taglia**: the selection disappears from the text and ends up in the clipboard;
- **Copia**: the selection ends up in the clipboard and stays selected;
- **Incolla**: puts the clipboard text where the cursor is (if there was a
  selection it replaces it, as all programs do); the entry is **grey**
  when there is no text in the clipboard to paste;
- **Elimina**: deletes the selection without touching the clipboard (handy for not
  filling the clipboard with what you only want to throw away);
- **Seleziona tutto**: selects all the text of the note.

Text changed with these commands is saved like any other change.

**Watch out where the right click lands**: the text menu appears only if the
click lands on the selection; right-clicking outside the selection
(or with nothing selected) shows the note menu, i.e.
"Proprieta...", "Adatta altezza...", "Sempre in primo piano", "Chiudi post-it".

Tests done with a test copy (test note, data in a
separate folder, nothing of the real notes touched):

| command | verified result |
|---|---|
| Copia | `Beta Gamma` went into the clipboard, the text stayed the same and the selection (10 characters) stayed active |
| Taglia | text became `Alpha  Delta`, in the clipboard `Beta Gamma` |
| Incolla | the text went back to `Alpha Beta Gamma Delta` (the cursor had stayed where the cut was) |
| Seleziona tutto | 22 characters selected on a test of 22 |
| Elimina | after "Seleziona tutto" the note stayed empty, and in the test `notes.xml` it really is empty |

### 2) If the text does not fit in the window, the vertical scrollbar appears

The "Adatta altezza automaticamente" option (already present) grows the window
together with the text and already takes it up to the bottom edge of the screen; however beyond
that limit the extra text was not visible and there was no way to read it, and with
the option off the excess text was simply out of view.

Now the writing box decides by itself:

- option **on**: the window keeps growing with the text as long as it can;
  when the text is taller than the space available on the screen (or the
  window has reached the edge) the **vertical bar** appears, which lets you read
  everything else;
- option **off**: the window stays at the chosen size (or the one
  set by hand) and the vertical bar appears by itself as soon as the text does not
  fit, and turns off by itself when the text fits again.

The measurements end up in the debug log (`debug.log`, "Registro di debug"
entry of the tray menu) with lines like

```
nota#7 barra verticale accesa: servono=2214 boxH=1360 finestra=1392
nota#7 barra verticale spenta: servono=21 boxH=20 finestra=52
```

where `servono` are the pixels of height the text requires, `boxH` the height of the
writing box and `finestra` the height of the post-it.

Measured results in the tests (screen 3440x1440, post-it of width 320):

| situation | what was seen |
|---|---|
| 30 lines of text, auto-fit on | window grown 52 -> 546 -> 1073 px, bar **off**: the text all fit in the window |
| 130 lines, auto-fit on | window grown up to 1392 px (the bottom edge of the screen) and bar **on** for the rest: 2214 px were needed, then 2741 with the second paste |
| auto-fit **off**, window 53 px high | window stuck at 53 px, bar **on** (208 px of text were needed) |
| same note, text reduced to one line | bar **off** by itself (21 px were needed) |

The bar takes about 17 px of width from the box: the required height
is recalculated after the change, and in the logs no oscillations are seen
(the bar does not turn on and off continuously).

## New in v1.4 (01/12/2026) - toggleable debug log, and the colour can also be chosen by clicking the square

- In the tray bar menu there is the **"Registro di debug"** entry: the check
  turns the diagnostics the app writes in
  `%APPDATA%\PostItNote\debug.log` on and off (hovering the mouse over the entry you can read the
  path of the file). Turning it off is noted in the file itself, so you
  understand why from that point on no more lines appear. The choice is
  saved in the notes file (`debuglog` attribute) and is found again at
  restart.
- **Bug found and fixed**: the checked menu entries were created before
  reading the notes file, so after the restart they showed the default check
  and not the chosen one (this applied to "Finestre magnetiche", "Mostra i
  post-it su tutti i desktop" and the new "Registro di debug"): the first
  click did the opposite of what it seemed. Now, before creating the
  menu, the global settings are read from the file (`Store.PeekSettings`).
- In Properties the **coloured square** can be clicked: it does the same
  job as the dot, you no longer need to aim at the radio button.
- Acceptance tests (test copy with isolated data in `_tmp\v21\run2`, separate mutex and
  event: nothing of the installed app is touched):
  - entry present in the menu: `voce trovata, spuntata=True attiva=True`;
    first click -> `impostazione=False` and the test line `MARKER-NO...`
    does NOT appear in the log; second click -> `impostazione=True` and
    `MARKER-SI...` appears;
  - the file is written with `debuglog="0"` and at the next restart the entry
    is `spuntata=False`: the setting is really remembered;
  - Properties window opened in test: `pallini=4 riquadri=4`; real
    clicks (mouse messages, not direct calls) on square no.3 ->
    `scelta=Celeste`, no.4 -> `Viola`, no.1 -> `Giallo`, so the previous
    dot deselects itself.
- To verify by eye: the "hand" pointer
  over the coloured square (it is in the code, but it was not measured) and the fact that, with the log
  off, `debug.log` stops growing even in normal use.

## New in v1.3 (01/12/2026) - the new note comes to the front of everything, and on every desktop

- **The new post-it is seen immediately**: besides appearing in the center of the screen
  it is brought above all other open windows. It is raised into the
  "always on top" band (`HWND_TOPMOST`) and a moment later it is put back into the
  normal band (`HWND_NOTOPMOST`): it stays in front of everything that was there, but
  it does not stay pinned on top and it can still be covered with another
  window. The "Sempre in primo piano" entry of the single note menu is
  not touched and is not turned on.
- **The post-its no longer appear in the taskbar, in the ALT+TAB list and not even in the virtual desktops screen (WIN+TAB)**: their
  windows are born marked as "tool window" (`WS_EX_TOOLWINDOW`, set in
  `CreateParams`) and the mark is redone every time Windows recreates the
  window. Before the mark each note ended up in the taskbar as a window of its own,
  and for this reason it seemed to appear twice (the app icon with the windows
  next to it). Measure: before the taskbar contained
  "PostItNote - 5 finestre in esecuzione"; after, the test copy with 6 notes
  open does not appear in the taskbar and its windows are `TOOLWINDOW=True`,
  visible and always attached to Progman (`owner = 65872`).
- Related fix: the attachment to the desktop must be redone **after** the window
  has been shown (`Shown` event), because when Windows shows a form it
  puts its own hidden "owner" back behind it (the parking window
  that serves `ShowInTaskbar = false`). Without this redo the notes
  restored at startup turned out to be attached only in the log, not really.
- **New tray menu entry "Mostra i post-it su tutti i desktop"** (global,
  already active at the start): each post-it is attached to the
  desktop window, Progman, and so it appears on each of the virtual desktops instead of
  staying on the desktop where it was opened. Turning it off detaches the notes and
  they become normal windows again. The setting is saved in `notes.xml`
  as the `alldesktops` attribute (if missing it means active) and also applies to the
  notes restored at startup and to the windows that Windows recreates by itself.
- **The entry is grey when there is not more than one virtual desktop**: the
  number is read from the Windows registry, key
  `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops`,
  value `VirtualDesktopIDs` (a 16-byte GUID for each active desktop); it is
  reread every time the menu opens, at most once every 2 seconds.
  From grey it also explains with the hint "on this PC there is only one desktop:
  the option is not needed"; from active it says on how many desktops the notes will appear.
- Why the Progman trick and not the Windows functions: the COM
  interfaces of the virtual desktops (`IVirtualDesktopManager`, CLSID
  `{A5CD9280-2E76-483A-9F12-2F1586331F03}`, and `ImmersiveShell`, CLSID
  `{2D4DE5B8-79D2-4BC4-8184-18B9B98A1EC2}`) on this build (Windows 11 26H2,
  10.0.26300) turn out to be **not registered**: `CoCreateInstance` returns
  `REGDB_E_CLASSNOTREG` (0x80040154) even when tried outside the sandbox. It is
  therefore not possible to move a note from one desktop to another, while attaching it
  to the desktop makes it appear on all of them.
- New test switch `PostItNote.exe --desktest`: it writes in the log how many
  virtual desktops there are, whether Progman was found, whether a note
  really attaches and detaches and how the z-order changes.
- To verify by eye (not measurable from here): that an attached note
  really follows the user when changing desktop with WIN+CTRL+D or WIN+TAB, because
  it depends on how the virtual desktop treats windows attached to Progman.
- Good to know: with the option active the notes become "children" of the
  desktop window. If you restart Explorer (Task manager → Restart Explorer) their
  windows close together with Progman and end up in the "Note
  cancellate" history, from which they can be reopened like the others. With WIN+D instead they
  hide and reappear together with the desktop, exactly like all the other
  windows.
- To verify by eye: that the "tool window" mark does not take anything
  away from normal use (click to write, dragging, resizing) and that an
  attached note marked as a tool still appears on every desktop.

Acceptance tests (test copy in `_tmp\v18`, mutex and event renamed `*_TEST`,
isolated data folder with `POSTIT_DATA` and number of virtual desktops forced with
`POSTIT_FAKEDESKTOPS`: the real notes of `%APPDATA%\PostItNote` were not
touched):

- `--desktest`, only one real desktop: `desktop virtuali nel registro = 1`,
  then `attacco a Progman riuscito = True  proprietario adesso = 65872` and
  `attacco tolto, riuscito = True  proprietario adesso = 0`.
- `--traymenu` (the tray bar menu is really opened and its entries are
  written in the log): with `POSTIT_FAKEDESKTOPS=1` the entry comes out
  `traymenu: [GRIGIA][spuntata] Mostra i post-it su tutti i desktop`; with `=4`
  it comes out `[attiva][spuntata]` and the open notes are found attached
  (`attaccata a Progman (65872) verificato=True`).
- `--deskoff` with 4 desktops: the entry is clicked twice. After the first
  click `spuntata=False proprietario = 0` (notes detached, `staccata a
  Progman (0) verificato=True`), after the second `spuntata=True proprietario =
  65872` (reattached). In the file `alldesktops="1"` appears.
- `probe-zorder2.exe` (separate probe): the test window, before being
  raised, has 5 visible windows above it, one of which is real (the terminal,
  class `CASCADIA_HOSTING_WINDOW_CLASS`); after the raise it has 4, and they are all
  Explorer service windows already marked topmost (`Shell_TrayWnd`,
  `ThumbnailDeviceHelperWnd` x2, `XamlExplorerHostIslandWindow_WASDK`). With the
  window attached to Progman the order does not change (4 above before and after
  the raise), so the attachment does not worsen the z-order; a similar test
  had already confirmed that editing, focus and dragging stay normal.
- Real note created by the test copy with 4 fake desktops:
  `nota#2 su tutti i desktop: voluto=True verificato=True (desktop virtuali: 4)`
  and `nota#2 aperta davanti a tutto: finestre visibili sopra di essa 5 -> 4`.
- Source `Program.cs` 3261 lines compiled without errors nor warnings; exe of
  456,704 bytes.

## New in v1.2 (01/12/2026) - "Note cancellate", and the count now tells the truth

- The tray bar menu entry is called **"Note cancellate (storico: N)"**
  (before "Biglietti chiusi"); the window is called
  **"Note cancellate - storico (N)"** and carries the same number as the menu entry.
- **Fixed the count that stayed stale**: the number in parentheses was
  calculated only once at app startup, so after closing (or
  reopening) a note it stayed fixed and did not match the list shown
  by the window. Now the label is recalculated at every deletion, recovery,
  single deletion or purge (`TrashChanged` event) and again at the moment in
  which the menu is opened (`menu.Opening`).
- The history window also updates itself if in the meantime a note is
  closed: list, title and counter stay aligned.
- Notes older than 60 days leave the history **also when it is read**, not
  only when a new one is deleted: the number you read in the menu is always
  the one you will see in the list.
- In the window the column "Chiuso il" becomes "Cancellata il" and the button
  "Riapri il biglietto" becomes "Riapri la nota"; messages,
  confirmations and log lines are consistent too (`cestino: nota cancellata registrata ...`).

Acceptance tests (test copy with separate mutex, exit event and data folder via
`POSTIT_DATA`, in `_tmp\v16test`: the real notes were not touched):

- `--counttest`, history started from the 2 real notes: 3 and 4 after two
  deletions; an empty note not recorded (stays 4); recovery -> 3;
  single deletion -> 2; total purge -> 0. At each step the menu label
  reports the same number (`Note cancellate (storico: 3)`, `(storico: 4)`,
  `(storico: 2)`, `(storico: 0)`): menu and list cannot diverge.
- `--wincounttest` (test copy in `_tmp\v17`, same installed source): the
  history window is really opened and read (real title and
  real list rows). Starting from the 2 real deleted notes, at each step the three numbers
  match: menu `Note cancellate (storico: n)` = title
  `Note cancellate - storico (n)` = list rows, for n = 2, 3, 4, 4 (empty
  note discarded), 3, 2, 0.
- Two notes with `closed="20260901-101010"` (over 60 days): at start
  `cestino: note chiuse da oltre 60 giorni, eliminate = 2` and count 0.
- Source `Program.cs` 3035 lines compiled without errors nor warnings with
  `csc /warnaserror+`; exe of 450,560 bytes (.NET Framework 4) in which the string
  "Biglietti chiusi" no longer appears even once.

## New in v1.1 (30/11/2026) - back by days, and what you close is not lost

The three backup copies only covered the last four minutes: an error
discovered the evening after was not recoverable. And a note closed with the X
disappeared from the file without leaving a trace.

- **Daily archive** `notes_giorno-AAAAMMGG.xml`: at the first write of the
  day the `notes.xml` of that moment is copied (so you can see how the
  notes were that morning), one copy per day, the last **14** kept
  (`DayArchiveKeep`); the oldest delete themselves and in the log appears
  `archivio: notes_giorno-20261130.xml = la copia di oggi`.
- **Last resort at startup**: if `notes.xml` and the three backup copies cannot be
  read, the app tries the daily archive copies from the most recent to the
  oldest and restarts from the first intact one, explaining which one it took the
  notes from.
- **History of closed notes** `notes_cestino.xml`: the window that is closed
  at the user's will (X or "Chiudi post-it") records the content with the
  closing date; when the app exits or the PC shuts down the notes STAY in the
  file, so they do not end up by mistake in the history. Only
  non-empty notes are recorded; retention 300 notes / 60 days.
- **"Biglietti chiusi - storico" window** (tray menu, with the count in the
  name): list from the most recent to the oldest, "Riapri il biglietto" (comes
  back on screen with the colour, position, format and links of when it was closed),
  "Togli dallo storico" (one at a time, with confirmation) and "Elimina TUTTO lo
  storico" (the full purge, with confirmation: the notes open on screen
  are not touched).
- The history uses the same XML format as the open notes and is written with
  the same atomic writing as `notes.xml`; if `notes_cestino.xml` were
  damaged it is set aside with the name `.corrotto-...` and the history
  restarts empty, without dragging the rotten file along.

Acceptance tests (test build with separate mutex, exit event and data folder
via `POSTIT_DATA`, in `_tmp\v11test` and `_tmp\v12test`: the real notes were not
touched):

- `--selftest`: 3 closings of which one empty -> 2 recorded (the empty one discarded);
  restore -> 1 remaining; single deletion -> 0; **total purge -> 0 and file
  `notes_cestino.xml` deleted**; 305 closings in a row -> 300 in the history
  (pruning in act); two notes left in the history are reread from the file
  at the second startup (`cestino: biglietti nello storico = 2`).
- `--closeone` (note created, text written and window closed as the user would
  do): `notes.xml` drops to 0 notes and `notes_cestino.xml` contains
  `[biglietto da cestinare]`, correctly decoded text; at the first write
  `notes_giorno-20261130.xml` appears; three runs in a row bring the history
  to 1, 2, 3 entries (the history accumulates from one startup to the other).
- `--trashdlg`: the history window opens and the process stays alive without
  exceptions in the log; the list loaded from the file (`cestino: biglietti nello
  storico = 3`).
- The final exe (449,536 bytes, .NET Framework 4) contains both
  features; source `Program.cs` 2986 lines, compiled without errors nor
  warnings with the Windows `csc.exe`.

See also: `## New in v1.0` below for the atomic writing, which is what
prevents the new archive from filling up with rotten files.

## New in v1.0 (29/11/2026) - the notes are no longer lost

On 29/11 the PC crashed while the app was saving. At restart
`notes.xml` had the right length (4013 bytes) but the content was **all
zero bytes** (this is why in the log appeared "Il carattere '.', con valore
esadecimale 0x00, non e' valido. Riga 1, posizione 1"), and also the three backup
copies contained the same rotten file: the rotation had copied it inside
within six minutes. Not being able to read anything, the app had started
without notes and after a few seconds had rewritten `notes.xml` empty.

- **Atomic writing**: `notes.xml.tmp` is written, the content is forced to
  disk and only then the new file replaces the old one in one go. A
  crash halfway through writing leaves the previous file intact, instead of a
  half file (or full of zeros), and no `.tmp` files are left behind.
- **No rotten copies in the stack**: before copying, `notes.xml` is
  checked (`IsSaneXml`: no zero bytes and parseable XML). If it is not intact
  the backup round is skipped (in the log `backup: saltato, notes.xml non
  integra`), so a damaged file no longer contaminates the three copies.
- **Restart from the copies**: at startup, if `notes.xml` cannot be read the app
  tries `notes_1_bck.xml`, then `notes_2_bck.xml`, then `notes_3_bck.xml` and
  restarts from the first intact one; the rotten file is set aside with the name
  `notes.xml.corrotto-AAAAMMGG-HHMMSS` instead of being overwritten.
- **An empty archive is not written**: if the file could not be read and in
  memory there is no note, the periodic saves are blocked (in the
  log `SaveAll: bloccato (file non letto e nessun biglietto aperto)`). In that
  case `notes.xml` stays where it is and you can still try to recover it by hand.
- **On-screen warning**: in all these cases a window appears that says what
  happened, from which copy the notes were taken and where the set-aside file is. If nothing
  happened, the window does not appear.

Acceptance tests (test exe with separate mutex and data folder, in `_tmp\v10test`,
so without touching the real notes):

- 12 startups with the process forcibly killed (`Stop-Process -Force`) at
  random intervals between 0.2 and 1.6 seconds, almost always therefore during
  the writing: `notes.xml` always parseable, no orphan `.tmp`, no
  note lost beyond the last save (count grown 1, 2, ... 10).
- `notes.xml` filled with zeros, copies intact: 1 note recovered from
  `notes_1_bck.xml`, rotten file set aside in `notes.xml.corrotto-...`,
  on-screen warning, first backup round skipped because the file was not intact.
- `notes.xml` + three copies all full of zeros: quarantine, `notes.xml` **not**
  rewritten for 136 seconds (16 save attempts blocked), copies
  left identical (same SHA1), `backup: saltato, notes.xml non integra`.
- After a recovery the app goes back to working normally: new note saved,
  `notes.xml` and `notes_1_bck.xml` renewed immediately (2 notes, 579 bytes).

## New in v0.9
- **The new post-it is born in the center of the screen**: before it appeared at the top
  (centered horizontally but 40 px from the top edge). Now the center of the
  window coincides with the center of the work area (taskbar excluded); with more
  monitors the screen where the pointer is used. Non-obvious detail: a
  new note "shrinks" immediately to the first line of writing because
  auto-fit is active, so it is first adapted and THEN
  recentered, otherwise it would stay about 100 px higher than the center.
  This also applies when the saved position of a note is no longer on the screen
  (monitor disconnected): in that case too the note is centered.
- **Three-copy sliding (LIFO) backup, every 2 minutes**: instead of the
  single `notes.xml.bak` (renewed every minute) there are `notes_1_bck.xml`
  (the last one created), `notes_2_bck.xml` (2 minutes ago) and `notes_3_bck.xml`
  (4 minutes ago, the oldest). Each round the 3 is deleted, the 2
  becomes 3, the 1 becomes 2 and the copy just made takes number 1: you can
  go back two minutes per step. The old `notes.xml.bak` found
  at startup is recovered as copy 1 (renamed), not lost.
  To recover a lost note: close the app (`PostItNote.exe --esci`),
  delete notes.xml and rename one of the three copies to notes.xml.
- **As soon as a note is born, file and copy 1 written instantly**: `NewNote`
  calls `Store.SaveNow()` (no half second of calm, no 8 s periodic
  save) and then `Store.BackupNow()`. If copy 1 is already two minutes
  old the full round of the stack is done; if it is more recent only it is updated and
  the timer count restarts from there, so the distance between the copies stays at
  two minutes even creating three notes in a row.
- Automatic test executed (script `_tmp\test-center.ps1`,
  `_tmp\test-backup-rotate.ps1`, `_tmp\fix-pos-prova.ps1`):
  - geometry of the new window read from the outside on screen 3440x1440
    (work area 3440x1392): window 260x52 at 1590,670 -> center 1720,696
    = exact center of the screen, offset 0.0 (before: offset 0,-104);
  - %APPDATA%\PostItNote folder observed for over 4 minutes of continuous
    running, moving a note by 37 px halfway through the test to change the
    file content: at 10:57:51 `notes_1` is born (md5 885DF407), at
    10:59:51 (exactly 120 s) `notes_1` becomes `notes_2` (md5 885DF407, old
    date kept) and `notes_1` contains the updated file (md5 A64B9A7E);
    at 11:01:51 (another 120 s) `notes_3` = 885DF407, `notes_2` = A64B9A7E,
    `notes_1` = the new copy. Distances between the three copies: exactly 120 s.
  - immediate write at the birth of the note (script `test-immediate.ps1`,
    new note created with `--new`): 1.2 seconds after startup notes.xml
    already contained the note (5 notes instead of 4, md5 6916E1E4, hour
    12:11:14) and `notes_1_bck.xml` had THE SAME md5 and the same hour, while
    `notes_2` and `notes_3` stayed at their previous dates (no
    useless shifting); the following rounds fired at 12:13:14 and
    12:15:14, two minutes after the copy just updated, and the three copies
    were found spaced exactly 120 s apart from each other.

## New in v0.8
- **"Sempre in primo piano" with the right button**: new entry in the
  single post-it menu. Checked, the window stays above all the others (Windows
  style `WS_EX_TOPMOST`); removing the check it becomes a normal window
  again, which can be covered and over which you can work. The choice is
  saved in the XML file (`topmost` attribute) and restored at startup; it applies
  only to the note on which it is checked, not to the others. Opening the
  note Properties does not cancel the choice.
- **Backup of the notes file every minute**: every 60 seconds notes.xml is
  copied to `notes.xml.bak` in the same folder (%APPDATA%\PostItNote).
  Before every write, if the last backup is already more than a minute old,
  the version that is about to be replaced is saved anyway. To
  recover: close the app (`PostItNote.exe --esci`), delete notes.xml
  and rename notes.xml.bak to notes.xml.
- **Default font size: 10 points** (before the
  general settings saved started from 14 and made new notes be born at 14).
  Existing notes keep their size; to change it: select the
  text → right click → "Misura", or the note Properties.
- Automatic test executed (script `_tmp\test-top.ps1`, `_tmp\probe-top.ps1`
  and switches `--top 1|0` and `--dumpmenu`): the menu with the right button of a
  note is "Proprieta... | Adatta altezza automaticamente | Adatta
  altezza al testo | -- | Sempre in primo piano | Chiudi post-it"; simulating the
  click on the entry, the window goes to `TopMost=True` and at the second click it goes back
  to `False`; read from the outside, the post-it window has the style
  `WS_EX_TOPMOST=True`, the others `False`; closed and restarted the app, the
  note saved with `topmost="1"` returns `TOPMOST=True`; the `.bak` file
  is created at startup and renewed every exactly 60 seconds (startup 13:50:08,
  backup 13:51:08; before that 13:39:52 and 13:40:52).

## New in v0.7
- **Height adaptation now also in shrinking and automatic**: while you write
  the window grows *and* shrinks by itself, without going through the menu. The empty
  lines at the bottom do not count, so with a single line the post-it shrinks
  to that line (measured: 159 px with three lines, 59 px with one line,
  dead space below the last line ~15 px). The "Adatta altezza
  automaticamente" entry in the note menu allows turning it off only on a
  single note (for example on a note you want to keep taller than the text).
- **You can go much lower**: the minimum height limit went from 100 to
  44 px and the bottom inner margin from 10 to 8 px; before the window never
  went below 100 px and below the last line an empty band remained.
- **Manual versus automatic**: while you drag an edge or a corner
  the automatic adaptation stays still, so the size you choose stays yours
  (the note can stay taller than the text). On mouse release it intervenes
  only if the text would not have space: in that case the window grows just
  enough. Measured: fake drag +80x+80 → 400x189 (no
  bounce), +120 of height → 309 kept, drag upward of
  400 px → the window goes back up to 109 px to show the three lines.
- **Magnetic windows (Edge Snapping)**: dragging a post-it, if one of its
  sides comes within 14 px of the screen edge (work area, so the
  top/side edge or the taskbar) or of the side of another post-it,
  the side snaps and the window aligns itself. It works in horizontal
  and vertical; it is turned off from the tray menu ("Finestre magnetiche") and the
  choice stays in the XML file (`snap` root attribute).
- **App exit**: when the app is closed (tray menu, logoff,
  shutdown) the notes stay in the file; before, closing the app from an
  open window, that note was removed from the record.
- Automatic test executed (script `_tmp\test-fit.ps1` and `_tmp\test-snap.ps1`):
  writing 3 lines at 320 px height 159; shrinking to 200 px it grows to 209;
  widening again it goes back to 159; replacing the text with a single line
  it goes down to 59 without manual commands. Dragging a post-it toward the left
  edge it stopped at L=0 (edge), dragging it near another
  post-it it stopped at L=600,T=200 (right side and top side of the other).

## New in v0.6
- **The window follows the text**: if what you write exceeds the available
  height the post-it grows by itself; this also applies when you shrink the
  width and the text breaks onto more lines (the automatic
  growth concerns only text and width, so it does not "push back" the manual
  vertical resizing).
- **Shrink to the text**: dragging the bottom edge (or the corner)
  the window can go down to the last written line; to shrink it
  automatically to the edge there is the menu entry "Adatta altezza al testo"
  (it measures the real lines of the text, so it also works with characters of
  different sizes in the same note).
- **Title always centered**: the title in the top strip is
  redrawn, and therefore recentered, at every width change.
- **Bold title**: in the Properties of the single note, next to the
  "Titolo" field there is the "Grassetto" checkbox (checked = bold,
  empty = normal). The value stays in the XML file (`titlebold` attribute) and
  is restored at startup.
- Automatic test executed: height 140 -> 211 writing 7 lines;
  211 -> 286 shrinking to 200 px; "Adatta altezza al testo" 286 -> 211;
  title centered to 1 px from the real center both at 320 and at 200 px;
  `titlebold="1"` saved in the file.

## New in v0.5
- Formatting menu with the right button when there is selected text:
  Font, Misura, Stile, Colore testo, Colore sfondo, Inserisci URL.
- The writing field is now a RichTextBox: each piece of text can
  have its own font, size, style, colour and background.
- Formatting and links saved in the XML file (`rtf` attribute in Base64 +
  `<link start len url>` elements); notes without formatting stay
  exactly as before (backward compatibility verified).
- "Hand" cursor when the mouse passes over linked text.
- Warning: changing the "base" font in the note
  Properties reformats the whole note, overwriting the local formats.

## New in v0.4.4
- Fixed the bug that deleted the text of the notes from the XML file when the
  app was closed: during exit the save reread the text from the
  writing box window (already being destroyed, so empty) and
  overwrote the file without text. Now the save uses the in-
  memory copy of the text, updated at every keystroke.

## Compiling (after source changes)
No SDK needed: it uses the .NET Framework compiler included in Windows.

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" `
  /nologo /codepage:65001 /target:winexe /optimize+ /out:PostItNote.exe `
  /win32icon:postit.ico /win32manifest:app.manifest `
  /resource:icons\scroll_aperta.png,PostItNote.scroll_aperta.png `
  /resource:icons\scroll_chiusa.png,PostItNote.scroll_chiusa.png `
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  /r:System.Xml.dll /r:System.Xml.Linq.dll `
  Program.cs
```

On 32-bit Windows use `Framework\v4.0.30319\csc.exe` instead of
`Framework64\v4.0.30319\csc.exe`; the source and the other flags are the same.

`app.manifest` (since v1.16.9) makes the exe DPI-aware: on screens with scaling
the program draws itself crisp instead of being stretched by Windows. If you
want the old behaviour, remove the `/win32manifest:app.manifest` flag.

`postit.ico` is the icon embedded in the executable (identical to the one in the
tray bar). If it is missing, it is regenerated with:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /out:MakeIcon.exe /r:System.Drawing.dll MakeIcon.cs
.\MakeIcon.exe postit.ico
```

The same 32-bit `Framework` compiler path can be used for `MakeIcon.cs` on a
32-bit Windows installation.

The two scroll icons (`icons\scroll_aperta.png` and `icons\scroll_chiusa.png`)
are embedded with the `/resource` flags above: they are colour images with
transparent background (see New in v1.16.6). If they are missing, the strip goes back to the fallback
hatched drawing.

### Test build (since v1.16.9)
The command-line test switches (`--new`, `--desktest`, `--dumpmenu`, `--top`,
`--testtext`, `--testfit`, `--testpaste`, `--testclose`, `--testbig`,
`--testresize`, `--testshrink`, `--droptest`)
are compiled ONLY into the test build: add `/define:DEBUG` to the command
above (and use a different `/out:`, e.g. `PostItNote_test.exe`). The
production exe does not contain them; `--esci` (graceful exit of the running
instance) is always present.

`--testclose` (since v1.16.10) opens an empty note, writes in `debug.log` where
its "x" is (position, and the pointer test on it, also when the note is rolled
up) and simulates the click: the note must close and leave the registry. Being
empty, it does not go into the history of deleted notes.

`--testbig` and `--testresize` (since v1.16.11) check that a note never moves by
itself: the first puts a note near the bottom of the screen and fills it with
much more text than the space available (the position must not change, the
bottom edge must stay on screen, the vertical scrollbar must appear); the second
leaves a note open 20 seconds so its bottom edge can be dragged far below the
screen (the height must stop at the edge of the screen). Both close their note
without leaving any trace.

## Running
Double click on `PostItNote.exe` (the app stays in the tray bar).

## Possible next steps
- Reminders with date/time and task completion bar.
- **Restore a daily copy from the menu**, choosing the date from a
  list: today it is done by hand (close the app with `PostItNote.exe --esci`,
  rename `notes_giorno-AAAAMMGG.xml` to `notes.xml`, restart).
- Export of the notes as plain text (or printing), to have an archive
  outside the `%APPDATA%` folder.

## AI-Assisted Development

PostItNote was developed with the assistance of Artificial Intelligence (AI).

AI tools were used to support software design, source code generation, debugging, and documentation.

## License

PostItNote is released under the Apache License, Version 2.0.

See the [LICENSE](LICENSE) file for the full license text.