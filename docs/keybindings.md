# Keybindings

Rove ships with a full set of keys built in. You only need this file if you
want to change some of them.

## Where the file goes

`$XDG_CONFIG_HOME/rove/keybindings.json`, or `~/.config/rove/keybindings.json`.

If the file isn't there, Rove uses its defaults and says nothing. Rove reads
it once, at startup — restart the app after editing.

If something in the file can't be used (a key it doesn't recognise, a command
that doesn't exist), Rove keeps the rest and shows one line in the status bar
telling you what it skipped.

## What goes in it

One line per command you want to change, command on the left, key on the right:

```json
{
  // Comments and trailing commas are fine.
  "content.move_down": "ctrl+j",
  "content.move_up": "ctrl+k",
  "content.delete": null
}
```

- A command you list **gets** the key you gave it, wherever it already works.
- A command you don't list keeps its default key. You only write down what you change.
- `null` (or `""`) **unbinds** the command completely, so it does nothing at all.
- To put a command on two keys at once, list them together:
  `"content.move_down": ["ctrl+j", "j"]`.

You don't need to know which mode a command lives in — Rove already does, and
moves the command wherever it currently works. See "Commands that live in
more than one place" below for the rare case where that's not enough.

### Giving a command a new key moves it

When you point a command at a key, that command **moves there**: whatever
else used that key by default steps aside, in whichever mode(s) the command
lives in. The example above puts "move down" on `ctrl+j`, so plain `j` no
longer moves down — which is the whole point of moving it.

Only the command you named is affected. Everything you didn't mention keeps
its keys exactly as they were.

### Commands that live in more than one place

Almost every command only works in one mode — `browse`, the file list, for
nearly everything — so you never have to think about modes at all.

A handful of commands (moving up/down, for instance) work in more than one
mode, each with its own default key, because the same physical key can mean
something else there — `j` moves down in the file list, but types the letter
"j" in a search box. Naming a command the normal way changes it everywhere
it already works. To change just one of those places instead, or to give a
brand new key to a command that has no key by default, say which mode you
mean:

```json
{
  "content.move_up": { "mode": "browse", "key": "ctrl+shift+k" },
  "app.toggle_theme": { "mode": "browse", "key": "ctrl+shift+t" }
}
```

`"key"` here takes the same shapes as everywhere else: one key, a list of
keys, or `null`/left out to unbind.

### Modes

A mode is whatever surface is currently in front of you. You only need one of
these names for the `"mode"` form above.

| Mode            | When it applies             |
| --------------- | --------------------------- |
| `browse`        | the file list                |
| `palette`       | the command palette overlay  |
| `localsearch`   | the filter box               |
| `globalsearch`  | the deep-search overlay      |
| `renameitem`    | the inline rename box        |
| `createitem`    | the new file/folder input    |
| `editpath`      | the path box at the top      |
| `pathcompletion` | the Tab completions under the path box |
| `confirm`       | the confirm bar              |
| `conflict`      | the "name already taken" card |
| `prompt`        | the question box (server address, user, password) |
| `properties`    | the properties card          |
| `resizecolumns` | the column-width bar         |
| `bookmarks`     | the bookmark list            |
| `addbookmark`   | typing a path to bookmark    |
| `addbookmarkcompletion` | the Tab completions under that path box |
| `servers`       | the server list               |
| `serverform`    | typing in the new/edit server form |
| `serverformoption` | on a switch in that form   |
| `settings`      | the settings list             |
| `settingschoice` | the pop-up list of options for one setting |
| `themeeditor`   | the custom color list        |
| `themeeditorfield` | typing a hex color for one row |
| `pickersavename` | the file-name box of a Save dialog (picker only) |

### Writing a key

Modifiers first, joined with `+`, then the key: `ctrl+shift+p`, `alt+enter`,
`j`, `/`, `0`, `f5`.

Modifiers are `ctrl`, `alt`, `shift`, and `meta` (also spelled `win`, `super`,
`cmd`). Named keys: `space`, `enter`, `esc`, `tab`, `backspace`, `delete`,
`up`, `down`, `left`, `right`, `home`, `end`, `pageup`, `pagedown`, `insert`,
and `f1`–`f12`. Punctuation is written as itself: `/`, `.`, `,`, `-`, `=`,
`[`, `]`, `;`, `'`, `` ` ``, `\`.

## Commands

### Moving around

| Command                  | What it does              |
| ------------------------ | ------------------------- |
| `content.move_up`        | Move up                   |
| `content.move_down`      | Move down                 |
| `content.move_top`       | Jump to top               |
| `content.move_bottom`    | Jump to bottom            |
| `content.get_item`       | Open the highlighted item |
| `content.go_up_dir`      | Go up one directory       |
| `content.left`           | List view: go up a directory. Icon view: move left |
| `content.right`          | List view: open the highlighted item. Icon view: move right |
| `content.edit_path`      | Edit the path at the top  |
| `content.edit_path_apply` | Go to the typed path     |
| `content.edit_path_cancel` | Leave the path alone    |
| `content.path_complete`  | Complete the typed path   |
| `content.path_complete_up` | Completions: move up    |
| `content.path_complete_down` | Completions: move down |
| `content.path_complete_dismiss` | Completions: close the list |
| `nav.drives`             | Go to drive…              |
| `nav.servers`            | Open the server list (`Ctrl+G`) |
| `nav.connect_server`     | Open the server list on a new server form |
| `servers.move_up`        | Servers: move up          |
| `servers.move_down`      | Servers: move down        |
| `servers.execute`        | Servers: connect to selected (`Enter`) |
| `servers.edit`           | Servers: edit selected (`Ctrl+E`) |
| `servers.disconnect`     | Servers: disconnect selected (`Ctrl+X`) |
| `servers.forget`         | Servers: forget selected (`Ctrl+D`) |
| `servers.form_next`      | Server form: next field (`Tab`) |
| `servers.form_previous`  | Server form: previous field (`Shift+Tab`) |
| `servers.form_toggle`    | Server form: flip a switch (`Space`) |
| `servers.form_apply`     | Server form: connect, or save an edit (`Enter`) |
| `servers.form_cancel`    | Server form: back to the list (`Esc`) |
| `content.open_with`      | Open the highlighted file with a chosen app |
| `content.open_terminal`  | Open a terminal in the current folder |
| `nav.trash`              | Go to the trash           |
| `bookmark.toggle`        | Bookmark / remove bookmark |
| `bookmark.show`          | Open the bookmark list    |
| `bookmark.move_up`       | Bookmarks: move up        |
| `bookmark.move_down`     | Bookmarks: move down      |
| `bookmark.execute`       | Bookmarks: go to selected |
| `bookmark.remove`        | Bookmarks: forget selected |
| `bookmark.add_apply`     | Bookmarks: add the typed path |
| `bookmark.add_cancel`    | Bookmarks: cancel adding a path |
| `bookmark.add_path_complete` | Bookmarks: complete the typed path |
| `bookmark.add_path_complete_up` | Bookmarks: completions move up |
| `bookmark.add_path_complete_down` | Bookmarks: completions move down |
| `bookmark.add_path_complete_dismiss` | Bookmarks: close the completions list |
| `bookmark.reorder_up`    | Bookmarks: move the selected bookmark up |
| `bookmark.reorder_down`  | Bookmarks: move the selected bookmark down |
| `bookmark.go:0` … `:8`   | Go straight to bookmark 1-9 |

`content.edit_path` opens the path at the top as a text box holding where
you are. It takes anything a shell would: an absolute path, one relative to
where you are, `~`, or an environment variable (`$HOME`). Type a file rather than a folder and Rove opens the folder around
it with that file highlighted.

`Tab` in that box completes what you have typed against what is really in the
folder, the way a shell does. One match is filled in outright; several carry
the text as far as they all agree and drop a list out below. While the list is
showing, `Ctrl+N` moves down it and `Ctrl+P` moves up. Each name you land on is
filled into the path box, so `Enter` always goes to what the box holds. `Tab`
keeps completing from what is in the box, and `Esc` closes the list without
leaving the path box. Completing a folder leaves the separator on the end, so
`Tab` again carries on inside it.

### Drives, phones and servers

USB drives and disks come straight from UDisks, the system disk service (`udisks2` and `polkit`).
Phones and servers go through `gio`, the same GNOME tool Nautilus and Thunar use, so those need
GLib and gvfs. `g` ("Go to Drive…") lists drives, phones and images next to the normal drives,
one row per drive. Servers are not in it; they have their own tab (see below). Typing filters the
list by name. Picking a USB drive, disk, phone or image opens a
second list of what you can do with it ("Go to", "Unmount", "Eject", "Format…"), and `Esc` steps
back to the drives. Picking a normal drive goes straight there. The same actions are also in the
command palette by full name, like "Unmount USB 1: STICK":

- **USB drives and disks that aren't mounted yet.** "Open USB 1: STICK" mounts one and goes there.
  An encrypted (LUKS) drive asks for its passphrase first.
- **Phones and cameras** plugged in over USB (MTP). "Open Phone …" does the same. A phone shares
  nothing until it's unlocked and you tap Allow (or pick File transfer), so if it opens empty,
  Rove says so.
- **Disk images.** An `.iso` or other image opened with the system's disk image mounter shows up
  as "Image omarchy.iso (LABEL)". "Detach" unmounts it and lets the image file go.
- **Mounted USB drives.** "Go to USB 1: STICK", "Unmount USB 1: STICK" and "Eject USB 1: STICK".
  Unmount keeps the drive in the list so "Open" brings it back. Eject, like in other file
  managers, also unmounts the drive's other parts, locks it if it's encrypted, and powers it off,
  so it's safe to pull. It comes back when you plug it in again.
- **Formatting.** "Format USB 1: STICK…" picks a file system (exFAT, FAT32, NTFS or ext4; only the
  ones this system has tools for are shown), asks for a name, and warns before erasing anything.
  It wipes the whole stick and makes one partition that fills it, so a stick flashed with an
  installer (like an Omarchy ISO) comes back to its full size.
  The drive keeps its number.
- **Missing tools.** If UDisks or `gio` isn't installed, "Set up USB drives" or "Set up phones and
  servers" shows up instead. Desktops like GNOME and KDE include both; a bare Arch install doesn't.
  On Arch, Debian/Ubuntu, Fedora and openSUSE (and distros based on them), it offers to open a
  terminal and run the install (`sudo pacman -S --needed udisks2 polkit` on Arch), so you see the
  packages and type your password there. Once UDisks is in, your drives show up without a restart.
  On read-only systems (Silverblue, SteamOS, Flatpak) or other distros, it just says what to
  install.

A USB drive is named by its model, with the volume name after it: `USB 1: SanDisk 3.2Gen1
(ARCH_202605)`. Each drive gets a number that it keeps: plug the
same stick in next week and it's still `USB 1`. Numbers are saved in `drive-numbers.txt` in Rove's
state folder.
Inside a drive, the path bar and tab show its name (`USB 1: STICK › photos`) instead of the
`/run/media/…` folder it's mounted on. Phones and servers are shown by name the same way.

The drive list updates on its own when something is plugged in or removed.

### Servers

`Ctrl+G` ("Servers…") opens the Servers tab, one of the tabs in the palette card. It lists your
saved servers, plus any server that is connected right now. Connected ones say so. Typing narrows
the list. `Enter` connects and goes there, `Ctrl+E` edits a saved server, `Ctrl+X` disconnects, and
`Ctrl+D` forgets it (and its saved password).

"Connect to a new server…" at the top opens a form: address, user, password, a name, and two
switches, "Remember this server" and "Save the password in the keyring". `Tab` moves between the
fields, `Space` flips a switch, `Enter` connects, and `Esc` goes back to the list. The user and
password are optional; leave them empty and Rove asks if the server wants them. The server is only
saved once the connection works. Editing a saved server saves the changes without connecting.

The two switches start from the "Servers" section of Settings: "Remember new servers" (on by
default) and "Save server passwords in the keyring" (off by default). Saved servers live in
`servers.json` next to `bookmarks.json`, without passwords. Passwords only go in the system keyring
(GNOME Keyring, KWallet or anything else that speaks the Secret Service), and only if you turn that
on.

You can also type an address straight into the path bar (`Ctrl+L`). Any gvfs address works:
`sftp://me@host/folder` (or `ssh://`), `smb://nas/share`, `ftp://`, `ftps://`, `nfs://`,
`dav://`/`davs://` (WebDAV) and `afp://`. Without a user in the address, Rove tries an anonymous
login first. When a server wants a user or password, or asks you to trust an unknown SSH host key,
Rove asks in a box. `Esc` gives up.

Connecting to servers is Linux-only for now.

### Open Terminal Here

`content.open_terminal` ("Open Terminal Here" in the command palette) opens a terminal in the
folder you are looking at. On Linux it uses the program named in the `TERMINAL` environment
variable, then `xdg-terminal-exec`, `x-terminal-emulator`, and a list of common terminals
(ghostty, kitty, alacritty, foot, wezterm, gnome-terminal, konsole, xfce4-terminal, tilix,
xterm). It does not work
inside a zip or the trash.

### Open With

`content.open_with` ("Open With…" in the command palette) works on the highlighted file. It lists only the apps the system says can open that kind of file, the default first. The
last entry, "Other apps…", lists every installed app that takes a file, for when the right one
is not registered for the type. Choosing an app opens the file with it. It works on files only — with a folder highlighted, it shows greyed out in the
command palette and cannot be chosen.

When `Enter` opens a file and nothing on the system is set up to open it, Rove puts up the
same app list instead of only saying so.

`Enter` on a compiled program with its execute bit set (an ELF binary, an AppImage) runs it,
the way Nautilus does, from the folder it sits in. Scripts are not run; they open in
whatever opens text.

### Finding things

| Command              | What it does           |
| -------------------- | ---------------------- |
| `content.search_local` | Filter this folder   |
| `search.global`      | Search from here (deep) |
| `search.move_up`     | Search: move up        |
| `search.move_down`   | Search: move down      |
| `search.execute`     | Search: open selected  |
| `palette.toggle`     | Command palette        |
| `palette.move_up`    | Palette: move up       |
| `palette.move_down`  | Palette: move down     |
| `palette.execute`    | Palette: run selected  |
| `palette.back`       | Palette: back one list, or close (`Esc`) |
| `quickaccess.next_tab` | Commands/Search/Bookmarks/Servers/Settings: next tab |
| `quickaccess.previous_tab` | Commands/Search/Bookmarks/Servers/Settings: previous tab |

The command palette, deep search, bookmark list, server list, and settings share one card
on screen — whichever one you opened decides what's showing, and `Tab` /
`Shift+Tab` move to the next or previous of the five without closing the
card.

### The command palette

Every entry has a category (File, Navigation, View, Search, Bookmarks, Tabs,
App). With the search box empty, entries are shown under a heading for their
category, in a fixed order within it — not alphabetical — and the last few
commands you ran show first, under a "Recent" heading of their own.

Typing searches the title, the category, and a handful of keywords per
command (so "trash" finds "Delete", and "remove" finds "Put Back") — the
words can be typed in any order, so "new tab" and "tab new" both find
"New Tab". Matched letters in the title are highlighted.

A command that can't do anything right now — "Put Back" outside the trash,
"Extract Archive Here" without an archive selected — is left out of the list
rather than shown disabled.

### Settings

| Command                          | What it does                       |
| --------------------------------- | ----------------------------------- |
| `app.settings`                    | Open/close settings                |
| `settings.move_up`                | Settings: move up                  |
| `settings.move_down`              | Settings: move down                |
| `settings.next_section`           | Settings: next section (`l`)       |
| `settings.previous_section`       | Settings: previous section (`h`)   |
| `settings.activate`               | Settings: change the selected row  |
| `settings.choice_move_up`         | Option list: move up               |
| `settings.choice_move_down`       | Option list: move down             |
| `settings.choice_pick`            | Option list: pick the option (`Enter`) |
| `settings.choice_cancel`          | Option list: close without changing (`Esc`) |
| `settings.theme_editor_move_up`   | Custom colors: move up             |
| `settings.theme_editor_move_down` | Custom colors: move down           |
| `settings.theme_editor_activate`  | Custom colors: edit/toggle the selected row |
| `settings.theme_editor_close`     | Custom colors: back to settings (`Esc`) |
| `settings.theme_editor_apply_field` | Custom colors: apply the typed hex |
| `settings.theme_editor_cancel_field` | Custom colors: cancel the edit  |

Settings is grouped into sections (Appearance, Behavior, Servers, Updates, and — on Linux —
Integration).
`h`/`l` (or `Left`/`Right`) switch sections; `j`/`k` move within the current one, same as
everywhere else. Each setting takes effect and saves the moment you change it — there is no
separate save step.

On/off rows flip with `Enter` or `Space`. Rows with more than two options (Theme, Default view)
open a small list instead: `j`/`k` move, `Enter` picks, `Esc` closes without changing anything.
Moving through the Theme list previews each theme; `Esc` puts the old one back. Default view can
be List or Small, Medium or Large icons.

"Edit custom colors…" (in Appearance) opens the custom color editor on top of the settings card,
switching the active theme to Custom so you see every change live. `j`/`k` move through the list;
`Enter` toggles the "Base" (Light/Dark) row, or starts editing a color row. The `#` is fixed in
place, so type just the six hex digits (`2f6fde`) — or click and drag the R/G/B sliders shown
below the row, which stay in sync with the typed digits either way. `Enter` applies the value —
an invalid one is rejected with a message in the status bar and leaves the box open — and `Esc`
cancels the one field, or backs out of the editor to the settings list if nothing is being typed.
Colors are saved to `theme.json` in the same config folder as `keybindings.json` (see the table
at the top of this file) as you edit them.

### Acting on files

| Command                     | What it does                 |
| --------------------------- | ---------------------------- |
| `content.toggle_mark`       | Mark / unmark item           |
| `content.clear_marks`       | Clear all marks              |
| `content.select_all`        | Mark every item in the folder |
| `content.toggle_hidden`     | Show / hide hidden items     |
| `content.copy`              | Copy items                   |
| `content.cut`               | Cut items                    |
| `content.paste`             | Paste items                  |
| `content.copy_path`         | Copy full path               |
| `content.duplicate`         | Duplicate items, next to themselves |
| `content.move_to`           | Move To… (stage a move, same as Cut) |
| `content.copy_to`           | Copy To… (stage a copy, same as Copy) |
| `content.extract`           | Extract an archive here (zip, tar, tar.gz) |
| `content.compress`          | Compress to a zip            |
| `content.compress_tar_gz`   | Compress to a tar.gz         |
| `content.delete`            | Delete (Trash) |
| `content.delete_permanent`  | Delete permanently           |
| `content.restore_trashed`   | Put back, out of the trash   |
| `content.restore_all_trashed` | Put everything back, out of the trash |
| `content.empty_trash`       | Empty the trash               |
| `content.rename`            | Rename item                  |
| `content.rename_apply`      | Apply the rename             |
| `content.create_file`       | New file                     |
| `content.create_folder`     | New folder                   |
| `content.create_apply`      | Apply the create             |
| `content.create_cancel`     | Cancel the create            |
| `content.cancel_operation`  | Cancel a running copy/move/delete |
| `content.undo`              | Undo the last action         |
| `content.properties`        | Properties of the highlighted item (`Alt+Enter`) |
| `content.toggle_executable` | Let files run as a program, or stop them |
| `properties.move_up`        | Properties: move up (`k`)     |
| `properties.move_down`      | Properties: move down (`j`)   |
| `properties.next`           | Properties: next option (`l`/`Enter`/`Space`) |
| `properties.previous`       | Properties: previous option (`h`) |
| `properties.close`          | Properties: close (`Esc`)     |
| `confirm.accept`            | Confirm: yes (`y`)            |
| `confirm.cancel`            | Confirm: no (`n`/`Esc`)       |
| `confirm.select`            | Confirm: run the highlighted button (`Enter`) |
| `confirm.move_left`         | Confirm: highlight Cancel (`h`) |
| `confirm.move_right`        | Confirm: highlight Confirm (`l`) |
| `conflict.replace`          | Name conflict: replace, or merge a folder (`r`) |
| `conflict.skip`             | Name conflict: skip this item (`s`) |
| `conflict.keep_both`        | Name conflict: keep both, new name `name (2).ext` (`k`) |
| `conflict.toggle_all`       | Name conflict: apply the answer to all remaining (`a`/`Space`) |
| `conflict.cancel`           | Name conflict: cancel the whole transfer (`Esc`/`n`) |
| `prompt.apply`              | Question box: submit (`Enter`) |
| `prompt.cancel`             | Question box: cancel (`Esc`)   |

`content.toggle_mark` (`v`) marks or unmarks one item at a time, wherever the
highlight is — mark item 1, jump to item 5, mark that too, and both stay
marked even though nothing in between is. `content.select_all` (`Ctrl+A`)
marks every item in the folder in one go.

`content.toggle_hidden` (`.`) shows the items the system keeps out of the way
— dot-files. It stays on until you
turn it off, in every folder, and the status bar says so while it is. Files
the OS marks as its own are never listed either way.

`content.undo` walks back the last twenty actions, one press per action: a
rename goes back to the old name, a paste is taken back off the destination,
a cut-and-paste goes home, and a delete comes back out of the trash. A permanent delete is the one thing it cannot undo —
that is what makes it permanent. Undoing a new file or folder only removes it
while it is still empty; once you have put something in it, it is yours.

`content.properties` (`Alt+Enter`, or "Properties…" in the palette) opens a card for the
highlighted item: where it is, its size (for a folder, everything inside it), the dates, the owner
and group, and its permissions. Below that is an "Access" list you can change. It has
one row each for the owner, the group and everyone else: `l` (or `Enter`/`Space`) steps to the
next level and `h` to the one before. A file goes None → Read-only → Read and write. A folder goes
None → List files only → Access files → Create and delete files. Files also get an "Allow running
as a program" switch. Each change is saved
right away. If you don't own the item, Rove says so and nothing changes. It doesn't work inside
an archive or in administrator view.

`content.toggle_executable` ("Toggle Executable", palette only) does the same as that switch for
the highlighted or marked files in one go. If they can all already run, it turns that off;
otherwise it turns it on. Folders are skipped. Linux only.

`content.duplicate` (`Ctrl+D`) copies the highlighted or marked items into the
same folder they're already in, next to themselves, under an auto-generated
name — `report.txt` becomes `report (copy).txt`, then `report (copy 2).txt`,
and so on; a folder named `Notes` becomes `Notes (copy)` the same way. It
does not work inside an archive, the trash, or administrator view.

`content.move_to` (`Shift+X`) and `content.copy_to` (`Shift+Y`) stage the highlighted or marked
items for a move or a copy and exist as their own palette entries ("Move To…"/"Copy To…") so the
two-step "stage it, then walk to where it goes" flow is easy to find by name. While something is
staged, an accent-colored bar appears under the path bar naming what's staged and how many items,
and stays up across navigation so it can't be forgotten mid-move. `content.paste` (`P`) drops it in
whatever folder you're standing in. `content.escape` (`Esc`) cancels the staged transfer, but only
once there are no marks or an open filter left to clear first — so backing out of a filter box with
`Esc` while something is staged doesn't also lose the staged items.

`content.move_to` stages the same way `content.cut` does — a move can only land once, so both
always clear themselves the moment `content.paste` succeeds. `content.copy_to` is a one-shot
version of `content.copy`: it stages a copy that clears itself after the first successful paste,
where plain `content.copy` (`Y`) leaves the clipboard staged so the same items can be pasted into
several folders in a row without copying again each time.

`nav.trash` walks into the trash on Linux. The path bar shows it as "Trash"
rather than the real folder it lives at, and most verbs that write — rename,
cut, paste, new file/folder, compress, extract, and plain delete — are
refused there, same idea as inside an archive. Looking around, marking, and
copying still work, and so does putting things back or deleting them for
good, since that is what the trash is for. `content.restore_trashed` puts
the highlighted or marked items back where they were deleted from, reading
the record the trash keeps of each; `content.restore_all_trashed` does the
same for everything in the trash, regardless of how deep you have browsed
into it. `content.empty_trash` permanently deletes everything in the trash,
after confirming — the same one-way trip as `content.delete_permanent`.

`bookmark.toggle` (`b`) keeps the highlighted item — or, in an empty folder,
the folder you are standing in — and pressing it again on the same thing
forgets it. There is no bookmark bar anywhere: the list only exists while
`bookmark.show` (`B`, or "Bookmarks…" in the palette) has it on screen, where
typing narrows it, Ctrl+N and Ctrl+P move through it, Enter goes, and Ctrl+D
forgets the one under the highlight.

The first nine bookmarks also answer to Ctrl+1 through Ctrl+9, from anywhere.
The key belongs to the position rather than to the bookmark, so a tenth
bookmark simply has no key until something ahead of it is forgotten. A
bookmarked folder opens; a bookmarked file puts you in the folder holding it,
with the file under the highlight.

`Ctrl+Shift+N` and `Ctrl+Shift+P` (or `Ctrl+Shift+Down`/`Ctrl+Shift+Up`) move
the highlighted bookmark itself, rather than the highlight, one place down or
up the list — this is how you change which of Ctrl+1 through Ctrl+9 a
bookmark answers to, since the key follows position rather than the
bookmark.

The bookmark list always has an "Add a bookmark by path…" row pinned at the
top. `Enter` on it opens a text box that works like the path box at the top
of the window: type any path (`~`, an environment variable, or a plain
absolute path all work), `Tab` completes it against what is really on disk
the same way, and `Enter` bookmarks whatever the box holds. `Esc` cancels —
first closing the completion list if one is open, same as the path box.
This is the only way to bookmark a folder you cannot get `bookmark.toggle`
to land on directly, such as `/` once something inside it is highlighted.

### Columns

| Command                        | What it does           |
| ------------------------------ | ---------------------- |
| `content.resize_columns`       | Open the width bar     |
| `content.column_next`          | Next column            |
| `content.column_prev`          | Previous column        |
| `content.column_grow`          | Wider                  |
| `content.column_shrink`        | Narrower               |
| `content.column_grow_large`    | Much wider             |
| `content.column_shrink_large`  | Much narrower          |
| `content.column_reset`         | Reset width            |

### View

| Command                     | What it does                          |
| ---------------------------- | -------------------------------------- |
| `content.toggle_view`        | Cycle: list → small icons → medium → large → list |
| `content.toggle_group_by_date` | Group by date when sorted by date modified |

`content.toggle_group_by_date` (palette-only, like the sort commands) splits the list view into
date headings — Today, Yesterday, Earlier This Week, Last Week, Earlier This Month, Last Month,
Earlier This Year, Last Year, then by calendar year — whenever the folder is sorted by date
modified. It does nothing while sorted by name, type, or size, and it does nothing in icon view.
It starts on, and the Downloads folder sorts by date modified by default, so a fresh Downloads
folder already shows the date headings; "Group by date when sorted by date modified" in Settings
changes the default for new tabs.

`content.toggle_view` (`i`) is the one key for all of it: press it again to
step to the next size, and once more past the largest to land back on the
list. In icon view, `hjkl` move through the grid like arrow keys instead of
opening or navigating — `j`/`k` skip a whole row and stop at the top or
bottom rather than wrapping, `h`/`l` step one item left or right. `Enter`
still opens the highlighted item and `Backspace` still goes up a directory,
in both views.

Column widths and sorting only apply to the list view. In icon view the width
bar won't open, the sort commands do nothing, and switching to icon view
closes the width bar if it was up.

### Locked folders (Linux)

When a folder says "Access denied", Rove shows the standard polkit password dialog and then
lists the folder as root through a helper started with `pkexec`. The helper stays up for the rest
of the session, so you type the password once; folders that need it open with no more questions.
The tab shows a red ADMIN mark next to its name while it is in this view.

The preview pane works here, and `Enter` on a file opens it. You can't read a root-only file
yourself, so the helper makes a read-only copy in a private folder (`$XDG_RUNTIME_DIR`, else the
temp folder) and the copy is what opens. Rove says so in the status bar, and changes to the copy
are not saved to the original. Copies are deleted when Rove closes; preview copies right away.

This view is read-only for now: delete, rename, new file/folder, cut, copy, paste, extract and
compress are refused. Going to a folder you can read normally leaves the view. It needs `pkexec`
and a running polkit agent, and only exists on Linux.

### Tabs

| Command          | What it does                     |
| ---------------- | -------------------------------- |
| `tab.new`        | New tab, on the same folder      |
| `tab.open_here`  | Open the highlighted folder in a new tab |
| `tab.close`      | Close the tab in front — the last one closes Rove |
| `tab.next`       | Next tab                         |
| `tab.previous`   | Previous tab                     |
| `tab.go:0` … `:8` | Go straight to tab 1-9          |

### App

| Command              | What it does            |
| -------------------- | ----------------------- |
| `app.toggle_preview` | Toggle the preview pane |
| `app.toggle_theme`   | Toggle light/dark       |
| `app.update_now`     | Check for updates now   |
| `app.close`          | Quit Rove               |

### Name conflicts

Pasting, dropping, Move to and Copy to ask when a name is already taken at the destination: Replace
(Merge for a folder onto a folder: files with the same name are overwritten, everything else stays),
Skip, Keep both, with an "apply to all remaining" switch. Copying into the folder the items came from
just makes `name (2).ext` copies without asking; cutting and pasting there does nothing. A replace or
merge cannot be undone; the other outcomes can.

### Mouse

The mouse does what any file manager does, and every menu entry runs the same command as its key
(the shortcut is shown beside it, looked up from your keymap).

- Click selects; Ctrl+click toggles a mark; Shift+click selects a range; Ctrl+Shift+click adds a range.
  Double-click opens. Click empty space to clear; drag from empty space for a rubber band.
- Middle-click a folder opens it in a new tab; middle-click a tab closes it. Mouse back/forward buttons go back/forward.
- Right-click an item or empty space for the context menu. Esc closes it.
- Column headers: click to sort (again to reverse), drag the edge to resize, double-click the edge to reset.
- Path bar: click a segment to go there, click empty space to type a path.
- Overlays: click a row to select it, double-click (single click in the palette and settings) to run it,
  click outside to close it like `Esc`.
- Drag items out to other apps, or in from them. Dropping on a folder, tab or path segment puts the items
  there: same filesystem moves, another filesystem copies, Ctrl forces copy, Shift forces move,
  Ctrl+Shift makes symlinks. In the picker, dropping a file on an open dialog chooses it.

### Picker

`rove --picker` opens a stripped-down window — file list, breadcrumbs,
navigation, no tabs, no command palette — used by `rove-portal` as the Linux
file chooser backend. It uses the same `browse`-mode keymap as the main
window, so `content.get_item` and `content.escape` do double duty: `Enter` on
a file confirms the pick (on a folder it still navigates in), and `Esc`
cancels the picker outright rather than just clearing marks.

| Command                | What it does                                     |
| ---------------------- | ------------------------------------------------ |
| `picker.select_folder` | Choose the highlighted folder                    |
| `picker.cycle_filter`  | Switch to the next named file filter             |
| `picker.save`          | Save under the typed name (Save dialogs)         |
| `picker.edit_name`     | Move to the file-name box (Save dialogs)         |
| `picker.browse_files`  | Leave the file-name box for the file list        |

`picker.select_folder` is only bound when the picker was asked for a folder.
It picks the marked folders if there are any (when several may be chosen),
otherwise the highlighted folder, otherwise the folder you're in. Default
key: `ctrl+o`.

`picker.cycle_filter` is only bound when the caller offered more than one
named filter (the portal's `filters` option) — it steps through them in
order, wrapping back to the first. Default key: `ctrl+f`.

When an app asks to **save** a file, the picker shows a Name box under the
file list, filled with the name the app suggested, and opens with the
cursor in it (mode `pickersavename`) and the name selected up to its
extension. `Enter` (`picker.save`) saves under that name in the folder being
shown. The name can also be a path: relative to that folder, absolute, or
starting with `~/`. A name that is an existing folder opens that folder
instead, keeping the suggested name. If the file already exists, Rove asks
before replacing it. `Tab` or `Esc` (`picker.browse_files`) moves to the
file list. There, `Tab` (`picker.edit_name`) goes back to the name, `Ctrl+S`
(`picker.save`) saves, `Enter` on a file takes its name and saves over it
(after asking), and `Esc` cancels the dialog. `Ctrl+F` switches the file
type filter in either place, and the app is told which one was chosen.

When an app saves several files at once, the picker asks for a folder as
above (`Ctrl+O`), and asks before replacing any of those files that already
exist there.

