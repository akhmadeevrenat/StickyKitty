using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using Forms=System.Windows.Forms;
namespace StickyKitty {
class Display {
    public string Name,Label;
    public Rect Area;
    public bool Primary;
    public override string ToString() {return Label;}
    public static Display Nearest(Display[] screens,Point p) {
        return screens.OrderBy(s=>{
            var r=s.Area;
            return (p-new Point(Math.Max(r.Left,Math.Min(r.Right,p.X)),Math.Max(r.Top,Math.Min(r.Bottom,p.Y)))).LengthSquared;
        }).First();
    }
    public static Display[] List() {
        var ratio=SystemParameters.PrimaryScreenWidth/Forms.Screen.PrimaryScreen.Bounds.Width;
        return Forms.Screen.AllScreens.OrderByDescending(s=>s.Primary).Select(s=>{
            var r=s.WorkingArea;
            return new Display {Name=s.DeviceName,Primary=s.Primary,
                Area=new Rect(r.Left*ratio,r.Top*ratio,r.Width*ratio,r.Height*ratio),
                Label="Монитор "+s.DeviceName.Replace(@"\\.\DISPLAY","")+"   ·   "+s.Bounds.Width+" × "+s.Bounds.Height+(s.Primary?"   (основной)":"")};
        }).ToArray();
    }
}
partial class App {
    public string Monitor="";
    public bool AutoUpdates;
    public Display[] Screens=Display.List();
    public Display ScreenFor(string name) {
        string selected=Monitor=="*"?name:Monitor;
        foreach(var screen in Screens)if(screen.Name==selected)return screen;
        return Screens[0];
    }
    public Display At(Point p) {
        if(Monitor!="*")return ScreenFor("");
        return Display.Nearest(Screens,p);
    }
    Display UnderMouse() {return ScreenFor(Forms.Screen.FromPoint(Forms.Cursor.Position).DeviceName);}
    Display dragDisplay;
    bool TestDesktop() {
        var note=notes[0];
        var screens=Screens;
        if(Screens.Length==1)Screens=new[]{screens[0],new Display {Name="Test2",Area=new Rect(-1440,-8,1440,900)}};
        var d=Screens[1];var r=d.Area;
        SaveOptions(false,true,"*");Apply(100,16,100,255);
        BeginMove(note,80);Track(r.X+350,r.Y+10);EndMove(false);
        bool ok=note.DisplayName==d.Name && Math.Abs(note.Top-r.Y)<1 && r.Contains(new Point(note.Left+50,note.Top+70));
        note.SetPinned(this,true);
        note.PlacePin(r,new Rect(r.X+140,r.Y+127,480,390));
        note.CommitPin(this);
        var copy=new Note(this,note.FileName,0);
        ok &= copy.Floating && copy.PinDisplay==d.Name && copy.PinBounds.Width==480 && copy.PinBounds.Height==390;
        copy.DisposeNote();
        Monitor="";Layout();
        ok &= Screens[0].Area.Contains(new Point(note.Left+25,note.Top+25));
        LoadPreferences();Layout();
        ok &= Monitor=="*" && AutoUpdates && Math.Abs(note.Left-(r.X+140))<1;
        note.SetPinned(this,false);
        Screens=screens;Defaults();
        note.DisplayName="";note.Position=-1;note.SaveStyle();Layout();
        return ok && !note.Floating && note.Width==292 && !AutoUpdates;
    }
    void RefreshScreens() {Screens=Display.List();Layout();ShowDeskPet();if(game!=null)game.Close();}
    public void PinChanged(Note n) {
        if(n.Floating) {
            n.PinBounds=new Rect(n.Left,n.Top,n.Width,n.Height);
            n.PinDisplay=At(new Point(n.Left+n.Width/2,n.Top+n.Height/2)).Name;
        }
        if(!n.Floating && n.Group=="") {
            var active=ScreenFor(n.PinDisplay);
            PositionAt(n,n.Left,active);
        } else n.SaveStyle();
        Layout();
        if(n.Floating)n.RaisePaper();else Enter(n);
    }
    void ArrangePinned(Note n) {
        n.Number(notes.IndexOf(n)+1,0);
        n.PlacePin(ScreenFor(n.PinDisplay).Area,n.PinBounds);
        n.Open(true);
        if(hidden)n.Hide();else if(!n.IsVisible)n.Show();
    }
}
partial class Note {
    public string DisplayName="",PinDisplay="";
    public bool Floating {get{return pinned;}}
    public Rect PinBounds;
    Border resizeGrip;
    Rect pinStart;
    Point mouseStart;
    bool freeDrag,resizeDrag;
    public void PlacePin(Rect area,Rect requested) {
        double w=Math.Min(area.Width,Math.Max(260,requested.Width));
        double h=Math.Min(area.Height,Math.Max(170,requested.Height));
        double px=Math.Max(area.Left,Math.Min(area.Right-w,requested.Left));
        double py=Math.Max(area.Top,Math.Min(area.Bottom-h,requested.Top));
        DockAt(px,py,false,0);
        Width=w;Height=h;
        var root=(Grid)Content;
        root.Width=w;root.Height=h;root.LayoutTransform=Transform.Identity;
        Editor.FontSize=App.Font;
    }
    void SetGrip(Grid root) {
        var grip=new TextBlock {Text="◢",FontSize=19,Foreground=Ink("#85574565"),HorizontalAlignment=HorizontalAlignment.Center};
        resizeGrip=new Border {Width=30,Height=29,Margin=new Thickness(0,0,11,13),Cursor=Cursors.SizeNWSE,Child=grip,
            Background=Brushes.Transparent,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,
            ToolTip="Потяните за угол, чтобы изменить размер"};
        root.Children.Add(resizeGrip);SyncPin();
    }
    Button pinButton;
    void SyncPin() {
        pinButton.Content=Symbol(pinned?"\uE77A":"\uE718");
        pinButton.ToolTip=pinned?"Открепить":"Закрепить на рабочем столе";
        pinButton.Foreground=Ink(pinned?"#B74714":"#40364A");
        resizeGrip.Visibility=pinned?Visibility.Visible:Visibility.Hidden;
    }
    void StartFree(Point pos) {
        pinStart=new Rect(Left,Top,Width,Height);
        mouseStart=new Point(Left+pos.X,Top+pos.Y);
        resizeDrag=resizeGrip.IsMouseOver;
        freeDrag=CaptureMouse();
        RaisePaper();
    }
    void FreeMotion(App app,Point cursor) {
        var d=cursor-mouseStart;
        if(resizeDrag) {
            var r=app.At(mouseStart).Area;
            PlacePin(r,new Rect(pinStart.Left,pinStart.Top,Math.Max(260,Math.Min(r.Right-pinStart.Left,pinStart.Width+d.X)),
                Math.Max(170,Math.Min(r.Bottom-pinStart.Top,pinStart.Height+d.Y))));
        } else PlacePin(app.At(cursor).Area,new Rect(pinStart.TopLeft+d,pinStart.Size));
    }
    void FinishFree(App app,bool cancel) {
        freeDrag=false;
        if(IsMouseCaptured)ReleaseMouseCapture();
        if(cancel)PlacePin(app.At(mouseStart).Area,pinStart);
        else {
            CommitPin(app);
        }
    }
    public void CommitPin(App app) {
        PinBounds=new Rect(Left,Top,Width,Height);
        PinDisplay=app.At(new Point(Left+Width/2,Top+Height/2)).Name;
        SaveStyle();
    }
    public void SetPinned(App app,bool active) {
        pinned=active;SyncPin();app.PinChanged(this);
    }
    public string GeometryLine() {
        return string.Join("|",DisplayName,pinned?"1":"0",PinDisplay,Math.Round(PinBounds.Left).ToString(),
            Math.Round(PinBounds.Top).ToString(),Math.Round(PinBounds.Width).ToString(),Math.Round(PinBounds.Height).ToString());
    }
    void ReadGeometry(string value) {
        var f=value.Split('|');int x,y,w,h;
        if(f.Length!=7)return;
        DisplayName=f[0];PinDisplay=f[2];
        if(f[1]=="1" && int.TryParse(f[3],out x)&&int.TryParse(f[4],out y)&&int.TryParse(f[5],out w)&&int.TryParse(f[6],out h)&&w>0&&h>0) {
            pinned=true;PinBounds=new Rect(x,y,w,h);
        }
    }
}
}
