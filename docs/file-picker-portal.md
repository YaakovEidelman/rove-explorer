# The Linux default-app claim

On Linux, Rove can become the system default for two separate things:

- The "Open File" and "Save File" dialogs other apps show — GTK, Qt,
  Flatpaks, anything that goes through `xdg-desktop-portal` — can open as
  Rove instead of GTK's or KDE's own picker.
- The default handler for `inode/directory`, which is what "Show in Folder"
  (Chrome downloads, most file-open buttons) and plain `xdg-open` on a
  directory use to decide which file manager to launch.

Windows has nothing like either; it is not touched by any of this document.

Three pieces make this work:

- `rove-portal`, a small headless program that speaks the
  `org.freedesktop.impl.portal.FileChooser` D-Bus interface and, when asked,
  opens `rove --picker` (see `docs/keybindings.md`) to do the actual picking.
- `xdg-desktop-portal` itself, which decides which installed backend
  implements which interface, and has to be told rove-portal exists and
  should be the one handling `FileChooser`.
- `~/.config/mimeapps.list`, the file every XDG-compliant desktop and
  `xdg-open` read to find the default app for a mime type — Rove's claim
  sets its `inode/directory` entry.

## Which apps this reaches

Rove can only answer apps that ask the desktop for a file dialog instead of
drawing their own:

- **Chrome, Chromium and Electron apps** (VS Code, Slack, ...) ask the portal
  whenever it is available.
- **GTK 4 apps** ask the portal by default.
- **Qt apps** ask it when their platform theme does. On Omarchy, qtengine's
  `dialogTheme` is `xdgdesktopportal`, so they do.
- **GTK 3 apps, Firefox among them**, only ask it when `GTK_USE_PORTAL=1` is
  set. Claiming the default sets it (see below), so they ask too.
- **Apps with their own built-in dialogs** (LibreOffice, JetBrains IDEs,
  Blender, Steam, ...) never ask anyone, so nothing outside the app can
  replace their dialogs.

## What happens automatically, and what doesn't

Every launch, Rove copies `rove-portal` into `~/.local/lib/rove/` alongside
itself (see `docs/installing.md`) and writes the two files that tell
`xdg-desktop-portal` rove-portal exists and can handle `FileChooser`. This
only advertises that Rove is *available* as a backend — it never by itself
makes Rove the preferred one, and `rove-portal` does not touch preferences
either when `xdg-desktop-portal` activates it on demand.

Claiming the defaults only ever happens two ways:

1. **The first-run ask.** The first time Rove's main window opens and it
   finds the defaults not already pointed at Rove, it asks once, in a
   confirm dialog, whether to become the default for all of them. Answering
   no still records that it asked — it will not ask again.
2. **The Settings row**, at any time after that — see below.

## How the claim stays safe

Each default lives in a file other things (the desktop, its updates, the
user) also write to, so Rove edits only its own line in each file and
records what that line said before:

- **File dialogs.** `xdg-desktop-portal` reads exactly one config file: the
  first it finds, folder by folder from `~/.config/xdg-desktop-portal` down
  to `/usr/share/xdg-desktop-portal`, trying `<desktop>-portals.conf`
  (`hyprland-portals.conf`) before `portals.conf` in each. Rove finds that
  file the same way. If it is already in `~/.config`, Rove changes only its
  `org.freedesktop.impl.portal.FileChooser=` line, so `default=`, the Secret
  portal, screen sharing and everything else configured there keep working.
  If the file in effect is a system one, Rove first copies it to
  `~/.config/xdg-desktop-portal/<desktop>-portals.conf`, because a new user
  file replaces the system one entirely. The new value puts Rove first and
  keeps whatever handled dialogs before after it (`Rove;folio;gtk`), so
  dialogs still open if Rove is ever removed without giving the default back.
- **Folders.** `xdg-open` and GLib take the first `inode/directory` default
  they find, checking `~/.config/<desktop>-mimeapps.list` and
  `~/.config/mimeapps.list` before the system lists. Rove changes that one
  line in whichever of the user files has it (or `~/.config/mimeapps.list`),
  again keeping the previous default after it (`rove.desktop;folio.desktop;`).
- **GTK 3 apps.** Rove writes `~/.config/environment.d/60-rove-file-dialogs.conf`
  with `GTK_USE_PORTAL=1`, which applies from the next login, and sets it in
  the running session (through `dbus-update-activation-environment` /
  `systemctl --user`) for apps launched from then on. Apps that were
  already open keep their old dialogs until restarted. If the user has set
  `GTK_USE_PORTAL` themselves, Rove leaves it alone.

Symlinked config files (dotfile managers) stay links: Rove writes through
them to the file they point at.

Giving the defaults back undoes exactly those changes: Rove's line goes
back to what it was before (or is removed if there was none), a config file
Rove copied is deleted if nobody has edited it since, and Rove's
`environment.d` file is removed. If something else has taken a default
since — an Omarchy update that sets its own file chooser, say — that
choice is left alone.

The Settings row shows what is actually in effect rather than what Rove
remembers doing, so it shows the change if something else takes a
default back later.

## Settings

Rove's Settings screen has a "Default for opening files and folders" row
showing the current state: `Not installed`, `Rove`, `Partly Rove` (one of
the two defaults points at Rove, the other doesn't), or `Owned by something
else`. Activating it (Enter/Space, same as any other setting) gives
everything back if it shows `Rove`, and otherwise claims whatever isn't
Rove's yet.

Uninstalling Rove (`rove --uninstall`, see `docs/installing.md`) also gives
back the claim if Rove is the one holding it.

## `org.freedesktop.FileManager1`

Some desktops (GNOME among them) resolve "Show in Folder" via the
`org.freedesktop.FileManager1` D-Bus interface before ever consulting
`mimeapps.list`, and Nautilus registers that interface itself. Claiming the
`inode/directory` default alone fixes `xdg-open` and anything that reads
`mimeapps.list` directly, but does nothing for a caller (Chrome's downloads
panel, for one) that goes straight to `FileManager1`.

Claiming the default-file-manager role (the same Settings row and first-run
ask as above) also installs a D-Bus service file for
`org.freedesktop.FileManager1`, alongside `rove-portal`'s existing
`FileChooser` one — same file, same claim/revert lifecycle, same
`~/.local/share/dbus-1/services` precedence trick. `rove-portal` implements
`ShowFolders` by launching `rove` at the folder, and
`ShowItems`/`ShowItemProperties` by launching `rove --select ITEM`, which
opens the item's folder with the item highlighted. rove-portal only answers
`FileManager1` while that service file exists — that is, while Rove is the
default file manager — so starting it for a file dialog never takes Show in
Folder from a file manager the user chose.

### Known gap

D-Bus only activates a service file for a name when nobody currently owns
it. If another file manager (Nautilus, most commonly) is already running
and already holds `org.freedesktop.FileManager1` — because it was opened
this session, or a desktop's "show icons on the desktop" feature keeps it
resident — Rove's service file is never consulted, and the request goes to
whichever process already answers to that name. Claiming the default therefore stops
whichever other process holds the name at that moment (on Omarchy, Folio's
background `--file-manager-service`), after the confirm dialog says so;
the next Show in Folder then starts rove-portal from the user service file,
which takes precedence over the system one. If that other file manager is
started again later and grabs the name first, it answers Show in Folder
for as long as it keeps running.

## Known limitations

The picker window isn't pinned above the window that asked for it on
Wayland — it works, but it can end up behind the calling app. This is a gap
in Avalonia.Wayland, not something Rove's own code can currently work around;
see the top of `src/Rove.Portal/TODO.md` for the details. It works correctly
on X11.
