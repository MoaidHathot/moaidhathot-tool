using System.Text;

namespace MoaidHathot.Terminal;

// Multiplexes terminal replies and user input. This remains active for the
// session so a delayed/fragmented resize reply cannot trigger T, 1, 2, or Esc.
internal sealed class TerminalInput(TerminalReports reports)
{
    private readonly Queue<ConsoleKeyInfo> keys = new();
    private readonly StringBuilder sequence = new();
    private int state;
    private double started;
    private double reportWindow;
    private ConsoleKeyInfo escape;

    public void ExpectReports(double until) => reportWindow = Math.Max(reportWindow, until);

    public void Pump(double now)
    {
        while (Console.KeyAvailable) Feed(Console.ReadKey(true), now);
        Expire(now);
    }

    public bool TryRead(out ConsoleKeyInfo key) => keys.TryDequeue(out key);

    internal void Feed(ConsoleKeyInfo key, double now)
    {
        var ch = key.KeyChar == '\0' && key.Key == ConsoleKey.Escape ? '\x1b' : key.KeyChar;
        if (state == 0)
        {
            if (ch == '\x1b') { escape = key; state = 1; started = now; }
            else if (ch == '\x9b') { state = 2; started = now; sequence.Clear(); }
            else keys.Enqueue(key);
            return;
        }
        if (state == 1)
        {
            if (ch == '[') { state = 2; sequence.Clear(); started = now; return; }
            keys.Enqueue(escape);
            state = 0;
            Feed(key, now);
            return;
        }
        if (ch == '\x1b')
        {
            sequence.Clear();
            escape = key;
            state = 1;
            started = now;
            return;
        }
        if (sequence.Length >= 256)
        {
            state = ch is >= '\x40' and <= '\x7e' ? 0 : 3;
            sequence.Clear();
            return;
        }
        if (ch is < '\x20' or > '\x7e')
        {
            state = 0;
            sequence.Clear();
            if (key.KeyChar == '\x03' || key.Key is ConsoleKey.LeftArrow or ConsoleKey.RightArrow
                or ConsoleKey.UpArrow or ConsoleKey.DownArrow) keys.Enqueue(key);
            return;
        }
        if (state == 3)
        {
            if (ch is >= '\x40' and <= '\x7e') state = 0;
            return;
        }
        sequence.Append(ch);
        if (ch is >= '\x40' and <= '\x7e')
        {
            var payload = sequence.ToString();
            state = 0;
            sequence.Clear();
            if (!reports.Accept(payload)) DecodeKey(payload);
        }
    }

    internal void Expire(double now)
    {
        if (state == 1 && now - started >= (started < reportWindow ? 0.35 : 0.08))
        {
            state = 0;
            keys.Enqueue(escape);
        }
        else if (state == 2 && now - started >= 1)
        {
            // An incomplete control response is discarded as a unit.
            state = 3;
            sequence.Clear();
        }
    }

    private void DecodeKey(string payload)
    {
        var key = payload switch
        {
            "A" or "1A" => ConsoleKey.UpArrow,
            "B" or "1B" => ConsoleKey.DownArrow,
            "C" or "1C" => ConsoleKey.RightArrow,
            "D" or "1D" => ConsoleKey.LeftArrow,
            "H" or "1~" or "7~" => ConsoleKey.Home,
            "F" or "4~" or "8~" => ConsoleKey.End,
            "5~" => ConsoleKey.PageUp,
            "6~" => ConsoleKey.PageDown,
            "Z" => ConsoleKey.Tab,
            _ => ConsoleKey.None
        };
        if (key != ConsoleKey.None)
            keys.Enqueue(new ConsoleKeyInfo(key == ConsoleKey.Tab ? '\t' : '\0', key, payload == "Z", false, false));
    }
}
