using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

sealed class Dashboard : Form
{
    static readonly Color Ink=Color.FromArgb(24,32,48), Muted=Color.FromArgb(84,99,121),
        Accent=Color.FromArgb(46,78,205), Paper=Color.FromArgb(243,246,251);
    static readonly string RuleFile=Path.Combine(ManualShortcut.SettingsDirectory,"disable-uk-hints");
    public static bool ReadRule()=>!File.Exists(RuleFile);

    readonly NotifyIcon tray=new();
    readonly ContextMenuStrip menu=new();
    readonly Icon activeIcon=MakeIcon(Accent), idleIcon=MakeIcon(Muted);
    readonly ToolStripMenuItem pauseItem=new();
    readonly Label status;
    readonly Button pause;
    readonly CheckBox rule;
    readonly TextBox sample;
    readonly Action<bool,bool> changed;
    bool paused;

    [DllImport("user32.dll")] static extern bool DestroyIcon(nint icon);
    static Icon MakeIcon(Color color)
    {
        using var bitmap=new Bitmap(64,64);
        using var g=Graphics.FromImage(bitmap);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var fill=new SolidBrush(color);
        g.FillEllipse(fill,0,0,64,64);
        using var pen=new Pen(Color.White,6);
        g.DrawEllipse(pen,15,13,32,34);
        g.DrawLine(pen,35,36,49,50);
        var handle=bitmap.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }

    Label Caption(string text,int x,int y,int w,int h,float size,bool bold=false)
    {
        var label=new Label {Text=text,Bounds=new(x,y,w,h),TextAlign=ContentAlignment.MiddleLeft,
            Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=bold?Ink:Muted};
        Controls.Add(label);
        return label;
    }

    Button ActionButton(string text,int x,int y,int w,Action action)
    {
        var button=new Button {Text=text,Bounds=new(x,y,w,34),FlatStyle=FlatStyle.Flat,
            ForeColor=Accent,BackColor=Color.White,Cursor=Cursors.Hand};
        button.FlatAppearance.BorderSize=0;
        button.Click+=(_,_)=>action();
        Controls.Add(button);
        return button;
    }

    public Dashboard(bool enabled,Action<bool,bool> onChange)
    {
        changed=onChange;
        SuspendLayout();
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        Text="QuickLayout";
        FormBorderStyle=FormBorderStyle.FixedToolWindow;
        StartPosition=FormStartPosition.Manual;
        ShowInTaskbar=false;
        MaximizeBox=MinimizeBox=false;
        ClientSize=new Size(374,426);
        BackColor=Paper;
        ForeColor=Ink;
        Font=new Font("Segoe UI",10);
        status=Caption("",20,14,214,34,14,true);
        pause=ActionButton("",236,15,118,TogglePause);
        Caption("Русский  /  Английский  /  Украинский",20,51,340,26,10);
        rule=new CheckBox {Text="Украинские слова в русской раскладке",Checked=enabled,
            Bounds=new(20,91,334,28),Cursor=Cursors.Hand};
        rule.CheckedChanged+=(_,_)=>{
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(RuleFile)!);
                if (rule.Checked) File.Delete(RuleFile);
                else File.WriteAllText(RuleFile,"disabled");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this,"Настройка действует до перезапуска.","QuickLayout");
            }
            UpdateState();
        };
        Controls.Add(rule);
        Caption("Доп. правила: ы → і, э → є, ны → ні, ъх → їх",20,119,348,24,9);
        Caption("Весь текст",20,153,166,30,10,true);
        var shortcut=new ComboBox {Bounds=new(191,155,163,30),DropDownStyle=ComboBoxStyle.DropDownList,
            AccessibleName="Сменить раскладку всего текста"};
        shortcut.Items.AddRange(ManualShortcut.Names);
        shortcut.SelectedIndex=Program.Shortcut.Index;
        shortcut.SelectionChangeCommitted+=(_,_)=>{
            try { Program.Shortcut.Save(shortcut.SelectedIndex); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { MessageBox.Show(this,"Сочетание действует до перезапуска.","QuickLayout"); }
        };
        Controls.Add(shortcut);
        Caption("EN ↔ кириллица. По умолчанию — украинский.",20,184,334,24,9);
        Caption("Проверка ввода",20,221,330,26,11,true);
        Caption("Набери «ы» в RU или ghbdsn в EN и нажми пробел.",20,248,350,24,9);
        sample=new TextBox {Multiline=true,Bounds=new(20,279,334,77),ForeColor=Ink,
            Font=new Font("Segoe UI",12),BorderStyle=BorderStyle.FixedSingle,AccessibleName="Проверка ввода"};
        Controls.Add(sample);
        ActionButton("Очистить",20,372,109,()=>{sample.Clear(); sample.Focus();});
        ActionButton("Скрыть",245,372,109,Hide);
        menu.Items.Add("Открыть QuickLayout",null,(_,_)=>OpenPanel());
        menu.Items.Add(pauseItem);
        pauseItem.Click+=(_,_)=>TogglePause();
        var startup=new ToolStripMenuItem("Запускать при входе в Windows");
        menu.Items.Add(startup);
        const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
        string command="\""+Application.ExecutablePath+"\"";
        menu.Opening+=(_,_)=>{
            using var key=Registry.CurrentUser.OpenSubKey(run);
            startup.Checked=string.Equals(key?.GetValue("QuickLayout") as string,command,StringComparison.OrdinalIgnoreCase);
        };
        startup.Click+=(_,_)=>{
            try
            {
                using var key=Registry.CurrentUser.CreateSubKey(run);
                if (startup.Checked) key.DeleteValue("QuickLayout",false);
                else key.SetValue("QuickLayout",command);
            }
            catch(Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                MessageBox.Show("Не удалось изменить автозапуск.","QuickLayout");
            }
        };
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выход",null,(_,_)=>Application.Exit());
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=(_,e)=>{if (e.Button==MouseButtons.Left) OpenPanel();};
        FormClosing+=(_,e)=>{
            if (e.CloseReason==CloseReason.UserClosing) { e.Cancel=true; Hide(); }
        };
        VisibleChanged+=(_,_)=>{if (!Visible) sample.Clear();};
        UpdateState();
        ResumeLayout(true);
    }

    void TogglePause()
    {
        paused=!paused;
        UpdateState();
    }

    void UpdateState()
    {
        status.Text=paused?"На паузе":"●  Работает";
        status.ForeColor=paused?Muted:Color.FromArgb(0,119,88);
        pause.Text=pauseItem.Text=paused?"Продолжить":"Пауза";
        pause.BackColor=paused?Accent:Color.White;
        pause.ForeColor=paused?Color.White:Accent;
        tray.Icon=paused?idleIcon:activeIcon;
        tray.Text=paused?"QuickLayout • Пауза":"QuickLayout • RU / EN / UK";
        changed(paused,rule.Checked);
    }

    public void StartTray()
    {
        tray.Visible=true;
        tray.ShowBalloonTip(3000,"QuickLayout","Нажми на значок Q, чтобы открыть настройки.",ToolTipIcon.Info);
    }

    void OpenPanel()
    {
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        Location=new Point(Math.Max(area.Left,area.Right-Width-12),Math.Max(area.Top,area.Bottom-Height-12));
        Show();
        Activate();
        sample.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            tray.Dispose();
            menu.Dispose();
            activeIcon.Dispose();
            idleIcon.Dispose();
        }
        base.Dispose(disposing);
    }

    public static int Test()
    {
        bool stopped=false;
        using var panel=new Dashboard(true,(pause,_)=>stopped=pause);
        if (Exclusions.Skip(panel.Handle,(uint)Environment.ProcessId)) return 3;
        foreach (var app in System.Diagnostics.Process.GetProcessesByName("opencode-desktop"))
            using (app)
                if (app.MainWindowHandle!=0 && Exclusions.Skip(app.MainWindowHandle,(uint)app.Id)) return 4;
        panel.TogglePause();
        if (!stopped) return 1;
        panel.TogglePause();
        using var image=new Bitmap(panel.Width,panel.Height);
        panel.DrawToBitmap(image,panel.ClientRectangle);
        return stopped || panel.sample.Bottom>panel.ClientSize.Height ? 2 : 0;
    }
}
