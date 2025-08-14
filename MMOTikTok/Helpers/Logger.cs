namespace MMOTikTok.Helpers
{
    public static class Logger
    {
        private static readonly string _logFile = Path.Combine(AppContext.BaseDirectory, "mmotik.log");
        public static void Info(string msg) => Write("INFO", msg);
        public static void Error(string msg) => Write("ERROR", msg);

        private static void Write(string level, string msg)
        {
            var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {level}: {msg}";
            Console.WriteLine(line);
            try { File.AppendAllLines(_logFile, new[] { line }); } catch { /* ignore */ }
        }
    }
}