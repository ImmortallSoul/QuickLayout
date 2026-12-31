using System;
using System.Collections.Generic;
using Microsoft.Win32.SafeHandles;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

static class Exclusions
{
    static readonly HashSet<string> Apps=new(StringComparer.OrdinalIgnoreCase)
    {
        "Code","Code - Insiders","VSCodium","Cursor","Windsurf","Antigravity","devenv",
        "idea64","idea","pycharm64","pycharm","webstorm64","rider64","clion64","goland64",
        "phpstorm64","rubymine64","datagrip64","rustrover64","studio64","studio","fleet",
        "eclipse","netbeans64","netbeans","zed","sublime_text","notepad++",
        "Unity","UnrealEditor","Godot","CodeBlocks","qtcreator","arduino-ide","RStudio",
        "Minecraft.Windows","RobloxPlayerBeta","cs2","csgo","dota2","League of Legends",
        "GTA5","GTA5_Enhanced","FiveM","TslGame","Overwatch","Wow","WowClassic",
        "Hearthstone","RocketLeague","RustClient","r5apex","EscapeFromTarkov","Warframe.x64",
        "GenshinImpact","WorldOfTanks","Cyberpunk2077","eldenring","Terraria","Stardew Valley",
        "hoi4","r5apex_dx12","aces","BurnoutParadise","DyingLightGame","tModLoader",
        "RobloxStudioBeta","PrismLauncher","TLauncher","MinecraftLauncher","horizon-offline-launcher"
    };
    static readonly string[] Folders={
        @"\steamapps\common\",@"\Epic Games\",@"\Riot Games\",@"\XboxGames\",
        @"\GOG Games\",@"\Ubisoft Game Launcher\games\",@"\EA Games\",@"\Battle.net\Games\",
        @"\Games\",@"\Игры\",@"\.minecraft\",@"\JetBrains\",@"\Android Studio\",
        @"\Anomaly\bin\",@"\G.A.M.M.A\",@"\Roblox\Versions\",@"\PrismLauncher\",
        @"\.tlauncher\",@"\HorizonOfflineLauncher\"
    };

    public static bool Matches(string path,string windowClass,bool fullscreen=false)
    {
        string name=Path.GetFileNameWithoutExtension(path);
        if (name.Equals("opencode-desktop",StringComparison.OrdinalIgnoreCase) ||
            name.Equals("YouTube Music",StringComparison.OrdinalIgnoreCase)) return false;
        if (fullscreen || Apps.Contains(name) || name.EndsWith("-Shipping",StringComparison.OrdinalIgnoreCase)
            || windowClass is "UnityWndClass" or "UnrealWindow" or "LWJGL" or "GLFW30"
                or "Valve001" or "SDL_app" or "SDL3_app") return true;
        foreach (var folder in Folders)
            if (path.Contains(folder,StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    [DllImport("user32")] static extern bool GetClientRect(nint window,out Rectangle rect);
    [DllImport("user32",CharSet=CharSet.Unicode)]
    static extern int GetClassName(nint window,StringBuilder text,int length);
    [DllImport("kernel32")] static extern SafeProcessHandle OpenProcess(uint access,bool inherit,uint pid);
    [DllImport("kernel32",CharSet=CharSet.Unicode)]
    static extern bool QueryFullProcessImageName(SafeProcessHandle process,uint flags,StringBuilder path,ref int size);

    static string? ImagePath(uint pid)
    {
        using var process=OpenProcess(0x1000,false,pid); // PROCESS_QUERY_LIMITED_INFORMATION
        int size=1024;
        var path=new StringBuilder(size);
        return !process.IsInvalid && QueryFullProcessImageName(process,0,path,ref size) ? path.ToString() : null;
    }

    // Firefox can put the editor in another process. Names alone are ambiguous.
    public static bool SameApplication(int editor,uint foreground) =>
        editor>0 && foreground!=0 && (editor==foreground ||
        (ImagePath((uint)editor) is { } path && path.Equals(ImagePath(foreground),StringComparison.OrdinalIgnoreCase)));

    public static bool Skip(nint window,uint pid)
    {
        if (pid==0 || !GetClientRect(window,out var client)) return true;
        var screen=Screen.FromHandle(window).Bounds;
        // Client coordinates always start at (0,0); a maximized window still has a title bar.
        bool fullscreen=client.Width>=screen.Width && client.Height>=screen.Height;
        var cls=new StringBuilder(256);
        if (GetClassName(window,cls,cls.Capacity)==0) return true;
        var path=ImagePath(pid);
        return path==null || Matches(path,cls.ToString(),fullscreen);
    }
}
