internal static class DataStats
{
    private static long BytesReceived = 0;
    private static long BytesSent = 0;
    private static long LastLoggedTotal = 0;
    private const long LogThreshold = 100 * 1024;

    public static void AddReceived(long count)
    {
        Interlocked.Add(ref BytesReceived, count);
        CheckAndLog();
    }

    public static void AddSent(long count)
    {
        Interlocked.Add(ref BytesSent, count);
        CheckAndLog();
    }

    private static void CheckAndLog()
    {
        long total = BytesReceived + BytesSent;
        if (total - LastLoggedTotal >= LogThreshold)
        {
            Console.WriteLine($" Received: {BytesReceived / 1024} KB, Sent: {BytesSent / 1024} KB, Total: {total / (1024 * 1024) } MB");
            LastLoggedTotal = total;
        }
    }
}
