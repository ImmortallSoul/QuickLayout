using System;
using System.IO;

sealed class ManualShortcut
{
    public static readonly string[] Names={"Ctrl + Shift","Alt + Shift","Ctrl + Alt","Отключено"};
    static readonly int[] Masks={3,6,5,0};
    internal static readonly string SettingsDirectory=
#if PORTABLE
        Path.Combine(AppContext.BaseDirectory,"Settings");
#else
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QuickLayout");
#endif
    static readonly string FileName=Path.Combine(SettingsDirectory,"shortcut.txt");
    public int Index {get;private set;}
    int held;
    public bool Held=>held!=0;
    bool armed, cancelled;
    nint origin;

    public void Load()
    {
        try
        {
            if (File.Exists(FileName))
                Index=Math.Max(0,Array.IndexOf(Names,File.ReadAllText(FileName).Trim()));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Index=0; }
    }

    public void Save(int index)
    {
        Index=index;
        Cancel();
        Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
        File.WriteAllText(FileName,Names[index]);
    }

    public void Cancel() { armed=false; cancelled=true; }

    // Ctrl may stay down across many Shift taps. Never fire on keydown or auto-repeat.
    public bool Update(int key,bool down,nint window)
    {
        int bit=key switch { 0xA2 or 0xA3 or 17=>1, 0xA0 or 0xA1 or 16=>2,
            0xA4 or 0xA5 or 18=>4, _=>0 };
        if (bit==0)
        {
            // Releasing the last typed letter while holding Ctrl is not Ctrl+letter.
            if (down && held!=0) Cancel();
            return false;
        }
        if (down)
        {
            if (held==0) { origin=window; cancelled=false; }
            held|=bit;
            if ((held & ~Masks[Index])!=0) Cancel();
            if (held==Masks[Index] && !cancelled) armed=true;
            return false;
        }
        if ((held & bit)==0) return false;
        held&=~bit;
        if (held!=0 && !(Index==0 && held==1 && bit==2)) return false;
        bool fire=armed && origin==window && window!=0;
        armed=false;
        return fire;
    }
}
