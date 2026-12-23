using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Mood=StickyKitty.Kitty.Mood;

namespace StickyKitty {
sealed partial class DeskPet:Window {
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int index,int value);
    readonly string positionFile;
    readonly Image image=new Image {Width=162,Height=100,VerticalAlignment=VerticalAlignment.Bottom,
        RenderTransformOrigin=new Point(.5,.92)};
    Display[] screens;
    Kitty pet;
    DrawingImage idle;
    Point home;
    Vector grip;
    bool dragging;
    int nextReaction;

    public DeskPet(string path) {
        positionFile=path;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
        Background=Brushes.Transparent;ShowInTaskbar=false;ShowActivated=false;Topmost=true;
        Width=image.Width;Height=image.Height+20; // Leave room above the ears for a jump.
        Content=image;Cursor=Cursors.Hand;
        activity.Tick+=delegate {AdvanceActivity(inactive.Elapsed.TotalSeconds);};
        IsVisibleChanged+=delegate {
            activity.Stop();
            if(IsVisible && idle!=null)Wake();
        };
        SourceInitialized+=delegate {
            var h=new WindowInteropHelper(this).Handle;
            // Keep WS_EX_NOACTIVATE and WS_EX_TOOLWINDOW. Only painted pixels receive input.
            SetWindowLong(h,-20,GetWindowLong(h,-20)|0x08000000|0x80);
        };
        MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
            if(CaptureMouse())Start(e.GetPosition(this));
            e.Handled=true;
        };
        MouseMove+=delegate(object sender,MouseEventArgs e) {
            if(IsMouseCaptured && e.LeftButton==MouseButtonState.Pressed)Track(Pointer(e));
        };
        MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e) {
            if(!IsMouseCaptured)return;
            FinishGesture(Pointer(e));
            ReleaseMouseCapture();
            e.Handled=true;
        };
        LostMouseCapture+=delegate {
            if(dragging){Left=home.X;Top=home.Y;Rest();}
            ScheduleActivity();
        };
    }

    public void Position(Kitty kitty,Display[] displays) {
        if(IsMouseCaptured)ReleaseMouseCapture();
        screens=displays;
        pet=kitty;motion=new Kitty.IdleMotion();idle=pet.Art(false,motion);
        steps=null;Wake();
        if(RestorePosition())return;
        var area=screens[0].Area;
        Left=area.Right-Width-18;Top=area.Bottom-Height+1;
    }
    bool RestorePosition() {
        try {
            if(!File.Exists(positionFile))return false;
            var fields=File.ReadAllLines(positionFile);
            int x,y;
            if(fields.Length!=3 || !int.TryParse(fields[1],out x) || !int.TryParse(fields[2],out y))return false;
            var screen=screens.FirstOrDefault(s=>s.Name==fields[0]);
            if(screen==null)return false;
            Place(screen.Area,screen.Area.Left+x,screen.Area.Top+y);
            return true;
        } catch(IOException) {return false;} catch(UnauthorizedAccessException) {return false;}
    }
    void Place(Rect area,double x,double y) {
        Left=Math.Max(area.Left,Math.Min(x,area.Right-Width));
        Top=Math.Max(area.Top,Math.Min(y,area.Bottom-Height));
    }
    Point Pointer(MouseEventArgs e) {
        var p=e.GetPosition(this);
        return new Point(Left+p.X,Top+p.Y);
    }
    void Start(Point offset) {
        activity.Stop();
        inactive.Restart();
        if(walking || sleeping)Rest();
        home=new Point(Left,Top);
        grip=(Vector)offset;
    }
    void Track(Point pointer) {
        var position=pointer-grip;
        if(!dragging) {
            var delta=position-home;
            if(Math.Abs(delta.X)<SystemParameters.MinimumHorizontalDragDistance &&
               Math.Abs(delta.Y)<SystemParameters.MinimumVerticalDragDistance)return;
            dragging=true;Cursor=Cursors.SizeAll;
            image.Source=idle;
            image.RenderTransform=new RotateTransform(-3);
        }
        Left=position.X;Top=position.Y;
    }
    void FinishGesture(Point pointer) {
        Track(pointer);
        inactive.Restart();
        if(!dragging) {
            React(grip.X>Width*.76 ? Mood.Surprise : reactions[nextReaction++%reactions.Length]);
            ScheduleActivity();
            return;
        }
        Rest();
        ScheduleActivity();
        var screen=Display.Nearest(screens,pointer);
        var area=screen.Area;
        Place(area,Left,Top);
        try {
            File.WriteAllLines(positionFile,new[]{screen.Name,Math.Round(Left-area.Left).ToString(),Math.Round(Top-area.Top).ToString()});
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }

    public bool Check() {
        if(!CheckActivity())return false;
        var origin=new Point(Left,Top);
        var face=new Point(40,70);
        string[] names={"purr","hop","wink","surprise"};
        for(int i=0;i<4;i++) {
            Start(i==3?new Point(135,65):face);
            FinishGesture(origin+grip+new Vector(1,1));
            App.WaitForLayout(190);
            App.Snapshot(this,"pet-"+names[i]+".png");
            if(image.Source==idle || nextReaction!=Math.Min(3,i+1) || File.Exists(positionFile))return false;
        }
        App.WaitForLayout(500);
        if(image.Source!=idle)return false;
        var second=new Display {Name="TestPet",Area=new Rect(-1200,-100,1200,800)};
        screens=new[]{screens[0],second};
        var target=new Point(-750,250);
        if(!CaptureMouse())return false;
        Start(face);
        Track(target);
        ReleaseMouseCapture();
        if(dragging || Math.Abs(Left-origin.X)>1 || Math.Abs(Top-origin.Y)>1 || File.Exists(positionFile))return false;
        Start(face);
        Track(target);
        if(!dragging || Math.Abs(Left+grip.X-target.X)>1 || Math.Abs(Top+grip.Y-target.Y)>1)return false;
        FinishGesture(target);
        if(image.Source!=idle || dragging || !File.Exists(positionFile))return false;
        Left=origin.X;Top=origin.Y;Position(pet,screens);
        if(Math.Abs(Left+790)>1 || Math.Abs(Top-180)>1)return false;
        Start(face);FinishGesture(new Point(-1,699));
        if(Math.Abs(Left+Width)>1 || Math.Abs(Top+Height-700)>1)return false;
        Position(pet,new[]{screens[0]});
        return Math.Abs(Left-origin.X)<1 && Math.Abs(Top-origin.Y)<1;
    }
    static readonly Mood[] reactions={Mood.Purr,Mood.Hop,Mood.Wink};
    void Rest() {
        walking=sleeping=dragging=false;Cursor=Cursors.Hand;
        image.Source=idle;image.RenderTransform=Transform.Identity;
    }
    void React(Mood mood) {
        var pose=pet.Art(false,null,mood);
        image.Source=pose;
        var scale=new ScaleTransform();
        var turn=new RotateTransform();
        var move=new TranslateTransform();
        var group=new TransformGroup();
        group.Children.Add(scale);group.Children.Add(turn);group.Children.Add(move);
        image.RenderTransform=group;
        DoubleAnimationUsingKeyFrames height;
        switch(mood) {
            case Mood.Purr:
                height=App.Motion(0,1,170,.89,350,.98,530,.9,710,.98,890,.91,1100,1);
                break;
            case Mood.Hop:
                height=App.Motion(0,1,120,.8,230,1.06,420,1,510,.84,670,1,820,1);
                move.BeginAnimation(TranslateTransform.YProperty,App.Motion(0,0,120,0,300,-21,480,0,590,-4,680,0));
                break;
            case Mood.Wink:
                height=App.Motion(0,1,180,.96,650,.96,880,1);
                turn.BeginAnimation(RotateTransform.AngleProperty,App.Motion(0,0,190,6,380,3,620,5,880,0));
                break;
            default:
                height=App.Motion(0,1,100,1.1,260,1,420,1.04,640,1);
                move.BeginAnimation(TranslateTransform.XProperty,App.Motion(0,0,65,6,135,-4,205,5,275,-3,350,0));
                break;
        }
        height.Completed+=delegate {if(image.Source==pose)Rest();};
        scale.BeginAnimation(ScaleTransform.ScaleYProperty,height);
    }
}
partial class App {
    DeskPet deskPet;
    string PetPositionFile {get{return Path.Combine(dir,"kitty-position.ini");}}
    void ShowDeskPet() {
        if(Testing || tray==null)return;
        if(!Pet.OnDesk) {if(deskPet!=null)deskPet.Hide();return;}
        if(deskPet==null)deskPet=new DeskPet(PetPositionFile);
        deskPet.Position(Pet,Screens);
        if(!deskPet.IsVisible)deskPet.Show();
    }
}
}
