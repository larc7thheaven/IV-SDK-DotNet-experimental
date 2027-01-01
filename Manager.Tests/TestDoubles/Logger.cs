using System.Collections.Concurrent;

// Stands in for the wrapper's global Logger (IVSDKDotNetWrapper/Scripting/Logger.h) so the linked Manager
// sources compile and run without the game. Messages are recorded so tests can assert on them.
public static class Logger
{
    public static readonly ConcurrentQueue<string> Messages = new ConcurrentQueue<string>();

    public static void Log(string text) => Messages.Enqueue("INFO " + text);
    public static void LogDebug(string text) => Messages.Enqueue("DEBUG " + text);
    public static void LogWarning(string text) => Messages.Enqueue("WARNING " + text);
    public static void LogError(string text) => Messages.Enqueue("ERROR " + text);
    public static void LogEx(string format, params object[] args) => Messages.Enqueue("INFO " + string.Format(format, args));
    public static void LogDebugEx(string format, params object[] args) => Messages.Enqueue("DEBUG " + string.Format(format, args));
    public static void LogWarningEx(string format, params object[] args) => Messages.Enqueue("WARNING " + string.Format(format, args));
    public static void LogErrorEx(string format, params object[] args) => Messages.Enqueue("ERROR " + string.Format(format, args));

    public static void Clear()
    {
        while (Messages.TryDequeue(out _)) { }
    }

    public static bool Contains(string fragment)
    {
        foreach (string message in Messages)
        {
            if (message.Contains(fragment))
                return true;
        }
        return false;
    }
}
