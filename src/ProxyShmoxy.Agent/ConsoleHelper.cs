using System.Runtime.InteropServices;

public static class ConsoleHelper
{
    const int STD_INPUT_HANDLE = -10;
    const uint ENABLE_QUICK_EDIT_MODE = 0x0040;
    const int SW_MINIMIZE = 6;

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll")]
    private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

    [DllImport("kernel32.dll")]
    private static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

    [DllImport("kernel32.dll")]
    static extern IntPtr GetConsoleWindow();

    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    // Disable Quick Edit Mode to prevent the console from freezing when select text
    public static void DisableQuickEdit()
    {
        try
        {
            IntPtr handle = GetStdHandle(STD_INPUT_HANDLE);
            GetConsoleMode(handle, out uint mode);
            SetConsoleMode(handle, mode & ~ENABLE_QUICK_EDIT_MODE);
        }
        catch (Exception)
        {
            Console.WriteLine("Did not manage to disable quick mode. Don't worry it is not critical!");
        }
        
    }

    public static void MinimizeConsole()
    {
        try
        {
            IntPtr handle = GetConsoleWindow();
            ShowWindow(handle, SW_MINIMIZE);
            
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }

    }


}
