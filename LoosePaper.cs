using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace StickyKitty {
sealed class LoosePaper : Window {
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd,int index,int value);
    readonly Canvas sheet = new Canvas { Width=220,Height=192,RenderTransformOrigin=new Point(.5,.5) };
    readonly ScaleTransform scale=new ScaleTransform(.62,.18);
    readonly RotateTransform turn=new RotateTransform(-12);
    readonly TranslateTransform offset=new TranslateTransform();
    readonly TextBlock hint=new TextBlock {FontSize=13,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center};
    readonly Border badge=new Border { Background=new SolidColorBrush(Color.FromArgb(225,55,43,27)),CornerRadius=new CornerRadius(9),
        Padding=new Thickness(9,5,9,5),VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center };
    public LoosePaper(string text,Color tint) {
        Width=310; Height=270; WindowStyle=WindowStyle.None; AllowsTransparency=true;
        Background=Brushes.Transparent; ShowActivated=false; ShowInTaskbar=false; Topmost=true;
        IsHitTestVisible=false; ResizeMode=ResizeMode.NoResize;
        var root=new Grid();
        Content=root;
        root.Children.Add(sheet);
        root.Children.Add(badge);
        badge.Child=hint;
        var group=new TransformGroup();
        group.Children.Add(scale); group.Children.Add(turn); group.Children.Add(offset);
        sheet.RenderTransform=group;
        sheet.Background=Note.Paint(tint);
        sheet.Effect=new System.Windows.Media.Effects.DropShadowEffect {Opacity=.35,BlurRadius=13,ShadowDepth=6};
        var kitty=Note.Kitten(1);kitty.Opacity=.32;Canvas.SetLeft(kitty,115);Canvas.SetTop(kitty,105);sheet.Children.Add(kitty);
        var label=new TextBlock {Text=text,Width=190,Height=158,TextWrapping=TextWrapping.Wrap,
            TextTrimming=TextTrimming.CharacterEllipsis,FontSize=15,Foreground=Brushes.SaddleBrown};
        Canvas.SetLeft(label,15); Canvas.SetTop(label,17); sheet.Children.Add(label);
        SourceInitialized+=delegate {
            var h=new WindowInteropHelper(this).Handle;
            SetWindowLong(h,-20,GetWindowLong(h,-20)|0x20|0x08000000|0x80);
        };
        Follow(false);
        Show();
        Animate(scale,ScaleTransform.ScaleYProperty,1,235);
        Animate(scale,ScaleTransform.ScaleXProperty,1,190);
        Animate(turn,RotateTransform.AngleProperty,5,245);
    }
    static void Animate(Animatable obj,DependencyProperty key,double value,int ms) {
        obj.BeginAnimation(key,new DoubleAnimation(value,App.Duration(ms)){
            EasingFunction=new CubicEase {EasingMode=EasingMode.EaseOut}});
    }
    public void Follow(bool copy) {
        var mouse=System.Windows.Forms.Cursor.Position;
        var dpi=PresentationSource.FromVisual(this);
        var p=new Point(mouse.X,mouse.Y);
        if(dpi!=null) p=dpi.CompositionTarget.TransformFromDevice.Transform(p);
        Left=p.X-155; Top=p.Y-135;
        hint.Text=copy?"Отпустите, чтобы скопировать":"Отпустите, чтобы удалить  ·  Esc — отмена";
    }
    static System.Windows.Media.Imaging.BitmapSource ball;
    public static ImageSource Crumpled() {
        if(ball!=null) return ball;
        using(var input=typeof(LoosePaper).Assembly.GetManifestResourceStream("Ball.png")) {
            var png=System.Windows.Media.Imaging.BitmapFrame.Create(input);
            var src=new System.Windows.Media.Imaging.FormatConvertedBitmap(png,PixelFormats.Bgra32,null,0);
            var region=new Int32Rect(175,190,390,360);
            var pixels=new byte[region.Width*region.Height*4];
            src.CopyPixels(region,pixels,region.Width*4,0);
            for(int i=0;i<pixels.Length;i+=4) {
                int green=pixels[i+1]-Math.Max(pixels[i],pixels[i+2]);
                pixels[i+3]=(byte)Math.Max(0,Math.Min(255,265-green*3));
                if(green>5) pixels[i+1]=(byte)(pixels[i+1]-green+4);
            }
            ball=System.Windows.Media.Imaging.BitmapSource.Create(region.Width,region.Height,96,96,PixelFormats.Bgra32,null,pixels,region.Width*4);
            ball.Freeze();
            return ball;
        }
    }
    static DoubleAnimationUsingKeyFrames Motion(params double[] values) {
        var a=new DoubleAnimationUsingKeyFrames();
        for(int i=0;i<values.Length;i+=2)
            a.KeyFrames.Add(new SplineDoubleKeyFrame(values[i+1],KeyTime.FromTimeSpan(App.Duration(values[i])),new KeySpline(.32,.08,.63,.99)));
        return a;
    }
    void Crush() {
        var wad=new Image {Source=Crumpled(),Width=181,Height=168,RenderTransformOrigin=new Point(.5,.5),
            Effect=new System.Windows.Media.Effects.DropShadowEffect {BlurRadius=11,ShadowDepth=6,Opacity=.37}};
        ((Grid)Content).Children.Add(wad);
        var spin=new RotateTransform();
        var squeeze=new ScaleTransform();
        var fall=new TranslateTransform();
        var transforms=new TransformGroup();
        transforms.Children.Add(squeeze); transforms.Children.Add(spin); transforms.Children.Add(fall);
        wad.RenderTransform=transforms;
        sheet.BeginAnimation(OpacityProperty,Motion(0,1,120,1,265,0));
        Animate(scale,ScaleTransform.ScaleXProperty,.32,310);
        Animate(scale,ScaleTransform.ScaleYProperty,.46,295);
        Animate(turn,RotateTransform.AngleProperty,-35,300);
        sheet.Clip=Geometry.Parse("M0 0 L220 0 220 192 0 192 Z");
        var cut=new PathGeometry();
        var fig=new PathFigure {StartPoint=new Point(0,0),IsClosed=true};
        cut.Figures.Add(fig);
        var r=new Random(39);
        for(int i=1;i<40;i++) {
            int d=i%10;
            var origin=new Point(i<10?22*d:i<20?220:i<30?220-22*d:0,i<10?0:i<20?19.2*d:i<30?192:192-19.2*d);
            double f=i%2==0?.63+r.NextDouble()*.23:.08;
            var end=new Point(origin.X+(110-origin.X)*f,origin.Y+(96-origin.Y)*f);
            var seg=new LineSegment(origin,true);
            fig.Segments.Add(seg);
            seg.BeginAnimation(LineSegment.PointProperty,new PointAnimation(end,App.Duration(220+r.Next(80))));
        }
        sheet.Clip=cut;
        wad.BeginAnimation(OpacityProperty,Motion(0,0,80,0,225,1,615,1,785,0));
        squeeze.BeginAnimation(ScaleTransform.ScaleXProperty,Motion(0,1.18,215,.86,340,.55,450,.65,565,.59,785,.39));
        squeeze.BeginAnimation(ScaleTransform.ScaleYProperty,Motion(0,1.02,215,.73,340,.61,450,.59,565,.56,785,.36));
        spin.BeginAnimation(RotateTransform.AngleProperty,Motion(0,-30,365,26,550,14,785,91));
        fall.BeginAnimation(TranslateTransform.YProperty,Motion(0,0,370,-11,565,2,795,115));
    }
    public void Finish(bool remove,Point home,Action done) {
        badge.Visibility=Visibility.Hidden;
        int time=remove?805:310;
        if(remove) Crush();
        else {
            BeginAnimation(LeftProperty,new DoubleAnimation(home.X-155,App.Duration(time)));
            BeginAnimation(TopProperty,new DoubleAnimation(home.Y-135,App.Duration(time)));
        }
        if(!remove) {
        Animate(offset,TranslateTransform.YProperty,remove?70:0,time);
        Animate(scale,ScaleTransform.ScaleXProperty,remove?.13:.94,time);
        Animate(scale,ScaleTransform.ScaleYProperty,remove?.15:.08,time);
        Animate(turn,RotateTransform.AngleProperty,remove?148:0,time);
        }
        var timer=new DispatcherTimer {Interval=App.Duration(time)};
        timer.Tick+=delegate { timer.Stop(); Close(); done(); };
        timer.Start();
    }
}
}
