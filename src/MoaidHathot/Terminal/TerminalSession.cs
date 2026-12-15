using System.Runtime.InteropServices;
using System.Text;

namespace MoaidHathot.Terminal;

internal sealed class TerminalSession : IDisposable
{
    internal const string Enter = "\x1b[?1049h\x1b[?25l\x1b[0m\x1b[2J\x1b[H";
    internal const string Leave = "\x1b[?2026l\x1b]8;;\x1b\\\x1b[0m\x1b[?25h\x1b[?1049l";
    private Encoding? originalEncoding;
    private uint? originalMode;
    private nint outputHandle;
    private bool fullscreen;
    private bool disposed;
    public string? RestoreSixelMode { get; set; }

    public static bool TryOpen(bool fullscreen, out TerminalSession session)
    {
        session = new TerminalSession();
        try
        {
            if (OperatingSystem.IsWindows() && !Console.IsOutputRedirected)
            {
                session.outputHandle = GetStdHandle(-11);
                if (!GetConsoleMode(session.outputHandle, out var mode)
                    || !SetConsoleMode(session.outputHandle, mode | 0x0004))
                    return false;
                session.originalMode = mode;
            }
            session.originalEncoding = Console.OutputEncoding;
            Console.OutputEncoding = new UTF8Encoding(false);
            session.fullscreen = fullscreen;
            if (fullscreen)
                Console.Write(Enter);
            return true;
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException)
        {
            session.Dispose();
            return false;
        }
    }

    public static (int Width, int Height) Size()
    {
        try
        {
            // Reserve the last column: a resize racing a write cannot trigger the
            // common bottom-right auto-wrap/scroll artifact at steady state.
            return (Math.Clamp(Console.WindowWidth - 1, 1, 300), Math.Clamp(Console.WindowHeight, 1, 120));
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException)
        {
            return (79, 24);
        }
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        try
        {
            if (fullscreen)
            {
                if (RestoreSixelMode is not null)
                    Console.Write("\x1b\\" + RestoreSixelMode);
                Console.Write(Leave);
            }
        }
        catch (IOException) { /* The other end of a terminal or pipe may have closed. */ }
        finally
        {
            if (OperatingSystem.IsWindows() && originalMode.HasValue)
                SetConsoleMode(outputHandle, originalMode.Value);
            if (originalEncoding is not null)
            {
                try { Console.OutputEncoding = originalEncoding; }
                catch (IOException) { }
            }
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint GetStdHandle(int standardHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetConsoleMode(nint consoleHandle, out uint mode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetConsoleMode(nint consoleHandle, uint mode);
}
