using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace StickyKitty {
sealed partial class Kitty {
    void Body(DrawingContext c) {
        string a=Fur[0],b=Fur[1],d=Fur[2];
        var body=Geometry.Parse("M42 94 C47 11 158 13 165 76 Q172 115 114 112 L55 112Z");
        c.DrawGeometry(B(a),null,body);c.PushClip(body);
        if(Pattern==2)Shape(c,"M83 28 H100 L103 68Z M106 24 H123 L125 65Z M131 32 L148 36 145 69Z",b);
        if(Pattern==3 || Pattern==5){Dot(c,102,48,25,26,b);Dot(c,149,76,19,23,Pattern==5?d:b);}
        if(Pattern==1 || Pattern==4)Dot(c,75,115,49,34,b);
        c.Pop();c.DrawGeometry(null,Edge(ink,5),body);
    }
    void Leg(DrawingContext c,double x,double phase,bool near) {
        var hip=new Point(x,68);
        var paw=new Point(x+17*Math.Cos(phase),(near?106:101)-10*Math.Max(0,Math.Sin(phase)));
        c.DrawLine(Edge(ink,20),hip,paw);
        c.DrawLine(Edge(Fur[0],13),hip,paw);
        if(!near)c.DrawLine(Edge("#33302633",13),hip,paw);
        paw.X-=3;
        c.DrawEllipse(B(Pattern==0?Fur[0]:Fur[1]),Edge(ink,3.5),paw,11,7);
    }
    public DrawingImage Step(double phase) {
        var group=new DrawingGroup();
        using(var c=group.Open()) {
            c.DrawRectangle(Brushes.Transparent,null,new Rect(-2,-4,223,122));
            double bob=2*Math.Cos(2*phase);
            Leg(c,67,phase+Math.PI,false);Leg(c,151,phase-.5,false);
            c.PushTransform(new TranslateTransform(0,bob));
            c.PushTransform(new RotateTransform(8*Math.Sin(phase),154,60));
            var tail=Geometry.Parse("M154 60 C206 73 173 8 205 15");
            c.DrawGeometry(null,Edge(ink,18),tail);
            c.DrawGeometry(null,Edge(Pattern==0?Fur[0]:Pattern==5?Fur[2]:Fur[1],10),tail);
            c.Pop();
            c.PushTransform(new ScaleTransform(1,.74));Body(c);c.Pop();
            c.Pop();
            Leg(c,53,phase,true);Leg(c,138,phase+Math.PI-.5,true);
            c.PushTransform(new TranslateTransform(2,17+bob));c.PushTransform(new ScaleTransform(.85,.85));
            Head(c,null,Mood.Idle);c.Pop();c.Pop();
        }
        var frame=new DrawingImage(group);frame.Freeze();return frame;
    }
}
sealed partial class DeskPet {
    const double SleepAfter=180;
    readonly DispatcherTimer activity=new DispatcherTimer();
    readonly Stopwatch inactive=new Stopwatch();
    readonly Random random=new Random();
    Kitty.IdleMotion motion;
    DrawingImage[] steps;
    Point origin,destination;
    double nextWalk,started,legTime;
    bool walking,sleeping;
    void Wake() {
        Rest();
        inactive.Restart();
        ScheduleActivity();
    }
    void ScheduleActivity() {
        activity.Stop();
        if(!IsVisible || IsMouseCaptured || sleeping)return;
        nextWalk=inactive.Elapsed.TotalSeconds+random.Next(30,61);
        ScheduleIdle(inactive.Elapsed.TotalSeconds);
    }
    void ScheduleIdle(double now) {
        activity.Interval=TimeSpan.FromSeconds(Math.Max(.05,Math.Min(SleepAfter-now,Math.Min(nextWalk-now,random.Next(4,7)))));
        activity.Start();
    }
    void AdvanceActivity(double now) {
        if(IsMouseCaptured || !IsVisible){activity.Stop();return;}
        if(now>=SleepAfter) {
            activity.Stop();Rest();sleeping=true;
            image.Source=pet.Art(false,null,Kitty.Mood.Sleep);
            return;
        }
        if(walking) {
            WalkFrame(now);
            return;
        }
        if(now>=nextWalk) {
            if(!IsMouseOver && now+10<SleepAfter && BeginWalk(now))return;
            nextWalk=now+15;
        }
        motion.Play();
        ScheduleIdle(now);
    }
    bool BeginWalk(double now) {
        origin=new Point(Left,Top);
        var area=Display.Nearest(screens,origin+new Vector(Width/2,Height/2)).Area;
        double left=Left-area.Left,right=area.Right-Width-Left;
        if(Math.Max(left,right)<60)return false;
        bool goRight=left<90 || (right>=90 && random.Next(2)==0);
        double distance=Math.Min(goRight?right:left,random.Next(125,231));
        double y=Math.Max(area.Top,Math.Min(area.Bottom-Height,Top+random.Next(-70,71)));
        destination=new Point(Left+(goRight?distance:-distance),y);
        legTime=(destination-origin).Length/76;
        started=now;walking=true;
        if(steps==null)steps=new DrawingImage[12];
        activity.Interval=TimeSpan.FromMilliseconds(40);
        WalkFrame(now);
        return true;
    }
    void WalkFrame(double now) {
        double t=(now-started)/legTime;
        if(t>=2) {
            Left=origin.X;Top=origin.Y;Rest();ScheduleActivity();
            return;
        }
        var point=origin+(destination-origin)*(t<1?t:2-t);
        Left=point.X;Top=point.Y;
        int frame=(int)((now-started)*16)%steps.Length;
        if(steps[frame]==null)steps[frame]=pet.Step(frame*2*Math.PI/steps.Length);
        image.Source=steps[frame];
        bool right=(destination.X>origin.X)==(t<1);
        if(right!=(image.RenderTransform is ScaleTransform))
            image.RenderTransform=right?new ScaleTransform(-1,1):Transform.Identity;
    }
    bool CheckActivity() {
        var anchor=new Point(Left,Top);
        if(!BeginWalk(0))return false;
        for(int i=0;i<steps.Length;i++) {
            WalkFrame((i+.1)/16);
            if(steps[i]==null || !steps[i].IsFrozen)return false;
        }
        if(!walking || Math.Abs(Left-anchor.X)<20)return false;
        UpdateLayout();App.Snapshot(this,"pet-walk.png");
        WalkFrame(started+legTime*2+.1);
        if(walking || Math.Abs(Left-anchor.X)>1 || Math.Abs(Top-anchor.Y)>1)return false;
        if(!BeginWalk(50))return false;
        Start(new Point(40,70));
        if(walking || activity.IsEnabled || image.Source!=idle)return false;
        Wake();
        AdvanceActivity(SleepAfter);
        UpdateLayout();App.Snapshot(this,"pet-sleep.png");
        if(!sleeping || activity.IsEnabled)return false;
        Start(new Point(40,70));
        if(sleeping || image.Source!=idle || activity.IsEnabled)return false;
        Wake();
        return activity.IsEnabled;
    }
}
}
