using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
namespace StickyKitty {
partial class BasketGame {
    bool tossing,charging,flying;
    double chargeStart,force,wait,gravity;
    int hits,attempts,streak;
    Point origin;
    Vector aim;
    Wad ball;
    readonly Canvas markers=new Canvas {IsHitTestVisible=false};
    readonly Line shaft=new Line {StrokeThickness=6,StrokeEndLineCap=PenLineCap.Round};
    readonly Ellipse[] dots=new Ellipse[22];
    readonly TextBlock tally=PanelWindow.T("",18,true);
    readonly TextBlock help=PanelWindow.T("",15,true);
    readonly TextBlock power=PanelWindow.T("",18,true);
    readonly Border meter=new Border {Height=10,CornerRadius=new CornerRadius(5),HorizontalAlignment=HorizontalAlignment.Left};
    void AddVisual(UIElement element,double u,double v,int layer=0) {
        scene.Children.Add(element);Place(element,u,v);Panel.SetZIndex(element,layer);
    }
    void Sky() {
        scene.Background=new LinearGradientBrush(Color.FromRgb(43,38,81),Color.FromRgb(119,102,165),90);
        var rng=new Random(194);
        for(int i=0;i<94;i++) {
            double d=1+rng.NextDouble()*4;
            var star=new Ellipse {Width=d,Height=d,Fill=B("#FFF4D7"),Opacity=.18+rng.NextDouble()*.55};
            AddVisual(star,rng.NextDouble()*Width,rng.NextDouble()*Height*.83,-9);
        }
        var moon=new Ellipse {Width=105,Height=105,Fill=B("#FFE5A1"),Effect=new System.Windows.Media.Effects.DropShadowEffect{
            BlurRadius=50,ShadowDepth=0,Color=Colors.Gold,Opacity=.38}};
        AddVisual(moon,Width-190,108,-8);
        var cat=Note.Kitten(3);cat.Opacity=.8;AddVisual(cat,Width-182,121,-7);
        for(int i=0;i<12;i++) {
            double d=Width*.26;
            AddVisual(new Ellipse {Width=d,Height=160,Fill=B("#9084BD")},(i-1)*Width*.1,Height-100-rng.Next(36),-8);
        }
        AddVisual(new Border {Width=Width,Height=68,Background=B("#312C56")},0,Height-68,-5);
        var title=PanelWindow.T("Бросок в корзину",25,true);title.Foreground=Brushes.White;
        AddVisual(title,35,25);
        tally.Foreground=B("#FFE6A0");AddVisual(tally,36,67);
        help.Foreground=Brushes.White;help.TextAlignment=TextAlignment.Center;help.Width=Width-16;help.TextWrapping=TextWrapping.Wrap;
        AddVisual(help,8,Height-48);
        var exit=PanelWindow.Btn("Выход   Esc",Close);exit.Width=124;AddVisual(exit,Width-159,21,30);
        var baseLine=new Border {Width=216,Height=10,CornerRadius=new CornerRadius(5),Background=B("#4D302651"),Child=meter};
        AddVisual(baseLine,origin.X-108,origin.Y+50);
        power.Width=216;power.TextAlignment=TextAlignment.Center;power.Foreground=Brushes.White;
        AddVisual(power,origin.X-108,origin.Y+65);
    }
    void BeginToss() {
        tossing=true;basket.IsHitTestVisible=false;tip.Visibility=Visibility.Collapsed;
        scene.Cursor=Cursors.Cross;
        origin=new Point(Math.Max(130,Width*.14),Height-172);
        gravity=Height*1.65;
        x=Width*.81-95;y=Height-245;
        Sky();
        foreach(var w in papers) {w.View.Visibility=Visibility.Hidden;w.View.IsHitTestVisible=false;}
        AddVisual(markers,0,0,3);
        markers.Children.Add(shaft);
        for(int i=0;i<dots.Length;i++) {
            var d=10-i*.23;
            dots[i]=new Ellipse {Width=d,Height=d,Fill=B("#FFF3CA"),Opacity=1-i*.026};
            markers.Children.Add(dots[i]);
        }
        scene.MouseRightButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
            if(flying || charging || wait>0)return;
            e.Handled=true;
            charging=scene.CaptureMouse();chargeStart=clock.Elapsed.TotalSeconds;
            UpdateAim(e.GetPosition(scene),0);
        };
        scene.MouseRightButtonUp+=delegate(object sender,MouseButtonEventArgs e) {
            if(!charging)return;
            UpdateAim(e.GetPosition(scene),clock.Elapsed.TotalSeconds-chargeStart);
            Throw();scene.ReleaseMouseCapture();e.Handled=true;
        };
        scene.LostMouseCapture+=delegate {
            if(charging) {charging=false;markers.Visibility=Visibility.Hidden;power.Text="Прицел";meter.Width=0;}
        };
        Ready();
    }
    void Ready() {
        if(ball!=null)ball.View.Visibility=Visibility.Hidden;
        ball=papers[attempts%papers.Count];
        if(contents.Children.Contains(ball.View)) {
            contents.Children.Remove(ball.View);scene.Children.Add(ball.View);Panel.SetZIndex(ball.View,5);
        }
        ball.View.Visibility=Visibility.Visible;ball.X=origin.X;ball.Y=origin.Y;
        ball.View.Opacity=1;ball.Scale.ScaleX=ball.Scale.ScaleY=1;
        Place(ball.View,ball.X-32,ball.Y-30);
        markers.Visibility=Visibility.Hidden;
        meter.Width=0;power.Text="Сила броска";
        count.Text="× "+streak;
        tally.Text="Попадания   "+hits+" / "+attempts+"     •     Серия   "+streak;
        help.Text="Цельтесь мышью   ·   Удерживайте ПКМ, чтобы выбрать силу   ·   Отпустите для броска";
        Place(basket,x,y);wait=0;
    }
    static double Wave(double time) {return 1-Math.Abs(1-(time/1.18)%2);}
    void UpdateAim(Point cursor,double elapsed) {
        force=Wave(elapsed);
        double angle=Math.Atan2(origin.Y-cursor.Y,cursor.X-origin.X);
        angle=Math.Min(1.49,Math.Max(.06,angle));
        double speed=(.28+1.06*force)*Math.Sqrt(gravity*Width);
        aim=new Vector(Math.Cos(angle)*speed,-Math.Sin(angle)*speed);
        markers.Visibility=Visibility.Visible;
        var tint=B(force<.46?"#A3F1DB":force<.82?"#FFE591":"#FFA4A1");
        meter.Width=216*force;meter.Background=shaft.Stroke=tint;
        power.Text=Math.Round(force*100)+" %";
        var end=origin+aim*((48+force*155)/speed);
        shaft.X1=origin.X;shaft.Y1=origin.Y;shaft.X2=end.X;shaft.Y2=end.Y;
        double duration=(-aim.Y+Math.Sqrt(aim.Y*aim.Y+2*gravity*(Height-99-origin.Y)))/gravity;
        for(int i=0;i<dots.Length;i++) {
            double t=duration*(i+1)/dots.Length;
            var p=origin+aim*t+new Vector(0,.5*gravity*t*t);
            Place(dots[i],p.X-4,p.Y-4);
        }
    }
    void Throw() {
        charging=false;flying=true;attempts++;
        markers.Visibility=Visibility.Hidden;
        ball.VX=aim.X;ball.VY=aim.Y;ball.Age=0;help.Text="В полёте…";
    }
    void Result(bool hit) {
        flying=false;wait=.95;
        if(hit) {
            hits++;streak++;combo=streak;Burst();
            ball.Scale.ScaleX=ball.Scale.ScaleY=.58;
            ball.View.Opacity=.78;
            help.Text=streak>1?"Отличная серия!   ×"+streak:"Точно в корзину!";
        } else {streak=0;help.Text="Мимо! Попробуйте ещё раз.";}
        tally.Text="Попадания   "+hits+" / "+attempts+"     •     Серия   "+streak;
        count.Text="× "+streak;
    }
    void Flight(double dt) {
        double oldY=ball.Y;
        ball.Age+=dt;
        ball.X+=ball.VX*dt;ball.Y+=ball.VY*dt+.5*gravity*dt*dt;ball.VY+=gravity*dt;
        ball.Rotation.Angle+=dt*ball.VX*.4;
        if(ball.X>Width-30 || ball.X<30) {
            ball.X=Math.Max(30,Math.Min(Width-30,ball.X));ball.VX*=-.7;
        }
        if(ball.Y<30) {ball.Y=30;ball.VY=Math.Abs(ball.VY)*.7;}
        if(oldY<y+27 && ball.Y>=y+27 && ball.VY>0 && ball.X>x+20 && ball.X<x+170) {
            ball.Y=y+43;Result(true);
        } else if(ball.Y>Height-98 || ball.Age>5) {ball.Y=Height-98;Result(false);}
        Place(ball.View,ball.X-32,ball.Y-30);
    }
    void TossFrame(double now,double dt) {
        if(charging)UpdateAim(Mouse.GetPosition(scene),now-chargeStart);
        if(wait>0) {
            wait-=dt;
            if(wait<=0) {
                if(streak>0) {x=Width*(.58+random.NextDouble()*.26)-95;y=Height-235-random.NextDouble()*Height*.15;}
                Ready();
            }
        }
        while(flying && dt>0) {double h=Math.Min(dt,1.0/120);Flight(h);dt-=h;}
    }
    public bool CheckToss() {
        double t=Math.Sqrt(Width/gravity)*.85;
        double vx=(x+95-origin.X)/t,vy=(y+27-origin.Y)/t-.5*gravity*t;
        var v=new Vector(vx,vy);
        double powerNeeded=(v.Length/Math.Sqrt(gravity*Width)-.28)/1.06;
        UpdateAim(origin+v,1.18*powerNeeded);
        UpdateLayout();
        var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);
        bmp.Render(scene);
        var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(new System.Windows.Media.Imaging.TransformedBitmap(bmp,new ScaleTransform(850/Width,850/Width))));
        using(var output=System.IO.File.Create("toss.png"))png.Save(output);
        Throw();TossFrame(0,3);
        bool hit=hits==1 && attempts==1 && streak==1;
        Ready();UpdateAim(origin+new Vector(1,0),0);Throw();TossFrame(0,4);
        return hit && attempts==2 && hits==1 && streak==0 && Wave(1.18)==1 && Wave(2.36)==0;
    }
}
}
