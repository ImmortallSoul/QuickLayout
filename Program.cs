using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using static Native;

static class Program
{
    static readonly Hook keyboard = Keyboard, mouse = Mouse;
    static readonly WinEvent activated=OnActivation;
    static nint warmWindow;
    static long lastWarm;
    static nint lastWindow;
    static readonly AutoResetEvent ready = new(false);
    static volatile bool paused;
    static volatile bool hints=true;
    static int revision;
    static int preferred = Words.Ru;
    static int chordLanguage;
    internal static readonly ManualShortcut Shortcut=new();
    record Request(nint Window, int Revision, long Time,bool Manual,bool Idle=false,bool ShiftTwo=false,int Source=0);
    static Request? pending;
    static readonly ConcurrentQueue<Request> manualSteps=new();
    static nint musicWindow;
    static readonly System.Threading.Timer musicIdle=new(_=>{
        var request=Interlocked.Exchange(ref musicPending,null);
        if (request==null || !Valid(request)) return;
        if (Interlocked.CompareExchange(ref pending,request,null)==null) ready.Set();
    });
    static Request? musicPending;

    static void OnActivation(nint hook,uint kind,nint window,int obj,int child,uint thread,uint time)
    {
        if (paused || window==0) return;
        var foreground=GetForegroundWindow();
        if (foreground==0) return;
        if (foreground!=lastWindow)
            Interlocked.Exchange(ref musicWindow,0);
        long now=Environment.TickCount64;
        if (foreground==lastWindow && now-lastWarm<100) return;
        lastWindow=foreground;
        lastWarm=now;
        Interlocked.Exchange(ref warmWindow,foreground);
        ready.Set();
    }

    // Initialize UI Automation on focus, without retrieving or caching any text.
    static void Warm(nint window)
    {
        if (paused || window==0 || window!=GetForegroundWindow()) return;
        GetWindowThreadProcessId(window,out uint pid);
        if (Exclusions.Skip(window,pid) || window!=GetForegroundWindow()) return;
        var field=AutomationElement.FocusedElement;
        if (field!=null && Exclusions.SameApplication(field.Current.ProcessId,pid) && InputField(field.Current))
        {
            if (IsMusicField(field)) Interlocked.Exchange(ref musicWindow,window);
            field.TryGetCurrentPattern(TextPattern.Pattern,out _);
        }
    }

    static nint Keyboard(int code, nint msg, nint data)
    {
        if (code >= 0 && msg is 0x100 or 0x101 or 0x104 or 0x105)
        {
            bool down=msg is 0x100 or 0x104;
            if ((Marshal.ReadInt32(data,8) & 16)==0)
            {
                int key=Marshal.ReadInt32(data);
                bool modifier=key is >=0xA0 and <=0xA5 or 16 or 17 or 18;
                nint window=modifier || (down && key==32) ? GetForegroundWindow() : 0;
                if (!modifier && down) Interlocked.Increment(ref revision);
                // Windows can change layouts before both modifiers have been released.
                if (modifier && down && !Shortcut.Held && window!=0)
                    chordLanguage=Language(window);
                bool manual=Shortcut.Update(key,down,window);
                if (!paused && down && key==0x32 && GetAsyncKeyState(16)<0 &&
                    GetAsyncKeyState(17)>=0 && GetAsyncKeyState(18)>=0)
                {
                    Interlocked.Exchange(ref pending,new Request(GetForegroundWindow(),
                        Volatile.Read(ref revision),Environment.TickCount64,false,ShiftTwo:true));
                    ready.Set();
                }
                else if (!paused && window!=0 && (manual || (down && key==32)))
                    Queue(window,Volatile.Read(ref revision),manual);
                else if (!paused && down && (key is >=65 and <=90 or >=186 and <=222))
                {
                    var music=Volatile.Read(ref musicWindow);
                    if (music!=0 && music==GetForegroundWindow())
                    {
                        Interlocked.Exchange(ref musicPending,new Request(music,Volatile.Read(ref revision),
                            Environment.TickCount64,false,true));
                        musicIdle.Change(240,Timeout.Infinite);
                    }
                }
            }
        }
        return CallNextHookEx(0,code,msg,data);
    }

    static void Queue(nint window,int id,bool manual)
    {
        var request=new Request(window,id,Environment.TickCount64,manual,Source:chordLanguage);
        if (manual)
        {
            Interlocked.Exchange(ref musicPending,null);
            Interlocked.Exchange(ref pending,null);
            manualSteps.Enqueue(request);
        }
        else Interlocked.Exchange(ref pending,request);
        ready.Set();
    }

    static nint Mouse(int code,nint msg,nint data)
    {
        if (code >= 0 && msg is 0x201 or 0x204 or 0x207)
        {
            Shortcut.Cancel();
            Interlocked.Increment(ref revision);
        }
        return CallNextHookEx(0,code,msg,data);
    }

    internal static bool ModifiersAllowed(bool manual,int shortcut,bool ctrl,bool shift,bool alt,bool win)
    {
        if (alt || win) return false;
        if (manual && shortcut==0 && ctrl) return true; // next Shift may already be down
        return !ctrl && !shift;
    }

    // Even a space or delayed search must not apply after a click or new input.
    static bool Valid(Request request) =>
        !paused &&
        request.Revision==Volatile.Read(ref revision) &&
        Environment.TickCount64-request.Time < (request.Manual ? 1200 : request.Idle ? 640 : 400) &&
        request.Window == GetForegroundWindow() &&
        ModifiersAllowed(request.Manual,Shortcut.Index,GetAsyncKeyState(17)<0,GetAsyncKeyState(16)<0,
            GetAsyncKeyState(18)<0,GetAsyncKeyState(91)<0 || GetAsyncKeyState(92)<0);

    internal static bool InputField(AutomationElement.AutomationElementInformation info) =>
        !info.IsPassword && info.HasKeyboardFocus && info.IsEnabled &&
        (info.ControlType==ControlType.Edit || info.ControlType==ControlType.Document ||
         (info.ControlType==ControlType.ComboBox &&
          (info.FrameworkId=="Gecko" || IsMusicSearch(info.FrameworkId,info.AutomationId,info.ClassName))));

    internal static bool IsMusicSearch(string framework,string id,string css) =>
        framework=="Chrome" && id=="input" &&
        Array.IndexOf(css.Split(' '),"ytmusic-search-box")>=0;

    static bool IsMusicField(AutomationElement field)
    {
        var info=field.Current;
        return info.ControlType==ControlType.ComboBox &&
            IsMusicSearch(info.FrameworkId,info.AutomationId,info.ClassName);
    }

    static bool CheckMusic(Request request,AutomationElement field,int lang)
    {
        Interlocked.Exchange(ref musicWindow,request.Window);
        if (!field.TryGetCurrentPattern(ValuePattern.Pattern,out var obj)) return false;
        var value=(ValuePattern)obj;
        if (value.Current.IsReadOnly) return true;
        string text=value.Current.Value;
        if (!request.Idle && !text.EndsWith(' ') && !text.EndsWith('\u00a0')) return false;
        if (request.Idle && !text.Contains(' ') && !text.Contains('\u00a0')) return true;
        var result=Words.Search(text,lang,preferred,hints);
        if (result==null) return true;
        if (!field.TryGetCurrentPattern(TextPattern.Pattern,out var patternObj)) return false;
        var pattern=(TextPattern)patternObj;
        var ranges=pattern.GetSelection();
        if (ranges.Length!=1) return false;
        var selection=ranges[0];
        // Never overwrite a partial selection or move the cursor out of the middle of a query.
        string selected=selection.GetText(257);
        if (selected.Length>0 && selected!=text) return false;
        if (selected.Length==0)
        {
            // Electron may expose the caret just past DocumentRange.End even
            // when the entire query is before it. Compare actual text instead.
            var prefix=pattern.DocumentRange;
            prefix.MoveEndpointByRange(TextPatternRangeEndpoint.End,selection,TextPatternRangeEndpoint.Start);
            if (prefix.GetText(257)!=text) return false;
        }
        var layout=FindLayout(result.Language);
        if (layout==0 || !InputField(field.Current) || value.Current.Value!=text ||
            Language(request.Window)!=lang || !Valid(request)) return true;
        // Do not select the whole query while the user may be typing the next word.
        if (selected.Length==0)
        {
            value.SetValue(result.Text);
            FinishValueChange(request,field,value,text,result.Text,layout);
            return true;
        }
        Replace(request.Window,lang,result.Language,result.Text,
            ()=>InputField(field.Current) && value.Current.Value==text &&
                pattern.GetSelection() is [var current] && current.GetText(257)==text && Valid(request),selected:true);
        return true;
    }

    static bool FinishValueChange(Request request,AutomationElement field,ValuePattern value,
        string original,string replacement,nint layout)
    {
        // Chromium can acknowledge SetValue before the updated value is visible.
        for (int i=0;i<12 && Valid(request) && value.Current.Value==original;i++) Thread.Sleep(8);
        if (value.Current.Value!=replacement || !InputField(field.Current) || !Valid(request)) return false;
        if (!PostMessageW(request.Window,0x50,0,layout)) return false;
        if (field.TryGetCurrentPattern(TextPattern.Pattern,out object caretObj))
        {
            var end=((TextPattern)caretObj).DocumentRange;
            end.MoveEndpointByRange(TextPatternRangeEndpoint.Start,end,TextPatternRangeEndpoint.End);
            if (field.Current.HasKeyboardFocus && Valid(request)) end.Select();
        }
        return true;
    }

    static string? ReadSuffix(AutomationElement field,int limit=26)
    {
        var info = field.Current;
        if (!InputField(info) || !field.TryGetCurrentPattern(TextPattern.Pattern, out object obj)) return null;
        var pattern=(TextPattern)obj;
        var ranges = pattern.GetSelection();
        if (ranges.Length != 1) return null;
        var range = ranges[0];
        if (range.CompareEndpoints(TextPatternRangeEndpoint.Start,range,TextPatternRangeEndpoint.End)!=0)
            return null;
        range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start,TextUnit.Character,-limit);
        if (info.FrameworkId=="Gecko")
        {
            // Gecko can move the range backwards into the label outside an HTML input.
            var fieldRange=pattern.DocumentRange;
            if (range.CompareEndpoints(TextPatternRangeEndpoint.Start,fieldRange,TextPatternRangeEndpoint.Start)<0)
                range.MoveEndpointByRange(TextPatternRangeEndpoint.Start,fieldRange,TextPatternRangeEndpoint.Start);
        }
        // A UIA character may occupy several UTF-16 units. GetText truncates
        // from the right; a truncated result is not the text next to the caret.
        int cap=limit*4;
        var text=range.GetText(cap+1);
        if (text.Length>cap) return null;
        if (text.Length>limit) text=text[^limit..];
        return text.Replace('\u00a0',' ');
    }

    static void ConvertField(Request request,AutomationElement field,int lang)
    {
        bool Current()=>InputField(field.Current) && Language(request.Window)==lang && Valid(request);
        // The current field contents determine the direction on every tap.
        int source=request.Source==0 ? lang : request.Source;
        if (!Current()) return;
        string? unchanged=null;
        if (field.TryGetCurrentPattern(ValuePattern.Pattern,out object valueObj))
        {
            var value=(ValuePattern)valueObj;
            if (value.Current.IsReadOnly) return;
            string original=value.Current.Value;
            // Some web editors expose an empty ValuePattern beside a populated TextPattern.
            if (original.Length>0)
            {
                var result=Words.Manual(original,source);
                if (result==null) return;
                var layout=FindLayout(result.Language);
                if (layout==0 || value.Current.Value!=original || !Current()) return;
                try
                {
                    value.SetValue(result.Text);
                    if (FinishValueChange(request,field,value,original,result.Text,layout)) return;
                }
                catch (Exception e) when (e is InvalidOperationException or NotSupportedException or COMException)
                { /* Fall through only if the original text is still present. */ }
                if (!Current() || value.Current.Value!=original) return;
                unchanged=original;
            }
        }
        if (!field.TryGetCurrentPattern(TextPattern.Pattern,out object textObj)) return;
        var pattern=(TextPattern)textObj;
        var range=pattern.DocumentRange;
        if (range.GetAttributeValue(TextPattern.IsReadOnlyAttribute) is not false) return;
        string text=range.GetText(4097);
        if (unchanged!=null && unchanged!=text) return;
        // Never inject Enter into a chat. Multiline replacement requires ValuePattern.
        if (text.AsSpan().IndexOfAny('\n','\r','\t')>=0) return;
        var correction=Words.Manual(text,source);
        if (correction==null) return;
        var targetLayout=FindLayout(correction.Language);
        if (targetLayout==0 ||
            pattern.DocumentRange.GetText(4097)!=text || !Current()) return;
        range.Select();
        var selection=pattern.GetSelection();
        if (selection.Length!=1 || selection[0].GetText(4097)!=text ||
            pattern.DocumentRange.GetText(4097)!=text) return;
        Replace(request.Window,lang,correction.Language,correction.Text,
            ()=>pattern.GetSelection() is [var selected] && selected.GetText(4097)==text && Current(),selected:true);
    }

    static void Check(Request request)
    {
        // Allow the last modifier release and Windows layout change to finish.
        if (request.Manual)
        {
            if (request.Revision!=Volatile.Read(ref revision)) return;
            Thread.Sleep(25);
            while (GetAsyncKeyState(16)<0 && Valid(request)) Thread.Sleep(5);
        }
        if (request.ShiftTwo)
            while (GetAsyncKeyState(16)<0 && Environment.TickCount64-request.Time<300 &&
                request.Revision==Volatile.Read(ref revision)) Thread.Sleep(5);
        if (!Valid(request)) return;
        GetWindowThreadProcessId(request.Window,out uint pid);
        if (Exclusions.Skip(request.Window,pid) || !Valid(request)) return;
        int lang = Language(request.Window);
        if (!request.Manual && lang is not (Words.En or Words.Ru or Words.Uk)) return;
        if (request.ShiftTwo && lang==Words.En) return;
        if (!request.Manual && lang != Words.En) preferred=lang;
        // A newly opened chat may expose its editor only after Space has been delivered.
        AutomationElement? editor=null;
        for (int i=0;i<8 && Valid(request);i++)
        {
            if (i>0) Thread.Sleep(8);
            if (!Valid(request)) return;
            var field=editor ?? AutomationElement.FocusedElement;
            if (field==null || !Exclusions.SameApplication(field.Current.ProcessId,pid)) continue;
            if (field.Current.IsPassword) return;
            if (request.Manual)
            {
                if (!InputField(field.Current)) continue;
                ConvertField(request,field,Language(request.Window));
                return;
            }
            if (request.ShiftTwo)
            {
                string? prefix=ReadSuffix(field,66);
                if (prefix==null || !prefix.EndsWith('"')) continue;
                var mail=Words.AfterShiftTwo(prefix);
                if (mail!=null && ReadSuffix(field,66)==prefix)
                {
                    Replace(request.Window,lang,mail.Language,mail.Text,
                        ()=>InputField(field.Current) && Valid(request),remove:1);
                }
                return;
            }
            if (IsMusicField(field) && InputField(field.Current))
            {
                if (CheckMusic(request,field,lang)) return;
                continue;
            }
            if (request.Idle) return;
            if (editor!=null && !field.Current.HasKeyboardFocus) return;
            string? suffix=ReadSuffix(field);
            if (suffix!=null) editor=field;
            if (suffix==null || !suffix.EndsWith(' ')) continue;
            if (!Valid(request)) return;
            var edit=Words.SpaceEdit(suffix,lang,preferred,hints);
            if (edit!=null && ReadSuffix(field)==suffix)
                Replace(request.Window,lang,edit.Language,edit.Text,
                    ()=>InputField(field.Current) && Valid(request),remove:edit.Remove);
            return;
        }
    }

    static Request? NextRequest()
    {
        if (!manualSteps.TryDequeue(out var request))
            return Interlocked.Exchange(ref pending,null);
        if (!manualSteps.IsEmpty || Volatile.Read(ref pending)!=null) ready.Set();
        return request;
    }

    // Called by --test in a separate process before hooks or the worker are started.
    internal static bool TestManualQueue()
    {
        for (int i=1;i<=30;i++) Queue(1,i,true);
        for (int i=1;i<=30;i++)
            if (!ready.WaitOne(0) || NextRequest() is not { Manual:true } request || request.Revision!=i)
                return false;
        return !ready.WaitOne(0) && NextRequest()==null;
    }

    static void Worker()
    {
        _ = AutomationElement.RootElement;
        while (ready.WaitOne())
        {
            var warm=Interlocked.Exchange(ref warmWindow,0);
            var request=NextRequest();
            try
            {
                if (request!=null) Check(request);
                else Warm(warm);
            }
            catch (Exception e) when (e is ElementNotAvailableException or InvalidOperationException
                or COMException or ArgumentException or UnauthorizedAccessException or NotSupportedException)
            { /* Editor closed or does not support UI Automation. */ }
        }
    }

    static int TypingTest(bool manual=false)
    {
        using var form=new Form { Text=manual ? "QuickLayout — Ctrl+Shift" : "QuickLayout — проверка запятых",
            StartPosition=FormStartPosition.CenterScreen };
        using var box=new TextBox { Multiline=true,Dock=DockStyle.Fill };
        form.Controls.Add(box);
        int status=10;
        form.Shown+=async (_,_)=>{
            try
            {
                form.BringToFront();
                form.Activate();
                box.Focus();
                if (!box.Focused)
                {
                    var handle=box.Handle;
                    try { await System.Threading.Tasks.Task.Run(()=>AutomationElement.FromHandle(handle).SetFocus()); }
                    catch (Exception e) when (e is InvalidOperationException or COMException) { status=20; return; }
                }
                PostMessageW(form.Handle,0x50,0,FindLayout(Words.Ru));
                await System.Threading.Tasks.Task.Delay(150);
                var window=form.Handle;
                if (manual)
                {
                    var chord=new ManualShortcut();
                    new Thread(Worker){ IsBackground=true }.Start();
                    box.Text="qzxqs";
                    chordLanguage=Language(window);
                    chord.Update(162,true,window);
                    foreach (var (expected,layout) in new[]{("йячйі",Words.Uk),("qzxqs",Words.En),
                        ("мы",Words.Ru),("vs",Words.En),("привіт",Words.Uk),("ghbdsn",Words.En)})
                    {
                        if (window!=GetForegroundWindow()) { status=20; return; }
                        if (!box.Focused) { status=23; return; }
                        if (status==12) box.Text="vs";
                        if (status==14) box.Text="ghbdsn";
                        box.SelectionStart=box.TextLength;
                        chord.Update(160,true,window);
                        if (!chord.Update(160,false,window)) { status=22; return; }
                        Queue(window,Volatile.Read(ref revision),true);
                        status++;
                        for (int i=0;i<65 && (box.Text!=expected || Language(window)!=layout);i++)
                            await System.Threading.Tasks.Task.Delay(20);
                        if (box.Text!=expected || Language(window)!=layout) return;
                        await System.Threading.Tasks.Task.Delay(100);
                    }
                    status=chord.Update(162,false,window) ? 22 : 0;
                    return;
                }
                foreach (var (input,expected) in new[]{("Кстати ","Кстати, "),
                    ("Хотел но забыл ","Хотел, но забыл "),("и   ","и   ")})
                {
                    if (!box.Focused || window!=GetForegroundWindow()) { status=20; return; }
                    if (Language(window)!=Words.Ru) { status=21; return; }
                    box.Text=input;
                    box.SelectionStart=input.Length;
                    var request=new Request(window,revision,Environment.TickCount64,false);
                    await System.Threading.Tasks.Task.Run(()=>Check(request));
                    await System.Threading.Tasks.Task.Delay(100);
                    status++;
                    if (box.Text!=expected) return;
                }
                status=0;
            }
            finally { form.Close(); }
        };
        Application.Run(form);
        return status;
    }

    [STAThread]
    static int Main(string[] args)
    {
        Words.Load();
        if (args is ["--test"])
            return Tests.Run();
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        hints=Dashboard.ReadRule();
        Shortcut.Load();
        if (args is ["--ui-test"]) return Dashboard.Test();
        if (args is ["--typing-test"]) return TypingTest();
        if (args is ["--manual-test"]) return TypingTest(true);
        using var mutex = new Mutex(true,@"Local\QuickLayout.Desktop",out bool first);
        if (!first) return 0;
        new Thread(Worker){ IsBackground=true }.Start();
        nint kb = SetWindowsHookExW(13,keyboard,GetModuleHandleW(0),0);
        nint ms = SetWindowsHookExW(14,mouse,GetModuleHandleW(0),0);
        if (kb==0 || ms==0)
        {
            MessageBox.Show("Не удалось подключить обработчики ввода.","QuickLayout");
            return 2;
        }
        var foregroundHook=SetWinEventHook(3,3,0,activated,0,0,0); // EVENT_SYSTEM_FOREGROUND
        var focusHook=SetWinEventHook(0x8005,0x8005,0,activated,0,0,0); // EVENT_OBJECT_FOCUS
        try
        {
            using var dashboard = new Dashboard(hints,(pause,rule)=>{
                paused=pause;
                hints=rule;
                Interlocked.Increment(ref revision);
            });
            dashboard.StartTray();
            OnActivation(0,0,GetForegroundWindow(),0,0,0,0);
            Application.Run();
            return 0;
        }
        finally
        {
            if (foregroundHook!=0) UnhookWinEvent(foregroundHook);
            if (focusHook!=0) UnhookWinEvent(focusHook);
            UnhookWindowsHookEx(kb);
            UnhookWindowsHookEx(ms);
        }
    }

}
