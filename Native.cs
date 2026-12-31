using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;

static class Native
{
    public delegate nint Hook(int code, nint message, nint data);
    public delegate void WinEvent(nint hook,uint kind,nint window,int obj,int child,uint thread,uint time);
    [DllImport("user32")] public static extern nint SetWinEventHook(uint first,uint last,nint module,
        WinEvent callback,uint pid,uint thread,uint flags);
    [DllImport("user32")] public static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32")] public static extern nint SetWindowsHookExW(int kind, Hook callback, nint module, uint thread);
    [DllImport("kernel32")] public static extern nint GetModuleHandleW(nint name);
    [DllImport("user32")] public static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32")] public static extern nint CallNextHookEx(nint hook,int code,nint msg,nint data);
    [DllImport("user32")] public static extern nint GetForegroundWindow();
    [DllImport("user32")] public static extern uint GetWindowThreadProcessId(nint hwnd,out uint pid);
    [DllImport("user32")] public static extern nint GetKeyboardLayout(uint thread);
    [DllImport("user32")] public static extern bool PostMessageW(nint hwnd,uint msg,nint w,nint l);
    [DllImport("user32")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] static extern int GetKeyboardLayoutList(int count, nint[] layouts);
    [StructLayout(LayoutKind.Explicit, Size=40)]
    struct Input
    {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public ushort key;
        [FieldOffset(10)] public ushort scan;
        [FieldOffset(12)] public uint flags;
    }
    [DllImport("user32")] static extern uint SendInput(uint count, Input[] inputs, int size);

    public static int Language(nint window) =>
        (int)(GetKeyboardLayout(GetWindowThreadProcessId(window, out _)) & 65535);

    public static nint FindLayout(int target)
    {
        var layouts = new nint[32];
        GetKeyboardLayoutList(layouts.Length, layouts);
        return Array.Find(layouts, x => (x & 65535) == target);
    }

    public static bool Replace(nint window, int lang, int target, string text, Func<bool> valid,bool selected=false,int remove=0)
    {
        var layout=FindLayout(target);
        if (layout == 0) return false;
        List<Input> batch = new();
        void Key(ushort key, ushort scan, uint flags)
        {
            batch.Add(new Input { type=1, key=key, scan=scan, flags=flags });
            batch.Add(new Input { type=1, key=key, scan=scan, flags=flags|2 });
        }
        if (!selected && remove<=0) return false;
        for (int i=0;i<remove;i++) Key(8,0,0);
        foreach (char c in text) Key(0,c,4);
        var inputs = batch.ToArray();
        if (Language(window) != lang || !valid()) return false;
        return SendInput((uint)inputs.Length, inputs, 40) == inputs.Length &&
            window == GetForegroundWindow() && PostMessageW(window, 0x50, 0, layout);
    }
}
