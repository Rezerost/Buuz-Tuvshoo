// BuuzHelper: tiny tray app. While the "Mongolian Phonetic (Buuz-style)" layout is active,
// typing I right after a/o/u/e(э)/ө/ү/ы produces й instead of и.
// AltGr+I gives the opposite of plain I (so AltGr+I after a vowel types и).
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class BuuzHelper
{
    const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    [StructLayout(LayoutKind.Sequential)] struct KBD { public uint vk, scan, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)] struct IU { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public IU u; }

    delegate IntPtr HookProc(int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr pid);
    [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint tid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadKeyboardLayout(string klid, uint flags);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern short GetKeyState(int vk);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inp, int size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);

    static HookProc kbProc = KbProc, msProc = MsProc;
    static IntPtr kbHook, msHook, ours, lastFg;
    static bool vowel, pendingUpper; static uint pending; static int chain; // chain: 1 = just typed и, 2 = just typed ий

    static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

    static void Reset() { vowel = false; pending = 0; chain = 0; }

    static IntPtr MsProc(int n, IntPtr w, IntPtr l)
    {
        if (n >= 0) { int m = (int)w; if (m == 0x201 || m == 0x204 || m == 0x207) Reset(); }
        return CallNextHookEx(msHook, n, w, l);
    }

    static IntPtr KbProc(int n, IntPtr w, IntPtr l)
    {
        try
        {
            int m = (int)w;
            if (n >= 0 && (m == 0x100 || m == 0x104))
            {
                KBD k = (KBD)Marshal.PtrToStructure(l, typeof(KBD));
                if ((k.flags & 0x10) == 0 && Handle(k.vk)) return (IntPtr)1; // 0x10 = injected
            }
        }
        catch { }
        return CallNextHookEx(kbHook, n, w, l);
    }

    static bool IsOurLayout()
    {
        IntPtr fg = GetForegroundWindow();
        if (fg != lastFg) { lastFg = fg; Reset(); }
        IntPtr h = GetKeyboardLayout(GetWindowThreadProcessId(fg, IntPtr.Zero));
        return ((long)h & 0xFFFFFFFFL) == ((long)ours & 0xFFFFFFFFL);
    }

    static bool Handle(uint vk)
    {
        // pure modifier / lock keys do not change state
        if ((vk >= 0x10 && vk <= 0x12) || (vk >= 0xA0 && vk <= 0xA5) || vk == 0x14 || vk == 0x5B || vk == 0x5C) return false;
        if (!IsOurLayout()) { Reset(); return false; }

        bool altgr = Down(0xA5);
        bool realCtrl = (Down(0xA2) && !altgr) || Down(0xA3);
        bool realAlt = Down(0xA4);
        bool shift = Down(0x10);
        bool caps = (GetKeyState(0x14) & 1) != 0;
        if (realCtrl || realAlt) { Reset(); return false; }

        uint p = pending; pending = 0;
        if (vk != 'I' || altgr) chain = 0;

        if (altgr)
        {
            bool hadVowel = vowel; vowel = false;
            if (vk == 'I' && hadVowel) { Type(shift ^ caps ? 'И' : 'и'); return true; } // AltGr+I after vowel -> и
            return false; // AltGr+I elsewhere -> й from the layout
        }

        if (vk == 'I')
        {
            bool hadVowel = vowel; int c = chain; chain = 0;
            if (c == 2) { vowel = true; Replace(2, shift ^ caps ? 'Ы' : 'ы'); return true; } // и,и,и: ий -> ы (Buuz III)
            if (hadVowel) { vowel = false; if (c == 1) chain = 2; Type(shift ^ caps ? 'Й' : 'й'); return true; }
            vowel = true; chain = 1; // plain и counts as a vowel: next I gives й, so I,I -> ий (long i, modern spelling)
            return false;
        }

        // two-key combos: the first letter was already typed (с, ц, ы); replace it right away
        char combo = '\0';
        if (p == 'S' && vk == 'H') combo = 'ш';        // с + х -> ш
        else if (p == 'C' && vk == 'H') combo = 'ч';   // ц + х -> ч
        else if (p == 'Y' && vk == 'E') combo = 'е';   // ы + э -> е
        else if (p == 'Y' && vk == 'O') combo = 'ё';   // ы + о -> ё
        else if (p == 'Y' && vk == 'U') combo = 'ю';   // ы + у -> ю
        else if (p == 'Y' && vk == 'A') combo = 'я';   // ы + а -> я
        if (combo != '\0')
        {
            vowel = false;
            Replace(pendingUpper ? char.ToUpper(combo) : combo);
            return true;
        }

        vowel = (vk == 'A' || vk == 'O' || vk == 'U' || vk == 'E' || vk == 'Q' || vk == 'W' || vk == 'Y');
        if (vk == 'S' || vk == 'C' || vk == 'Y') { pending = vk; pendingUpper = shift ^ caps; }
        return false;
    }

    static void Replace(char c) { Replace(1, c); }

    static void Replace(int backspaces, char c)
    {
        INPUT[] a = new INPUT[2 * backspaces];
        for (int i = 0; i < backspaces; i++)
        {
            a[2 * i].type = 1; a[2 * i].u.ki.vk = 0x08;                        // Backspace down
            a[2 * i + 1].type = 1; a[2 * i + 1].u.ki.vk = 0x08; a[2 * i + 1].u.ki.flags = 0x2; // up
        }
        SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT)));
        Type(c);
    }

    static void Type(char c)
    {
        INPUT[] a = new INPUT[2];
        for (int i = 0; i < 2; i++)
        {
            a[i].type = 1;
            a[i].u.ki.scan = c;
            a[i].u.ki.flags = (uint)(0x4 | (i == 1 ? 0x2 : 0));
        }
        SendInput(2, a, Marshal.SizeOf(typeof(INPUT)));
    }

    [STAThread]
    static void Main()
    {
        bool created;
        using (Mutex mx = new Mutex(true, "BuuzHelper_single_instance", out created))
        {
            if (!created) return;
            ours = LoadKeyboardLayout("a0060450", 0);
            IntPtr mod = GetModuleHandle(Process.GetCurrentProcess().MainModule.ModuleName);
            kbHook = SetWindowsHookEx(WH_KEYBOARD_LL, kbProc, mod, 0);
            msHook = SetWindowsHookEx(WH_MOUSE_LL, msProc, mod, 0);
            NotifyIcon ni = new NotifyIcon();
            ni.Icon = SystemIcons.Application;
            ni.Text = "Buuz helper (и → й after vowels)";
            ContextMenu cm = new ContextMenu();
            cm.MenuItems.Add("Exit", delegate { ni.Visible = false; Application.Exit(); });
            ni.ContextMenu = cm;
            ni.Visible = true;
            Application.Run();
            UnhookWindowsHookEx(kbHook); UnhookWindowsHookEx(msHook);
        }
    }
}
