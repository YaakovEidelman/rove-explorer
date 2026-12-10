using Rove.Core.Services;
using Rove.Portal;
using Tmds.DBus.Protocol;

string executable = Environment.ProcessPath ?? "rove-portal";
PortalInstall.Advertise(XdgPaths.DataHome, executable);

var connection = new DBusConnection(DBusAddress.Session!);
await connection.ConnectAsync();
connection.AddMethodHandler(new FileChooserHandler());
bool answersDialogs = await connection.TryRequestNameAsync(PortalFiles.BusName, RequestNameOptions.None);
bool answersShowInFolder = false;

// Only answer Show in Folder while Rove is the default file manager: the service file exists
// exactly then. Without this, starting rove-portal for a file dialog would quietly take Show in
// Folder away from whichever file manager the user actually chose.
if (File.Exists(FileManagerBusInstall.ServiceFilePath(XdgPaths.DataHome)))
{
    connection.AddMethodHandler(new FileManagerHandler());
    answersShowInFolder = await connection.TryRequestNameAsync(FileManagerBusFiles.BusName, RequestNameOptions.None);
}

// Another rove-portal already answers everything this one could: nothing to do here.
if (!answersDialogs && !answersShowInFolder)
{
    Console.WriteLine("rove-portal: another instance already answers, exiting");
    return;
}

Console.WriteLine($"rove-portal listening for {(answersDialogs ? "file dialogs" : "")}"
    + $"{(answersDialogs && answersShowInFolder ? " and " : "")}{(answersShowInFolder ? "Show in Folder" : "")}");

var exit = new TaskCompletionSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    exit.TrySetResult();
};
await exit.Task;
