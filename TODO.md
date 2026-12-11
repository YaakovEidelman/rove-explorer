# TODO

Rules for agents: this file is human-owned. Do NOT add, expand, reword, or "improve" any item
here. Only edit it when explicitly told to. As each item is finished, delete that item and
renumber the rest. When the last item is done, delete this entire file.

The following is in no particular order (other then that prod grade is first, but within a group, no particular order)

## Important for production grade app.
1. I need a full code review and check on the existing code front and backend. make sure everything is bullet proof and good. (This should be after everything)
2. on Linux (GNOME/Nautilus at least), double-clicking the extracted `Rove` binary fails with an error like "there is no application installed for application/x-pie-executable files." `xdg-mime query default application/x-pie-executable` returns nothing — GNOME has no default-app mechanism for a raw downloaded ELF binary the way it does for documents, only for scripts with a shebang. Works fine via right-click -> "Run as a Program", or from a terminal, just not a plain double-click. docs/installing.md's "unpack it and run it" pitch doesn't hold as-is on GNOME out of the box.
3. Hand-test the published AOT builds on real Wayland, not only the headless tests.
4. Folder navigation race: `SetCurrentDirectoryAsync` (`ContentViewModel.Navigation.cs`) has no request counter or cancellation. Opening a slow folder (network mount, phone, admin read) and then quickly another lets the slow result land last, overwriting the listing and adding a wrong history entry. Only the newest request should win.
5. Updates are not verified: `UpdateService.cs` downloads the GitHub tarball, unpacks it and runs `Rove --install` with no checksum or signature check, and auto-update does it silently. Publish a checksum/signature with each release and check it before installing.
6. Opening a native executable runs it with no confirmation (`FileOpener.Start`). Ask first, at least for files in Downloads.
7. Arrowing into a folder you can't read (e.g. `/root`) immediately retries as admin and pops a polkit password prompt (`CanRetryAsAdministrator`). The prompt only says something like "run bash as root". Don't prompt on plain navigation, and make the prompt say what it is for.
8. `Rove.UI.csproj` hardcodes `<Version>0.2.0</Version>` while release tags are at v1.0.2. CI overrides it, but local builds report the wrong version and think an update is available.
9. Packaging: only a tarball today. Add an AUR package (README targets Arch/Omarchy) and/or an AppImage. Consider an arm64 build.
10. Add a CHANGELOG and screenshots to the README.

## Important but can still be published without it.
1. claiming the default file manager now force-kills whatever currently holds org.freedesktop.FileManager1 (e.g. Nautilus) so the claim takes effect right away. Deliberate on whether I actually want that, or whether there should at least be an option to skip the kill and only take over via normal D-Bus activation (i.e. only when nothing is currently running).
2. Accessibility: name and describe controls (AutomationProperties) so screen readers work.
3. Browse and extract .7z and .rar archives too (zip, tar and tar.gz are done). Compressing to either isn't realistically possible without shelling out to system tools: 7z needs an LZMA encoder no good C# library provides, and rar's compression format is proprietary and can't legally be written by open-source code.
4. About 50 fire-and-forget tasks (`_ = XAsync()`) only report failures to the hidden crash log, so the user never sees the error. The Dispatcher unhandled-exception hook logs but doesn't mark the error handled, so the app still crashes.
5. Broad empty `catch (Exception) {}` blocks: around switching the file watcher (`ContentViewModel.Navigation.cs:65`, live updates can silently stop for that folder), `ContentContextMenu.cs:68`, `PreviewViewModel.cs:224`.
6. Blocking waits on child processes: `GioMime.cs:98` (`GetAwaiter().GetResult()`) and `SessionBus.cs:99` (`.Result`). Make sure they never run on the UI thread.
7. D-Bus service files written by `FileManagerBusFiles.cs` and `PortalFiles.cs` put `Exec=` with an unquoted path, so they break if the install path has a space.
8. Archive extraction has no limit on total extracted size (zip bomb), and tar extraction silently skips symlinks and hardlinks.
9. Settings (`AppSettings.cs`) have no schema version, so renaming or removing a setting later has no migration path.
10. Thin test coverage: file watching, folder navigation (nothing covers the race above), undo, trash, global search, admin, the update download/unpack/install path, theming, the keyring store, terminal launching, preview pane, GioMime, the servers store.
11. `async void OnTabCloseClicked` in `MainWindow.axaml.cs`.
12. `WaylandKeyRepeat` uses UnsafeAccessor into Avalonia internals, so it can break on an Avalonia update.

### Admin stuff
1. Copy out of an admin folder: copy things from an admin folder into a normal folder. Rove reads as root and writes as you.
2. Write actions in an admin folder: create, rename, paste in and delete, all done by the root helper. This is the riskiest step.
3. Admin polish: a clear way to leave admin mode, how long the password stays valid, and what delete means for root (no user trash).

## Important visual design stuff - last thing to do before publishing
1. we need a nice first install show around.

## v2
1. An easy feedback screen, so users can send feedback from inside the app.
2. allow a user to preset the default page to open when opening rove.
3. add all the column options for a user to view.
4. Share / Send to: Linux has no single share API, so build a "Send to" menu from whatever tools are installed and only show those: email with attachment (`xdg-email --attach`), Bluetooth (`bluetooth-sendto`), phone via KDE Connect/GSConnect (`kdeconnect-cli --share`), and "copy link" for files on a mounted server. Reachable from the keyboard, the command palette and the right-click menu.
5. Batch rename.
6. Search inside file contents (global search only matches names, and skips hidden folders).
7. Remember "always open this file type with this app" (Open With only launches once).
8. Dual pane / split view.
9. Recent files.
10. Mount ISO / disk image files (`MountKind.Image` exists but nothing calls UDisks `LoopSetup`).
11. Previews for PDF, video, audio and office files.
12. Show folder sizes in the list.
13. Checksum view.
14. Folder compare.
15. Tags / emblems.
16. Undo for permission changes.
