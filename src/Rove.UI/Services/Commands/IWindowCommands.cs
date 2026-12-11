using Avalonia.Input;

namespace Rove.UI.Services;

/// <summary>
/// What a window's view model offers to mouse handling: run a command by id (the same commands the
/// keys run), ask whether it may run, look up its shortcut, or feed it a key (e.g. Esc to dismiss).
/// </summary>
public interface IWindowCommands
{
    Mode GetCurrentMode();

    bool HandleKey(Key key, KeyModifiers modifiers);

    bool RunCommand(string commandId);

    bool CanRunCommand(string commandId);

    string ShortcutFor(string commandId);

    /// <summary>True for the file manager; false for the picker, where a drop chooses a file instead.</summary>
    bool DropsAreFileOperations { get; }

    /// <summary>The picker's answer to files dropped on it (choose them, in open mode).</summary>
    void ReceiveDrop(string[] paths);

    /// <summary>Shows the properties card for a path (the folder you are in, from the right-click menu).</summary>
    bool ShowPropertiesOf(string path);
}
