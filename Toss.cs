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
    int hits,attempts,streak;
    double wait,elapsed,depth,side,basketDepth,basketScale,center,reach;
    Point origin,pressPoint,drawn;
    Wad ball;
    readonly Canvas markers=new Canvas {IsHitTestVisible=false};
    readonly Ellipse[] dots=new Ellipse[26];
    readonly Ellipse landing=new Ellipse {Width=60,Height=18,StrokeThickness=3};
    readonly TextBlock tally=PanelWindow.T("",15,true);
    readonly TextBlock help=PanelWindow.T("",14,true);
    readonly TextBlock power=PanelWindow.T("",14,true);
    readonly Border meter=new Border {Height=8,CornerRadius=new CornerRadius(4),HorizontalAlignment=HorizontalAlignment.Left};
    readonly Line[] bands={new Line(),new Line()};
    void AddVisual(UIElement element,double u,double v,int layer=0) {
        scene.Children.Add(element);Place(element,u,v);Panel.SetZIndex(element,layer);
    }
    Border Hud(TextBlock text) {
        text.Foreground=Brushes.White;text.TextAlignment=TextAlignment.Center;
        return new Border {Background=B("#F239304A"),CornerRadius=new CornerRadius(16),Padding=new Thickness(17,10,17,10),
            Child=text,IsHitTestVisible=false};
    }
    void BeginToss() {
        tossing=true;basket.IsHitTestVisible=false;tip.Visibility=Visibility.Collapsed;
        origin=new Point(Width*.5,Height*.70);
        reach=Math.Min(224,Height*.23);
        var info=Hud(tally);AddVisual(info,24,32,15);
        var exit=PanelWindow.Btn("Выход   Esc",Close);exit.Width=120;AddVisual(exit,Width-148,30,30);
        var instructions=Hud(help);instructions.Width=Math.Min(Width-20,620);AddVisual(instructions,(Width-instructions.Width)/2,Height-57,10);
        foreach(var w in papers) {
            w.View.Visibility=Visibility.Hidden;w.View.IsHitTestVisible=false;
            w.View.Effect=new System.Windows.Media.Effects.DropShadowEffect {BlurRadius=6,ShadowDepth=3,Opacity=.45};
        }
        AddVisual(markers,0,0,3);
        foreach(var band in bands) {
            band.Stroke=B("#F1CD97");band.StrokeThickness=5;band.StrokeStartLineCap=PenLineCap.Round;
            band.Effect=new System.Windows.Media.Effects.DropShadowEffect {ShadowDepth=1,BlurRadius=3,Opacity=.7};
            markers.Children.Add(band);
        }
        for(int i=0;i<dots.Length;i++) {
            double d=11-i*.24;
            var dot=new Ellipse {Width=d,Height=d,Stroke=B("#AF352845"),StrokeThickness=1.3};
            dots[i]=dot;markers.Children.Add(dot);
        }
        markers.Children.Add(landing);
        var gauge=new StackPanel {Width=150};
        gauge.Children.Add(power);
        gauge.Children.Add(new Border {Width=144,Height=8,Margin=new Thickness(0,6,0,0),CornerRadius=new CornerRadius(4),
            Background=B("#796A88"),Child=meter});
        power.Foreground=Brushes.White;power.TextAlignment=TextAlignment.Center;
        var stat=new Border {Child=gauge,CornerRadius=new CornerRadius(14),Padding=new Thickness(8),Background=B("#F239304A")};
        markers.Children.Add(stat);
        Place(stat,Math.Min(Width-171,origin.X+114),origin.Y-25);
        scene.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
            if(flying || charging || wait>0 || ball==null || !ball.View.IsMouseOver)return;
            pressPoint=e.GetPosition(scene);e.Handled=true;
            charging=scene.CaptureMouse();
            if(charging)Aim(pressPoint);
        };
        scene.PreviewMouseMove+=delegate(object sender,MouseEventArgs e) {
            if(charging)Aim(e.GetPosition(scene));
        };
        scene.PreviewMouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e) {
            if(!charging)return;
            Aim(e.GetPosition(scene));Release();scene.ReleaseMouseCapture();e.Handled=true;
        };
        scene.LostMouseCapture+=delegate {if(charging){charging=false;Ready();}};
        Target(.5,2.15);
        Ready();
    }
    void Target(double fraction,double z) {
        center=Width*fraction;basketDepth=z;
        basketScale=Math.Min(1.32,3.1/(1+z))*Math.Min(1,Height/690);
        x=center-95*basketScale;
        y=Height*(.23+.47/(1+z))-26*basketScale;
        basket.RenderTransform=new ScaleTransform(basketScale,basketScale);
        Place(basket,x,y);
    }
    void Ready() {
        if(queuedItems!=null)ResumeFrames();
        if(ball!=null) {ball.View.Visibility=Visibility.Hidden;ball.View.IsHitTestVisible=false;}
        ball=papers[attempts%papers.Count];
        if(contents.Children.Contains(ball.View)) {
            contents.Children.Remove(ball.View);scene.Children.Add(ball.View);Panel.SetZIndex(ball.View,5);
        }
        ball.View.IsHitTestVisible=true;ball.View.Visibility=Visibility.Visible;
        ball.View.Opacity=1;ball.Rotation.Angle=0;
        DrawBall(origin,0);
        markers.Visibility=Visibility.Hidden;wait=0;
        count.Text="× "+streak;
        tally.Text="Бросок в корзину    ·    "+hits+" / "+attempts+"    ·    Серия "+streak;
        help.Text="Зажмите комочек ЛКМ, потяните вниз и отпустите   ·   Esc — выход";
    }
    void DrawBall(Point p,double z) {
        ball.Scale.ScaleX=ball.Scale.ScaleY=Math.Min(2.45,Height/326)/(1+z);
        Place(ball.View,p.X-32,p.Y-30);
    }
    // The launch plane is one focal length from the eye. Depth scales both the ball and its displacement.
    Point Project(double t) {
        double perspective=1/(1+depth*t);
        double lift=2.64*t*(1-t);
        var recoil=(drawn-origin)*Math.Max(0,1-t*8);
        return new Point(origin.X+side*t*perspective,Height*(.23+(.47-lift)*perspective))+recoil;
    }
    bool OnTarget() {
        var p=Project(1);
        double dx=(p.X-center)/(68*basketScale);
        double dy=(p.Y-y-26*basketScale)/(17*basketScale);
        return dx*dx+dy*dy<=1;
    }
    void Aim(Point p) {
        var delta=p-pressPoint;
        double pull=Math.Max(0,Math.Min(1,delta.Y/reach));
        double lateral=Clamp(delta.X/reach,.88);
        depth=pull*3.9;
        side=-lateral*Width*1.23;
        drawn=origin+new Vector(lateral*reach*.68,pull*reach*.57);
        DrawBall(drawn,0);ball.Rotation.Angle=lateral*33;
        markers.Visibility=Visibility.Visible;
        bool hit=OnTarget();
        Brush color=B(hit?"#88F3BE":"#FFD477");
        for(int i=0;i<2;i++) {
            bands[i].X1=origin.X+(i==0?-101:101);bands[i].Y1=origin.Y;
            bands[i].X2=drawn.X;bands[i].Y2=drawn.Y;
        }
        for(int i=0;i<dots.Length;i++) {
            var dot=dots[i];var point=Project((i+1.0)/(dots.Length+1));
            dot.Fill=color;Place(dot,point.X-dot.Width/2,point.Y-dot.Height/2);
        }
        var end=Project(1);
        landing.Stroke=color;landing.Fill=B(hit?"#685DF4BB":"#65F9B148");
        landing.Effect=new System.Windows.Media.Effects.DropShadowEffect {BlurRadius=5,ShadowDepth=0,Opacity=.65};
        Place(landing,end.X-30,end.Y-9);
        power.Text="Сила   "+Math.Round(100*pull)+" %";meter.Width=pull*144;meter.Background=color;
        help.Text=hit?"В цель! Отпустите ЛКМ": "Тяните в сторону, противоположную броску   ·   Зелёное кольцо — попадание";
    }
    void Release() {
        charging=false;
        if(depth<.23){Ready();return;}
        attempts++;flying=true;elapsed=0;ball.View.IsHitTestVisible=false;
        ResumeFrames();
        markers.Visibility=Visibility.Hidden;help.Text="В полёте…";
    }
    void TossFrame(double now,double dt) {
        if(queuedItems!=null && !charging && !flying && wait<=0)SyncTrash(queuedItems);
        if(wait>0) {
            wait-=dt;
            if(wait<=0) {
                if(streak>0)Target(.25+random.NextDouble()*.5,1.6+random.NextDouble()*1.65);
                Ready();
            }
        }
        if(!flying)return;
        elapsed+=dt;
        double t=elapsed/(.62+.14*depth);
        bool hit=OnTarget();
        var point=Project(t);
        if(hit && t>=1) {
            point.Y+=Math.Min(38,(t-1)*240)*basketScale;
            ball.View.Opacity=Math.Max(0,1-(t-1)*7);
        }
        DrawBall(point,depth*t);
        ball.Rotation.Angle=420*t;
        if(t<(hit?1.15:1.42) && point.Y<Height+45)return;
        flying=false;wait=.87;ball.View.Visibility=Visibility.Hidden;
        if(hit) {
            hits++;streak++;combo=streak;Burst();
            help.Text=streak>1?"Отличная серия!   ×"+streak:"Точно в корзину!";
        } else {streak=0;help.Text="Мимо! Попробуйте ещё раз.";}
        count.Text="× "+streak;
        tally.Text="Бросок в корзину    ·    "+hits+" / "+attempts+"    ·    Серия "+streak;
    }
    public bool CheckToss() {
        pressPoint=origin;drawn=origin;
        Aim(origin);Release();
        if(attempts!=0 || flying)return false;
        Target(.67,2.15);
        Aim(origin+new Vector(-.17*(1+basketDepth)*reach/1.23,basketDepth*reach/3.9));
        UpdateLayout();
        var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);
        bmp.Render(scene);
        var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(new System.Windows.Media.Imaging.TransformedBitmap(bmp,new ScaleTransform(980/Width,980/Width))));
        using(var output=System.IO.File.Create("toss.png"))png.Save(output);
        Release();TossFrame(0,.5);
        if(!rendering || !flying || ball.Scale.ScaleX>=2.45)return false;
        TossFrame(0,.95);
        bool hit=hits==1 && attempts==1 && streak==1;
        Ready();Aim(origin+new Vector(0,reach*.2));Release();TossFrame(0,1.5);
        return hit && attempts==2 && hits==1 && streak==0;
    }
}
}
