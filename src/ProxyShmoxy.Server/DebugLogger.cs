namespace ProxyShmoxy.Server
{
    public static class DebugLogger
    {
        private static readonly List<string> Logs = new();

        static int n;

        public static void Log(string message)
        {
            if (Logs.Count > 20)
            {
                Logs.RemoveAt(0);
            }

            Logs.Add((++n).ToString().PadLeft(4, '0') + " " + DateTime.UtcNow + " " + message);
        }

        public static IReadOnlyList<string> GetLogs() => Logs;
    }
}
