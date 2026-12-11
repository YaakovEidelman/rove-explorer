# Rove

A keyboard-first file manager, built for [Omarchy](https://omarchy.org) first.
It runs on any Linux desktop. Native, no runtime to
install, and quick to start. On Omarchy, Rove picks up your system theme
automatically.

Everything works from the keyboard (see `docs/keybindings.md`), and the mouse
works the way it does in any file manager: click, double-click, right-click
menus, and drag and drop between Rove and other apps. Rove can also be your
desktop's file manager, opening other apps' "Open File" and "Save" dialogs and
"Show in folder" (see `docs/file-picker-portal.md`).

## Installing

Grab a build from the
[Releases page](https://github.com/YaakovEidelman/rove-explorer/releases).

```
tar -xzf rove-linux-x64.tar.gz
./rove/Rove
```

That is the whole procedure — no installer, nothing to run by hand. The
first run installs Rove for your user account and adds it to your app
launcher; after that you can delete what you downloaded. See
`docs/installing.md` for the details, including how updates work.

Tagged releases (`vX.Y.Z`) are the stable channel; a rolling `dev`
prerelease tracks the latest `main` for anyone who wants it. Rove checks for
a newer stable release on its own and tells you in the status bar — see
`docs/installing.md`.

## Building from source

Requires the .NET 10 SDK.

```
dotnet publish src/Rove.UI/Rove.UI.csproj -c Release -r linux-x64
```

On Omarchy (and other Arch-based distros), the SDK's default runtime
identifier doesn't match any published runtime, so pass it explicitly:

```
dotnet publish src/Rove.UI/Rove.UI.csproj -c Release -r linux-x64 -p:RuntimeIdentifier=linux-x64
```

## License

GPLv3. See `LICENSE`.
