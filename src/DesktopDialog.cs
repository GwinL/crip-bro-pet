using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms=System.Windows.Forms;

sealed class Preferences
{
    public int Size=100;
    public string Screen="";
    public bool Top=true, Through, Eco, Check=true;
    public static readonly int[] Sizes={60,80,100,125,150,200};
    public static Preferences Read(string folder)
    {
        var p=new Preferences();
        try {
            var lines=File.ReadAllLines(Path.Combine(folder,"desktop.txt"));
            int n;
            if(lines.Length==6 && int.TryParse(lines[0],out n) && Array.IndexOf(Sizes,n)>=0) {
                p.Size=n; p.Screen=lines[1]; p.Top=lines[2]=="1";
                p.Through=lines[3]=="1"; p.Eco=lines[4]=="1"; p.Check=lines[5]=="1";
            }
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
        return p;
    }
    public void Save(string folder)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder,"desktop.txt"),new[]{Size.ToString(),Screen,
            Top?"1":"0",Through?"1":"0",Eco?"1":"0",Check?"1":"0"});
    }
}

sealed class DesktopDialog : Window
{
    internal Preferences Result;
    readonly ComboBox size=new ComboBox(), screen=new ComboBox();
    readonly CheckBox top=Toggle("保持在其他視窗上方"), pass=Toggle("滑鼠穿透"), eco=Toggle("省電模式"),
        check=Toggle("啟動時檢查 GitHub 更新"), login=Toggle("登入 Windows 時啟動");
    readonly StackPanel body=new StackPanel {Margin=new Thickness(24,18,24,22)};
    static CheckBox Toggle(string label)
    {
        return new CheckBox {Content=label,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0,12,0,0)};
    }
    void Text(string s,int pixels,Brush color)
    {
        body.Children.Add(new TextBlock {Text=s,FontSize=pixels,Foreground=color,Margin=new Thickness(0,6,0,6)});
    }
    Button ButtonFor(string name,Action action,bool primary)
    {
        var button=new Button {Content=name,Background=primary ? Brushes.Teal : Brushes.WhiteSmoke,
            Foreground=primary ? Brushes.White : Brushes.DarkSlateGray,BorderThickness=new Thickness(0),
            Margin=new Thickness(0,0,8,0),Padding=new Thickness(14,7,14,7)};
        button.Click+=delegate {action();};
        return button;
    }
    internal static readonly string Shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"CripBroPet.lnk");
    internal static void Login(bool enable)
    {
        if(enable==File.Exists(Shortcut)) return;
        if(!enable) { File.Delete(Shortcut); return; }
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(Shortcut);
        link.TargetPath=Forms.Application.ExecutablePath;
        link.WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory;
        link.Save();
    }
    internal DesktopDialog(Preferences p)
    {
        Title="瘸哥桌寵 · 桌面設定";
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        SizeToContent=SizeToContent.Height;
        ResizeMode=ResizeMode.NoResize;
        Width=410; Topmost=true;
        FontFamily=new FontFamily("Microsoft JhengHei UI");
        FontSize=14;
        Background=Brushes.White;
        Foreground=Brushes.DarkSlateGray;
        Content=body;
        Text("桌面設定",22,Brushes.Teal);
        Text("角色大小",14,Brushes.DarkSlateGray);
        foreach(int n in Preferences.Sizes) size.Items.Add(n+"%");
        size.SelectedIndex=Array.IndexOf(Preferences.Sizes,p.Size);
        size.Padding=screen.Padding=new Thickness(7);
        body.Children.Add(size);
        Text("活動螢幕",14,Brushes.DarkSlateGray);
        int index=0;
        foreach(var display in Forms.Screen.AllScreens) {
            screen.Items.Add(new ComboBoxItem {Tag=display.DeviceName,Content="螢幕 "+(++index)+"    "+
                display.Bounds.Width+" × "+display.Bounds.Height+(display.Primary ? "    主螢幕" : "")});
            if(display.DeviceName==p.Screen || (screen.SelectedIndex<0 && display.Primary)) screen.SelectedIndex=index-1;
        }
        body.Children.Add(screen);
        top.IsChecked=p.Top; pass.IsChecked=p.Through; eco.IsChecked=p.Eco;
        login.IsChecked=File.Exists(Shortcut); check.IsChecked=p.Check;
        body.Children.Add(top);
        body.Children.Add(pass);
        Text("點一下通知區的瘸哥圖示即可恢復滑鼠操作。",12,Brushes.SlateGray);
        body.Children.Add(eco);
        body.Children.Add(login);
        body.Children.Add(check);
        Text("更新前會詢問。關閉自動檢查即可離線使用。",12,Brushes.SlateGray);
        var buttons=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,14,0,0)};
        buttons.Children.Add(ButtonFor("套用",Apply,true));
        buttons.Children.Add(ButtonFor("取消",Close,false));
        buttons.Children.Add(ButtonFor("恢復預設",delegate {
            size.SelectedIndex=Array.IndexOf(Preferences.Sizes,100);
            foreach(ComboBoxItem item in screen.Items)
                if((string)item.Tag==Forms.Screen.PrimaryScreen.DeviceName) screen.SelectedItem=item;
            top.IsChecked=check.IsChecked=true;
            pass.IsChecked=eco.IsChecked=login.IsChecked=false;
        },false));
        body.Children.Add(buttons);
    }
    void Apply()
    {
        try {
            var p=new Preferences { Size=Preferences.Sizes[size.SelectedIndex],
                Screen=(string)((ComboBoxItem)screen.SelectedItem).Tag,Top=top.IsChecked==true,
                Through=pass.IsChecked==true,Eco=eco.IsChecked==true,Check=check.IsChecked==true };
            Login(login.IsChecked==true);
            p.Save(RingOptions.Folder);
            Result=p;
            DialogResult=true;
        } catch(Exception ex) { MessageBox.Show(this,ex.Message,"無法套用桌面設定"); }
    }
}
