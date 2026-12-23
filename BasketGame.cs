using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using Shape=System.Windows.Shapes.Path;

namespace StickyKitty {
partial class App {
    BasketGame game;
    public void Play(bool toss=false) {
        if(game!=null)game.Close();
        var here=Screens.FirstOrDefault(d=>d.Name==System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).DeviceName)??Screens[0];
        game=new BasketGame(Items,Restore,here.Area,toss,toss?null:Screens.Select(d=>d.Area).ToArray());
        game.Closed+=delegate {
            if(actions.Remove(27)) UnregisterHotKey(source.Handle,27);
            game=null;
        };
        if(RegisterHotKey(source.Handle,27,0x4000,27)) actions[27]=delegate {if(game!=null)game.Close();};
        game.Show();game.Activate();
    }
    public void Defaults() {SaveOptions(false,false,"");Apply(100,16,100,255);}
}
partial class BasketGame:Window {
    enum Mode {Inside,Free,Returning}
    class Wad {
        public Mode State;
        public double X,Y,VX,VY,Spin,Angle,Age,FromX,FromY;
        public Grid View;
        public string File;
        public int Serial;
        public Color Color;
        public RotateTransform Rotation=new RotateTransform();
        public ScaleTransform Scale=new ScaleTransform();
    }
    readonly Canvas scene=new Canvas();
    readonly Canvas basket=new Canvas {Width=190,Height=156,Cursor=Cursors.Hand};
    readonly Canvas contents=new Canvas {Width=190,Height=156,IsHitTestVisible=false};
    readonly List<Wad> papers=new List<Wad>();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly Random random=new Random(482);
    readonly Border tip=new Border {Background=PanelWindow.B("#F53D314F"),CornerRadius=new CornerRadius(15),Padding=new Thickness(14,8,14,8)};
    readonly TextBlock count=PanelWindow.T("",13,true);
    readonly RotateTransform lean=new RotateTransform(0,95,76);
    Point grip;
    double awakeUntil=3;
    bool rendering;
    void ResumeFrames() {
        if(rendering || !IsVisible)return;
        rendering=true;
        previous=clock.Elapsed.TotalSeconds;
        CompositionTarget.Rendering+=Tick;
    }
    void PauseFrames() {
        if(!rendering)return;
        CompositionTarget.Rendering-=Tick;
        rendering=false;
    }
    void WakeFor(double seconds) {
        awakeUntil=clock.Elapsed.TotalSeconds+seconds;
        ResumeFrames();
    }
    double x,y,previous,tilt,lastTurn=-1,turnAt,travel;
    int direction;
    static Brush B(string value) {return PanelWindow.B(value);}
    static Shape Path(string data,string fill,string edge,double stroke) {
        return new Shape {Data=Geometry.Parse(data),Fill=fill==null?null:B(fill),Stroke=edge==null?null:B(edge),
            StrokeThickness=stroke,StrokeLineJoin=PenLineJoin.Round,StrokeEndLineCap=PenLineCap.Round,StrokeStartLineCap=PenLineCap.Round};
    }
    static void Place(UIElement obj,double x,double y) {Canvas.SetLeft(obj,x);Canvas.SetTop(obj,y);}
    readonly Action<string> restore;
    Wad held;
    Point press;
    bool moving;
    readonly TextBlock guideText=PanelWindow.T("",14,true);
    readonly Border guide=new Border {CornerRadius=new CornerRadius(0,0,16,16),Height=46,
        IsHitTestVisible=false,Visibility=Visibility.Hidden};
    const double DropZone=64;
    void SetupDrag() {
        guide.Child=guideText;guideText.HorizontalAlignment=HorizontalAlignment.Center;
        guide.Width=Math.Min(460,Width);Place(guide,(Width-guide.Width)/2,0);
        Panel.SetZIndex(guide,30);scene.Children.Add(guide);
        scene.PreviewMouseMove+=delegate(object sender,MouseEventArgs e) {
            if(held!=null) MovePaper(e.GetPosition(scene));
        };
        scene.PreviewMouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e) {
            if(held==null)return;
            e.Handled=true;
            FinishDrag(e.GetPosition(scene),false);
        };
        scene.LostMouseCapture+=delegate {if(held!=null && !scene.IsMouseCaptured) FinishDrag(press,true);};
    }
    void Grab(Wad w,MouseButtonEventArgs e) {
        if(w.State!=Mode.Free || held!=null)return;
        e.Handled=true;
        if(w.File==null) {Collect(w);return;}
        press=e.GetPosition(scene);
        if(scene.CaptureMouse()) {held=w;moving=false;}
    }
    void MovePaper(Point p) {
        if(!moving && (p-press).Length<6)return;
        var w=held;
        if(!moving) {
            moving=true;
            if(reading!=w)OpenPage(w);
            tip.Visibility=Visibility.Hidden;
            guide.Visibility=Visibility.Visible;
            Panel.SetZIndex(w.View,9);
        }
        WakeFor(4);
        var area=Zone(p.X,p.Y);
        var limits=Limits(p.X,p.Y,31,30);
        w.X=Fit(p.X,limits.Left+31,limits.Right-31);w.Y=Fit(p.Y,limits.Top+30,limits.Bottom-30);
        Place(guide,area.Left+(area.Width-guide.Width)/2,area.Top);
        w.VX=w.VY=w.Spin=0;
        bool ready=p.Y-area.Top<=DropZone;
        guide.Background=B(ready?"#C2F1D8":"#FAF5DF");
        guideText.Text=ready?"Отпустите, чтобы восстановить":"Потяните к верхнему краю, чтобы восстановить";
        if(reading==w) {
            double px=Fit(w.X-page.Width/2,area.Left,area.Right-page.Width);
            double py=Fit(w.Y-page.Height/2,area.Top,area.Bottom-page.Height);
            Place(page,px,py);
            page.RenderTransformOrigin=new Point((w.X-px)/page.Width,(w.Y-py)/page.Height);
            progress=Math.Max(0,Math.Min(1,(area.Top+DropZone+130-p.Y)/130));
            DrawPage();
        }
        RenderScene();
    }
    void FinishDrag(Point p,bool cancel) {
        if(!cancel)MovePaper(p);
        var w=held;
        bool dragged=moving;
        moving=false;held=null;
        if(scene.IsMouseCaptured)scene.ReleaseMouseCapture();
        guide.Visibility=Visibility.Hidden;
        Panel.SetZIndex(w.View,0);
        ClearPage();
        WakeFor(4);
        if(cancel)return;
        if(!dragged) {Collect(w);return;}
        if(p.Y-Zone(p.X,p.Y).Top>DropZone)return;
        try {
            if(System.IO.File.Exists(w.File)) restore(w.File);
            else Pop.Alert("Этой заметки уже нет в корзине.");
            scene.Children.Remove(w.View);
            papers.Remove(w);
            RenderScene();
        } catch(Exception ex) {Pop.Alert(ex.Message);}
    }
    public BasketGame(string[] items,Action<string> onRestore,Rect? screen=null,bool toss=false,Rect[] screens=null) {
        restore=onRestore;SetResourceReference(IconProperty,"PetIcon");
        WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
        ResizeMode=ResizeMode.NoResize;Topmost=true;ShowInTaskbar=false;Title="Sticky Kitty • Бумажный дождь";
        var area=SetupWorld(screen??SystemParameters.WorkArea,screens);
        Content=scene;SetupDrag();
        x=area.X+area.Width/2-95;y=area.Y+area.Height*.42-75;
        basket.RenderTransform=lean;
        basket.Effect=new System.Windows.Media.Effects.DropShadowEffect {Opacity=.29,BlurRadius=12,ShadowDepth=5};
        scene.Children.Add(basket);
        const string outline="#433652";
        const string tub="M10 28 Q95 6 180 28 L160 136 Q95 156 30 136 Z";
        basket.Children.Add(Path(tub,"#9F8CBD",outline,3));
        basket.Children.Add(Path("M12 28 Q95 0 178 28 Q95 60 12 28Z","#67577F",outline,3));
        basket.Children.Add(contents);
        var mesh=Path("M10 29 Q95 55 180 29 L160 136 Q95 156 30 136 Z",null,outline,3);
        mesh.Fill=new LinearGradientBrush(Color.FromArgb(90,218,196,255),Color.FromArgb(193,172,151,222),85);
        basket.Children.Add(mesh);
        basket.Children.Add(Path("M29 37 L45 138 M51 41 L61 140 M74 44 L78 142 M116 44 L112 142 M139 41 L129 140 M161 37 L145 138 M17 68 Q95 92 173 68 M23 103 Q95 126 167 103",null,"#82FFF9FF",3));
        basket.Children.Add(Path("M11 25 Q95 51 179 25 C190 22 190 37 180 39 Q95 65 10 39 C0 36 0 22 11 25Z","#E6DAFF",outline,3));
        var mascot=Note.Kitten(2);mascot.Width=78;mascot.Height=65;
        Place(mascot,56,55);basket.Children.Add(mascot);
        count.Width=90;count.TextAlignment=TextAlignment.Center;Place(count,50,122);basket.Children.Add(count);
        var text=PanelWindow.T((items.Length==0?"Пробные бумажки  ·  ":"")+"Потряси и лови!   Клик — собрать   ·   Esc — выход",13,true);
        text.Foreground=Brushes.White;tip.Child=text;tip.IsHitTestVisible=false;scene.Children.Add(tip);
        tip.Measure(new Size(Width,Height));Place(tip,area.Left+(area.Width-tip.DesiredSize.Width)/2,y+170);
        for(int i=0;i<(items.Length==0?5:items.Length);i++) {
            int index=i;
            if(items.Length>0 && System.IO.File.Exists(items[i]+".style"))
                int.TryParse(System.IO.File.ReadLines(items[i]+".style").FirstOrDefault(),out index);
            MakePaper(i,Math.Max(0,index),items.Length==0?null:items[i]);
        }
        basket.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
            var p=e.GetPosition(scene);grip=new Point(p.X-x,p.Y-y);
            direction=0;travel=0;lastTurn=-1;tip.Visibility=Visibility.Hidden;
            basket.CaptureMouse();e.Handled=true;
        };
        basket.MouseMove+=delegate(object sender,MouseEventArgs e) {
            if(!basket.IsMouseCaptured)return;
            var p=e.GetPosition(scene);
            double nx=p.X-grip.X,ny=p.Y-grip.Y;
            MoveBasket(nx,ny,clock.Elapsed.TotalSeconds);
        };
        basket.MouseLeftButtonUp+=delegate {basket.ReleaseMouseCapture();};
        PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Escape) Close();};
        Closed+=delegate {if(held!=null)FinishDrag(press,true);basket.ReleaseMouseCapture();PauseFrames();};
        RenderScene();
        if(toss) {Title="Sticky Kitty • Бросок в корзину";BeginToss();}
        Loaded+=delegate {if(!tossing)ResumeFrames();};
    }
    void MakePaper(int i,int serial,string file) {
        var w=new Wad {File=file,Serial=serial,X=40+(i%4)*36,Y=116-(i/4)*35,VX=random.Next(-85,85),VY=-random.Next(70,180),Angle=random.Next(360)};
        var group=new TransformGroup();group.Children.Add(w.Scale);group.Children.Add(w.Rotation);
        w.View=new Grid {Width=64,Height=60,RenderTransform=group,RenderTransformOrigin=new Point(.5,.5),Cursor=Cursors.Hand};
        var source=LoosePaper.Crumpled();
        int custom=file!=null && System.IO.File.Exists(file+".style")?Note.ReadColor(System.IO.File.ReadAllLines(file+".style")):-1;
        w.Color=Note.PaperColor(serial,custom);
        w.View.Children.Add(new Image {Source=source,Stretch=Stretch.Fill});
        w.View.Children.Add(new Border {Background=new SolidColorBrush(w.Color),Opacity=.42,OpacityMask=new ImageBrush(source){Stretch=Stretch.Fill}});
        w.View.MouseEnter+=delegate {OpenPage(w);};
        w.View.MouseLeave+=delegate {if(reading==w)ResumeFrames();};
        w.View.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){Grab(w,e);};
        contents.Children.Add(w.View);papers.Add(w);
    }
    void MoveBasket(double nx,double ny,double now) {
        var bounds=Limits(nx+95,ny+78,95,78);
        nx=Fit(nx,bounds.Left,bounds.Right-190);
        ny=Fit(ny,bounds.Top,bounds.Bottom-156);
        WakeFor(4);
        double dx=nx-x,dy=ny-y;x=nx;y=ny;
        Scoop(nx-dx,ny-dy);
        foreach(var w in papers.Where(p=>p.State==Mode.Inside)) {
            w.X-=dx*.55;w.Y-=dy*.55;
            w.VX=Clamp(w.VX-dx*5,500);w.VY=Clamp(w.VY-dy*4,480);
        }
        tilt=Clamp(tilt+dx*.21,13);
        double d=Math.Abs(dx)>=Math.Abs(dy)?dx:dy;
        if(Math.Abs(d)<1) return;
        int sign=Math.Sign(d);
        if(sign!=direction || now-turnAt>.42) {
            if(travel>=42 && now-turnAt<=.42) lastTurn=now;
            else if(now-turnAt>.42)lastTurn=-1;
            direction=sign;turnAt=now;travel=0;
        }
        travel+=Math.Abs(d);
        if(travel>=38 && lastTurn>=0 && now-lastTurn<.32) {
            Spill(-Math.Sign(dx));lastTurn=-1;
        }
    }
    static double Clamp(double n,double max) {return Math.Max(-max,Math.Min(n,max));}
    void Spill(int side) {
        var w=papers.Where(p=>p.State==Mode.Inside).OrderBy(p=>p.Y).FirstOrDefault();
        if(w==null)return;
        contents.Children.Remove(w.View);scene.Children.Add(w.View);
        w.State=Mode.Free;w.X+=x;w.Y+=y;
        w.VX=(side==0?1:side)*random.Next(225,525);w.VY=-random.Next(485,735);
        w.Spin=random.Next(-550,551);w.Age=0;
    }
    Wad reading;
    Grid page;
    ScrollViewer reader;
    TextBlock body;
    Canvas creases;
    ScaleTransform unfold;
    SkewTransform wrinkle;
    double progress,away;
    bool opening;
    void OpenPage(Wad w) {
        if(w.State!=Mode.Free || w.File==null || basket.IsMouseCaptured || (held!=null && held!=w)) return;
        ResumeFrames();
        if(reading==w) {opening=true;away=0;return;}
        string text;
        try {text=System.IO.File.ReadAllText(w.File);}
        catch(System.IO.IOException) {return;}
        catch(UnauthorizedAccessException) {return;}
        ClearPage();
        reading=w;opening=true;away=0;
        double width=Math.Min(304,Width-10),height=Math.Min(236,Height-10);
        var screen=Zone(w.X,w.Y);
        double left=Fit(w.X-width/2,screen.Left,screen.Right-width);
        double top=Fit(w.Y-height+33,screen.Top,screen.Bottom-height);
        page=new Grid {Width=width,Height=height,Background=Note.Paint(w.Color),
            Cursor=Cursors.Hand,RenderTransformOrigin=new Point((w.X-left)/width,(w.Y-top)/height),
            Effect=new System.Windows.Media.Effects.DropShadowEffect {BlurRadius=11,ShadowDepth=3,Opacity=.28}};
        page.MouseLeave+=delegate {ResumeFrames();};
        page.LostMouseCapture+=delegate {ResumeFrames();};
        Place(page,left,top);
        var transform=new TransformGroup();
        wrinkle=new SkewTransform();unfold=new ScaleTransform();
        transform.Children.Add(wrinkle);transform.Children.Add(unfold);page.RenderTransform=transform;
        var cat=Note.Kitten(w.Serial%4);cat.Margin=new Thickness(0,0,16,22);
        cat.HorizontalAlignment=HorizontalAlignment.Right;cat.VerticalAlignment=VerticalAlignment.Bottom;cat.Opacity=.12;
        page.Children.Add(cat);
        var label=PanelWindow.T("Из корзины",12,true);
        label.Margin=new Thickness(16,11,0,0);label.VerticalAlignment=VerticalAlignment.Top;
        page.Children.Add(label);
        var hint=PanelWindow.T("Тяни вверх — восстановить",12);
        hint.Margin=new Thickness(0,11,16,0);hint.VerticalAlignment=VerticalAlignment.Top;
        hint.HorizontalAlignment=HorizontalAlignment.Right;page.Children.Add(hint);
        page.Children.Add(new Border {Background=B("#353D314F"),Height=1,Margin=new Thickness(16,36,16,0),VerticalAlignment=VerticalAlignment.Top});
        body=PanelWindow.T(text.Length==0?"Пустая заметка":text,App.Font);
        body.VerticalAlignment=VerticalAlignment.Top;
        reader=new ScrollViewer {Margin=new Thickness(16,46,9,14),Content=body,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        page.Children.Add(reader);
        creases=new Canvas {IsHitTestVisible=false,ClipToBounds=true};
        for(int i=0;i<5;i++) {
            double span=width/5;
            var strip=new Border {Width=span,Height=height,Background=new LinearGradientBrush(
                Color.FromArgb(145,255,255,255),Color.FromArgb(96,65,44,81),i%2==0?0:180)};
            Place(strip,i*span,0);creases.Children.Add(strip);
        }
        creases.Children.Add(Path("M0 0 L95 96 304 0 166 111 304 236 116 154 0 236 76 127Z","#60FFFFFF",null,0));
        creases.Children.Add(Path("M0 0 L76 127 0 236 63 112Z M95 96 L304 0 166 111Z M116 154 L304 236 144 145Z","#45372751",null,0));
        page.Children.Add(creases);
        page.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
            for(var v=e.OriginalSource as Visual;v!=null && v!=page;v=VisualTreeHelper.GetParent(v) as Visual)
                if(v is System.Windows.Controls.Primitives.ScrollBar)return;
            if(reader.IsMouseCaptureWithin)return;
            Grab(w,e);
        };
        Panel.SetZIndex(page,10);scene.Children.Add(page);DrawPage();
    }
    void DrawPage() {
        double f=progress*progress*(3-2*progress);
        unfold.ScaleX=.15+.85*Math.Min(1,f*1.28);
        unfold.ScaleY=.20+.8*f*f;
        wrinkle.AngleX=12*Math.Sin(f*Math.PI*3)*(1-f);
        wrinkle.AngleY=-7*Math.Sin(f*Math.PI*2)*(1-f);
        creases.Opacity=1-.93*f*f;
        reader.Opacity=Math.Max(0,(f-.5)*2);
        page.Opacity=Math.Min(1,f*3.6);
        reading.View.Opacity=1-Math.Min(.997,f*2.6);
    }
    void AdvancePage(double dt,bool over) {
        if(reading==null)return;
        away=over?0:away+dt;
        if(over)opening=true;
        if(over && progress==1)return;
        if(away>.075)opening=false;
        progress=Math.Min(1,Math.Max(0,progress+(opening?dt/.35:-dt/.29)*App.Speed/100.0));
        if(progress==0 && !opening)ClearPage();
        else DrawPage();
    }
    void ClearPage() {
        if(reading==null)return;
        reading.View.Opacity=1;
        scene.Children.Remove(page);
        page=null;reader=null;body=null;creases=null;reading=null;progress=0;
        WakeFor(4);
    }
    void Collect(Wad w) {
        if(w.State!=Mode.Free)return;
        if(reading==w)ClearPage();
        WakeFor(3);
        w.State=Mode.Returning;w.FromX=w.X;w.FromY=w.Y;w.Age=0;
    }
    void Tick(object sender,EventArgs args) {
        double now=clock.Elapsed.TotalSeconds,dt=Math.Min(.06,now-previous);previous=now;
        if(tossing) {
            TossFrame(now,dt);
            if(!flying && wait<=0 && queuedItems==null)PauseFrames();
            return;
        }
        if(now>6 && tip.IsVisible)tip.Visibility=Visibility.Hidden;
        bool over=reading!=null && (held==reading || reading.View.IsMouseOver || page.IsMouseOver || page.IsMouseCaptureWithin);
        if(reading!=null && !moving)AdvancePage(dt,over);
        if(now>awakeUntil && !basket.IsMouseCaptured) {
            if(!tip.IsVisible && (reading==null || (over && progress==1)))PauseFrames();
            return;
        }
        while(dt>0) {double h=Math.Min(dt,1.0/120);Step(h);dt-=h;}
        RenderScene();
    }
    void Step(double dt) {
        comboLeft-=dt;
        tilt*=Math.Exp(-8*dt);
        foreach(var w in papers) {
            if(w==reading || w==held)continue;
            w.Age+=dt;
            if(w.State==Mode.Returning) {
                double t=Math.Min(1,w.Age/.41),f=t*t*(3-2*t);
                w.X=w.FromX*(1-f)+(x+95)*f;w.Y=w.FromY*(1-f)+(y+20)*f-148*Math.Sin(t*Math.PI);
                w.Angle+=520*dt;
                if(t>=1) {
                    scene.Children.Remove(w.View);contents.Children.Add(w.View);
                    w.State=Mode.Inside;w.X=95;w.Y=22;w.VX=random.Next(-110,111);w.VY=95;
                }
                continue;
            }
            bool inside=w.State==Mode.Inside;
            double prevX=w.X,prevY=w.Y;
            w.VY+=dt*(inside?1120:1640);
            w.X+=dt*w.VX;w.Y+=dt*w.VY;
            if(!inside && Crosses(w,prevX,prevY,x,y)) {Catch(w,true);continue;}
            var bounds=inside?Rect.Empty:Limits(w.X,w.Y,31,30);
            double left=inside?26+w.Y*.14:bounds.Left+31,right=inside?190-left:bounds.Right-31;
            double floor=inside?124:bounds.Bottom-30;
            if(w.X<left || w.X>right) {w.X=Math.Min(right,Math.Max(left,w.X));w.VX=(w.X==left?1:-1)*Math.Abs(w.VX)*(inside?.54:.78);}
            double roof=inside?23:bounds.Top+30;
            if(w.Y<roof) {w.Y=roof;w.VY=Math.Abs(w.VY)*(inside?.42:.76);}
            if(w.Y>floor) {
                w.Y=floor;w.VY=w.VY<78?0:-w.VY*(inside?.43:.56);
                w.VX*=Math.Exp(-dt*6);w.Spin=w.VX*1.7;
                if(Math.Abs(w.VX)<2) w.VX=w.Spin=0;
            }
            w.Angle+=dt*(inside?w.VX*2:w.Spin);
        }
        for(int i=0;i<papers.Count;i++)for(int j=i+1;j<papers.Count;j++) {
            var a=papers[i];var b=papers[j];
            if(a==held || b==held || a==reading || b==reading || a.State!=b.State || a.State==Mode.Returning) continue;
            double dx=b.X-a.X,dy=b.Y-a.Y,dist=Math.Sqrt(dx*dx+dy*dy),min=a.State==Mode.Inside?32:56;
            if(dist>=min || dist<.001)continue;
            dx/=dist;dy/=dist;
            double push=(min-dist)*.5,impulse=Math.Min(0,(b.VX-a.VX)*dx+(b.VY-a.VY)*dy)*.69;
            a.X-=dx*push;a.Y-=dy*push;b.X+=dx*push;b.Y+=dy*push;
            a.VX+=dx*impulse;a.VY+=dy*impulse;b.VX-=dx*impulse;b.VY-=dy*impulse;
        }
    }
    int lastInside=-1,lastTotal=-1;
    bool demo;
    void RenderScene() {
        Place(basket,x,y);lean.Angle=tilt;
        int inside=0;
        bool sample=false;
        foreach(var w in papers) {
            if(w.State==Mode.Inside)inside++;
            if(w.File==null)sample=true;
            Place(w.View,w.X-32,w.Y-30);w.Rotation.Angle=w.Angle;
            w.Scale.ScaleX=w.Scale.ScaleY=w.State==Mode.Inside?.61:w.State==Mode.Free?Math.Min(1,.61+w.Age*2):Math.Max(.61,1-w.Age);
        }
        if(inside!=lastInside || papers.Count!=lastTotal || demo!=sample) {
            lastInside=inside;lastTotal=papers.Count;demo=sample;
            count.Text=(demo?"Демо ":"")+inside+" / "+lastTotal;
        }
    }
    void SavePageSample() {
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()) {
            dc.DrawRectangle(new VisualBrush(page),null,new Rect(0,0,page.Width,page.Height));
        }
        var image=new System.Windows.Media.Imaging.RenderTargetBitmap((int)page.Width,(int)page.Height,96,96,PixelFormats.Pbgra32);
        image.Render(visual);
        var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
        using(var output=System.IO.File.Create("paper-preview.png")) png.Save(output);
    }
    public void Preview() {
        var draw=new DrawingVisual();
        using(var dc=draw.RenderOpen()) {
            dc.DrawRectangle(new VisualBrush(basket){Stretch=Stretch.Uniform},null,new Rect(15,12,190,156));
        }
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(440,360,192,192,PixelFormats.Pbgra32);
        bitmap.Render(draw);
        var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();
        enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var output=System.IO.File.Create("basket-preview.png")) enc.Save(output);
    }
    bool CheckEdges() {
        MoveBasket(-300,-120,12);
        if(x!=0 || y!=0)return false;
        MoveBasket(Width+300,Height+130,14);
        if(x!=Width-190 || y!=Height-156)return false;
        Spill(1);
        var test=papers.First(p=>p.State==Mode.Free);
        test.X=31;test.Y=30;test.VX=-300;test.VY=-251;
        Step(.008);
        if(test.VX<=0 || test.VY<=0)return false;
        test.X=Width-31;test.Y=Height-30;test.VX=300;test.VY=211;
        Step(.008);
        return test.VX<0 && test.VY<0;
    }
    public bool Check() {
        tip.Visibility=Visibility.Hidden;
        awakeUntil=-1;Tick(this,EventArgs.Empty);
        if(rendering)return false;
        double start=x;
        MoveBasket(start+80,y,.1);MoveBasket(start-30,y,.2);
        if(!rendering)return false;
        var w=papers.FirstOrDefault(p=>p.State==Mode.Free);
        if(w==null)return false;
        for(int i=0;i<500;i++)Step(1.0/120);
        bool landed=Math.Abs(w.Y-Height+30)<2;
        OpenPage(w);
        AdvancePage(1,true);
        UpdateLayout();
        SavePageSample();
        bool shown=progress==1 && body!=null && body.Text==System.IO.File.ReadAllText(w.File)
            && Canvas.GetTop(page)+page.Height<=Height && Canvas.GetLeft(page)>=0;
        AdvancePage(1,false);
        shown &= reading==null && w.View.Opacity==1;
        OpenPage(w);
        Collect(w);
        for(int i=0;i<100;i++)Step(1.0/120);
        RenderScene();
        bool returned=w.State==Mode.Inside;
        Spill(1);
        var test=papers.First(p=>p.State==Mode.Free);
        string file=test.File;
        OpenPage(test);held=test;press=new Point(test.X,test.Y);
        FinishDrag(new Point(Width/2,Height/2),false);
        bool safe=System.IO.File.Exists(file) && papers.Contains(test);
        OpenPage(test);held=test;press=new Point(test.X,test.Y);
        MovePaper(new Point(Width/2,32));
        bool unfolded=progress==1 && guide.Visibility==Visibility.Visible;
        FinishDrag(new Point(Width/2,0),false);
        return CheckCatches() && safe && unfolded && !papers.Contains(test) && !System.IO.File.Exists(file)
            && shown && reading==null && landed && returned && CheckEdges();
    }
}
}
