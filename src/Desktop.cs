using System;
using System.Windows;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;
using Screen=System.Windows.Forms.Screen;

sealed partial class Pet
{
    Preferences prefs=Preferences.Read(RingOptions.Folder);
    Rect work;
    double refresh;
    Forms.NotifyIcon tray;
    bool editing;
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int style);
    internal static Rect WorkArea(System.Drawing.Rectangle bounds,System.Windows.Media.Matrix transform)
    {
        return new Rect(transform.Transform(new Point(bounds.Left,bounds.Top)),
            transform.Transform(new Point(bounds.Right,bounds.Bottom)));
    }
    void SetThrough(bool through)
    {
        var hwnd=new WindowInteropHelper(this).Handle;
        int style=GetWindowLong(hwnd,-20);
        SetWindowLong(hwnd,-20,through ? style|32 : style & ~32);
    }
    void Remember()
    {
        try { prefs.Save(RingOptions.Folder); }
        catch(System.IO.IOException) {} catch(UnauthorizedAccessException) {}
    }
    void RefreshScreen(bool center)
    {
        Screen target=Screen.PrimaryScreen;
        foreach(var s in Screen.AllScreens)
            if(s.DeviceName==prefs.Screen) target=s;
        if(target==null) return;
        var transform=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
        var next=WorkArea(target.WorkingArea,transform);
        if(!center && next==work) return;
        work=next;
        double scale=Math.Min(prefs.Size/100.0,Math.Min(work.Width/196,work.Height/190));
        Width=196*scale;
        Height=190*scale;
        var m=sprite.Motion;
        Rect bounds=Limits();
        if(center) m.X=work.Left+bounds.Width*.35;
        m.X=Math.Max(bounds.Left,Math.Min(bounds.Right,m.X));
        m.Height=Math.Min(bounds.Height,m.Height);
        Display();
    }
    void ApplyDesktop(bool center)
    {
        Topmost=prefs.Top;
        SetThrough(prefs.Through);
        work=Rect.Empty;
        RefreshScreen(center);
    }
    void Settings()
    {
        if(editing) return;
        editing=true;
        timer.Stop();
        sprite.Motion.Call.Cancel();
        Display();
        try {
            var dialog=new DesktopDialog(prefs){Owner=this};
            if(dialog.ShowDialog()==true) {
                bool relocate=prefs.Screen!=dialog.Result.Screen;
                prefs=dialog.Result;
                ApplyDesktop(relocate);
            }
        } finally { editing=false; timer.Start(); }
    }
    void RestoreMouse()
    {
        prefs.Through=false;
        SetThrough(false);
        Remember();
    }
    void SetupDesktop()
    {
        var trayMenu=new Forms.ContextMenuStrip();
        trayMenu.Items.Add("恢復滑鼠操作",null,delegate { RestoreMouse(); });
        trayMenu.Items.Add("移回主螢幕",null,delegate {
            sprite.Motion.Call.Cancel();
            prefs.Screen=Screen.PrimaryScreen.DeviceName;
            sprite.Motion.Height=0;
            RestoreMouse();
            RefreshScreen(true);
        });
        trayMenu.Items.Add("桌面設定…",null,delegate { Dispatcher.BeginInvoke(new Action(Settings)); });
        trayMenu.Items.Add("關閉瘸哥",null,delegate { if(!editing) Close(); });
        tray=new Forms.NotifyIcon {Text="瘸哥桌寵 · 點一下恢復滑鼠操作",
            Icon=System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath),
            ContextMenuStrip=trayMenu,Visible=true};
        tray.MouseClick+=delegate(object sender,Forms.MouseEventArgs e) {
            if(e.Button==Forms.MouseButtons.Left) RestoreMouse();
        };
        Closed+=delegate { tray.Visible=false; tray.Icon.Dispose(); tray.Dispose(); trayMenu.Dispose(); };
        ApplyDesktop(true);
        if(prefs.Check) CheckRelease(true);
    }
    void FollowPointer(Point point)
    {
        var m=sprite.Motion;
        if(!m.Pressed) return;
        var pixel=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.Transform(point);
        var target=Screen.FromPoint(new System.Drawing.Point((int)pixel.X,(int)pixel.Y));
        if(target!=null && !work.Contains(point) && target.DeviceName!=prefs.Screen) {
            double oldBottom=work.Bottom;
            prefs.Screen=target.DeviceName;
            RefreshScreen(false);
            m.ChangeFloor(work.Bottom-oldBottom);
        }
    }

}
