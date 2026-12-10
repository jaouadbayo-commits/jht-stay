namespace JHTStay.Data.Services;

public static class LogService
{
    private static readonly object _lock = new();

    private static string LogDirectory =>
        Path.Combine(AppContext.BaseDirectory, "logs");

    public static void Info(string message) => Write("INFO", message, null);

    public static void Warning(string message) => Write("WARN", message, null);

    public static void Error(string message, Exception? ex = null) => Write("ERROR", message, ex);

    private static void Write(string level, string message, Exception? ex)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            string file = Path.Combine(LogDirectory, $"jhtstay-{DateTime.Now:yyyy-MM-dd}.log");

            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";
            if (ex is not null)
            {
                line += Environment.NewLine + ex;
            }

            lock (_lock)
            {
                File.AppendAllText(file, line + Environment.NewLine);
            }
        }
        catch
        {
            // Un échec de journalisation ne doit jamais faire planter l'application
        }
    }
}
