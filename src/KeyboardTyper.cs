using System.ComponentModel;
using System.Runtime.InteropServices;

namespace TextTyper;

public enum TypingStatus
{
    Completed,
    StoppedByUser,
    TargetIsOwnWindow,
    SendFailed
}

public readonly record struct TypingResult(TypingStatus Status, string? Error = null);

internal static class KeyboardTyper
{
    public static bool IsEscapePressed() =>
        (NativeMethods.GetAsyncKeyState(NativeMethods.VK_ESCAPE) & 0x8000) != 0;

    // Types the text into the foreground window, one character at a time.
    // Runs on a worker thread; it must not touch UI controls.
    public static TypingResult Type(string text, int delayMs, Func<bool> isStopRequested)
    {
        uint ownProcessId = (uint)Environment.ProcessId;

        for (int i = 0; i < text.Length; i++)
        {
            if (isStopRequested())
                return new TypingResult(TypingStatus.StoppedByUser);

            // Never type into this program's own window.
            if (IsOwnWindowActive(ownProcessId))
                return new TypingResult(TypingStatus.TargetIsOwnWindow);

            char c = text[i];
            string? error;

            if (c == '\r')
            {
                // Treat "\r\n" as a single line break.
                if (i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
                error = SendVirtualKey(NativeMethods.VK_RETURN);
            }
            else if (c == '\n')
            {
                error = SendVirtualKey(NativeMethods.VK_RETURN);
            }
            else if (c == '\t')
            {
                error = SendVirtualKey(NativeMethods.VK_TAB);
            }
            else
            {
                error = SendUnicodeChar(c);
            }

            if (error != null)
                return new TypingResult(TypingStatus.SendFailed, error);

            if (delayMs > 0)
                Thread.Sleep(delayMs);
        }

        return new TypingResult(TypingStatus.Completed);
    }

    private static bool IsOwnWindowActive(uint ownProcessId)
    {
        IntPtr hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
            return false;

        NativeMethods.GetWindowThreadProcessId(hwnd, out uint processId);
        return processId == ownProcessId;
    }

    private static string? SendVirtualKey(ushort virtualKey)
    {
        return Send(
        [
            CreateKey(virtualKey, 0, 0),
            CreateKey(virtualKey, 0, NativeMethods.KEYEVENTF_KEYUP)
        ]);
    }

    // KEYEVENTF_UNICODE sends the UTF-16 code unit in wScan, so Persian, Arabic,
    // emoji (as surrogate pairs, sent unit by unit) and symbols are typed correctly.
    private static string? SendUnicodeChar(char c)
    {
        return Send(
        [
            CreateKey(0, c, NativeMethods.KEYEVENTF_UNICODE),
            CreateKey(0, c, NativeMethods.KEYEVENTF_UNICODE | NativeMethods.KEYEVENTF_KEYUP)
        ]);
    }

    private static NativeMethods.INPUT CreateKey(ushort virtualKey, ushort scan, uint flags) => new()
    {
        type = NativeMethods.INPUT_KEYBOARD,
        U = new NativeMethods.InputUnion
        {
            ki = new NativeMethods.KEYBDINPUT
            {
                wVk = virtualKey,
                wScan = scan,
                dwFlags = flags
            }
        }
    };

    // Returns null when Windows accepted every event, otherwise a description of the failure.
    private static string? Send(NativeMethods.INPUT[] inputs)
    {
        uint expected = (uint)inputs.Length;
        uint sent = NativeMethods.SendInput(expected, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
        if (sent == expected)
            return null;

        int code = Marshal.GetLastWin32Error();
        return $"SendInput فقط {sent} از {expected} رویداد را پذیرفت. " +
               $"کد خطا: {code} ({new Win32Exception(code).Message})";
    }
}
