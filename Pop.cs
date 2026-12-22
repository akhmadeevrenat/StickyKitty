using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using Forms=System.Windows.Forms;
namespace StickyKitty {
class Pop:Window {
    public readonly StackPanel Rows=new StackPanel();
    bool dismissed;
    public Pop(string title,int width=300) {
        Width=width;SizeToContent=SizeToContent.Height;WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;
        Title="Sticky Kitty";ShowInTaskbar=false;Topmost=true;
        var card=new Border {CornerRadius=new CornerRadius(20),Padding=new Thickness(12),Margin=new Thickness(10),
            Background=PanelWindow.B("#FAF8F4"),Effect=new System.Windows.Media.Effects.DropShadowEffect {BlurRadius=13,ShadowDepth=3,Opacity=.24}};
        var host=new StackPanel();card.Child=host;Content=card;
        var bar=new DockPanel {Margin=new Thickness(9,0,8,8)};
        var cat=Note.Kitten(2);cat.Width=49;cat.Height=43;cat.Opacity=.88;
        DockPanel.SetDock(cat,Dock.Right);bar.Children.Add(cat);
        bar.Children.Add(PanelWindow.T(title,18,true));
        host.Children.Add(bar);
        host.Children.Add(new ScrollViewer {MaxHeight=Math.Max(180,SystemParameters.WorkArea.Height-155),Content=Rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Escape) Close();};
        Closed+=delegate {dismissed=true;};
    }
    public void Row(string text,string hint,Action action,string color="#FFFFFF") {
        var button=PanelWindow.Btn("",delegate {Close();action();});
        button.Background=PanelWindow.B(color);button.Height=39;
        var line=new DockPanel {Width=Width-84};
        var tip=PanelWindow.T(hint,11,true);tip.Opacity=.72;DockPanel.SetDock(tip,Dock.Right);
        line.Children.Add(tip);
        var label=PanelWindow.T(text,14,true);
        label.TextWrapping=TextWrapping.NoWrap;label.TextTrimming=TextTrimming.CharacterEllipsis;
        line.Children.Add(label);button.Content=line;
        button.MouseEnter+=delegate {button.Background=PanelWindow.B("#DCD0FA");button.Opacity=1;};
        button.MouseLeave+=delegate {button.Background=PanelWindow.B(color);};
        Rows.Children.Add(button);
    }
    public void AtCursor() {
        var p=Forms.Cursor.Position;
        var area=Forms.Screen.FromPoint(p).WorkingArea;
        var handle=new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
        var matrix=System.Windows.Interop.HwndSource.FromHwnd(handle).CompositionTarget.TransformFromDevice;
        var pos=matrix.Transform(new Point(p.X,p.Y));
        var a=matrix.Transform(new Point(area.Left,area.Top));
        var b=matrix.Transform(new Point(area.Right,area.Bottom));
        Measure(new Size(Width,double.PositiveInfinity));
        Left=Math.Max(a.X,Math.Min(pos.X-Width/2,b.X-Width));
        Top=Math.Max(a.Y,Math.Min(pos.Y-8,b.Y-DesiredSize.Height));
        Loaded+=delegate {Top=Math.Max(a.Y,Math.Min(Top,b.Y-ActualHeight));};
        Deactivated+=delegate {if(!dismissed) Dispatcher.BeginInvoke(new Action(delegate {if(!dismissed && !IsActive)Close();}));};
        Show();Activate();
    }
    public static string Ask(string title,string prompt,string action,bool input=false,string initial="") {
        var win=new Pop(title,402);
        win.WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var info=PanelWindow.T(prompt);info.Margin=new Thickness(10,0,10,16);win.Rows.Children.Add(info);
        var box=new TextBox {MaxLength=40,FontSize=16,BorderThickness=new Thickness(0),Padding=new Thickness(6)};
        if(input) {
            win.Rows.Children.Add(new Border {Child=box,CornerRadius=new CornerRadius(12),Background=Brushes.White,
                Padding=new Thickness(5),BorderBrush=PanelWindow.B("#C7B6ED"),BorderThickness=new Thickness(1),Margin=new Thickness(4,0,4,14)});
            box.Text=initial;
            win.Loaded+=delegate {box.Focus();box.SelectAll();};
        }
        var buttons=new UniformGrid {Columns=2};
        var cancel=PanelWindow.Btn("Отмена",delegate {win.Close();});
        buttons.Children.Add(cancel);
        string answer=null;
        var ok=PanelWindow.Btn(action,delegate {
            if(input && box.Text.Trim().Length==0) {box.Focus();return;}
            answer=input?box.Text.Trim():action;win.Close();
        });
        ok.Background=PanelWindow.B(input?"#B4E4D1":"#FFBFC6");
        ok.IsDefault=input; cancel.IsDefault=!input;
        buttons.Children.Add(ok);win.Rows.Children.Add(buttons);win.ShowDialog();
        return answer;
    }
    public static void Alert(string text,string title="Sticky Kitty") {
        var win=new Pop(title,390);win.WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var info=PanelWindow.T(text);info.Margin=new Thickness(10,0,10,14);win.Rows.Children.Add(info);
        win.Rows.Children.Add(PanelWindow.Btn("Понятно",delegate {win.Close();}));win.ShowDialog();
    }
}
partial class App {
    Pop trayMenu;
    Pop MakeTrayMenu() {
        var menu=new Pop("Sticky Kitty",372);
        menu.Row("＋  Создать заметку",Describe(Shortcuts[1]),Add,"#FFE8A8");
        menu.Row(hidden?"Показать заметки":"Скрыть заметки",Describe(Shortcuts[0]),Toggle);
        menu.Row("Настройки",Describe(Shortcuts[3]),delegate {Panel(false);},"#E6DCFF");
        menu.Row("Мой котик","",delegate {Panel(false);panel.EditPet();},"#C5EBDC");
        menu.Row("Корзина и игры",Describe(Shortcuts[2]),delegate {Panel(true);});
        menu.Row("Удалить все…",Describe(Shortcuts[4]),ClearNotes,"#FFE3E4");
        menu.Row("Что нового","v"+VersionName,delegate {Pop.Alert(News);});
        menu.Row("Выйти","",Quit);
        return menu;
    }
    void TrayClick(object sender,Forms.MouseEventArgs args) {
        if(trayMenu!=null && trayMenu.IsVisible)trayMenu.Close();
        if(args.Button==Forms.MouseButtons.Right) {
            trayMenu=MakeTrayMenu();trayMenu.AtCursor();return;
        }
        if(args.Button!=Forms.MouseButtons.Left)return;
        if(panel==null)Panel(false);
        else {panel.Show();panel.WindowState=WindowState.Normal;panel.Activate();}
    }
}
}
