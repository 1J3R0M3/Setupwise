using System.IO;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Windows;
using Setupwise.App.Infrastructure;

namespace Setupwise.App.Services;

/// <summary>
/// One Setupwise per user and installation (R-24): while it waits in the notification area, starting it again (Start
/// menu, a double-clicked .setupwise file) brings the running window to the front instead of opening a second one.
/// The second start hands its command line over through a named pipe and exits.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    private readonly CancellationTokenSource _stop = new();

    private SingleInstance(Mutex mutex) => _mutex = mutex;

    /// <summary>Per user and per installation folder, so a development build does not hand over to the installed app.</summary>
    private static string Name { get; } = BuildName();

    /// <summary>The instance, or null if another Setupwise of this user already runs.</summary>
    /// <param name="waitForPrevious">After "Restart": give the old instance time to close.</param>
    public static SingleInstance? TryAcquire(bool waitForPrevious)
    {
        Mutex? mutex = null;
        try
        {
            mutex = new Mutex(false, $@"Local\{Name}");
            bool owned;
            try
            {
                owned = mutex.WaitOne(waitForPrevious ? TimeSpan.FromSeconds(15) : TimeSpan.Zero);
            }
            catch (AbandonedMutexException)
            {
                owned = true; // the previous instance crashed
            }
            if (owned) return new SingleInstance(mutex);
        }
        catch (UnauthorizedAccessException)
        {
            // Held by a Setupwise that runs as administrator.
        }
        mutex?.Dispose();
        return null;
    }

    /// <summary>Hands the command line to the running instance. False if it could not be reached.</summary>
    public static bool Forward(IReadOnlyList<string> args)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", Name, PipeDirection.Out);
            pipe.Connect(3000);
            using var writer = new StreamWriter(pipe, new UTF8Encoding(false));
            foreach (var arg in args) writer.WriteLine(arg);
            return true;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            AppLog.Write($"Could not reach the running Setupwise: {ex.Message}");
            return false;
        }
    }

    /// <summary>Waits for later starts; <paramref name="activated"/> runs on the UI thread with their command line.</summary>
    public void Listen(Action<string[]> activated)
    {
        var dispatcher = Application.Current.Dispatcher;
        _ = Task.Run(async () =>
        {
            while (!_stop.IsCancellationRequested)
            {
                try
                {
                    // Only this user may connect – also when this instance runs as administrator.
                    var security = new PipeSecurity();
                    using var identity = WindowsIdentity.GetCurrent();
                    security.AddAccessRule(new PipeAccessRule(identity.User!, PipeAccessRights.ReadWrite, System.Security.AccessControl.AccessControlType.Allow));
                    await using var pipe = NamedPipeServerStreamAcl.Create(Name, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous, 0, 0, security);
                    await pipe.WaitForConnectionAsync(_stop.Token).ConfigureAwait(false);
                    using var reader = new StreamReader(pipe, Encoding.UTF8);
                    var args = new List<string>();
                    while (await reader.ReadLineAsync(_stop.Token).ConfigureAwait(false) is { } line) args.Add(line);
                    await dispatcher.BeginInvoke(() => activated([.. args]));
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    AppLog.Write($"Single instance pipe: {ex.Message}");
                    await Task.Delay(1000).ConfigureAwait(false);
                }
            }
        });
    }

    private static string BuildName()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var folder = Path.GetDirectoryName(Environment.ProcessPath) ?? string.Empty;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{identity.User}|{folder.ToUpperInvariant()}")))[..16];
        return $"Setupwise-{hash}";
    }

    public void Dispose()
    {
        _stop.Cancel();
        try
        {
            _mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
            // Not owned by this thread any more.
        }
        _mutex.Dispose();
        _stop.Dispose();
    }
}
