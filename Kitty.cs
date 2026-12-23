using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Runtime.InteropServices;

namespace StickyKitty {
sealed partial class Kitty {
    public int Breed,Pattern=1;
    public string[] Fur={"#FFBF70","#FFFAEB","#845044"};
    public static readonly string[] Breeds={"Британец","Скоттиш-фолд","Мейн-кун","Сиамский","Персидский","Сфинкс"};
    public static readonly string[] Patterns={"Сплошной","Биколор","Полоски","Пятна","Колор-пойнт","Триколор"};
    public string Code {get{return Breed+"|"+Pattern+"|"+string.Join("|",Fur)+"|"+Extras;}}
    public static Kitty Parse(string data) {
        var f=data.Trim().Split('|');int a,b;
        if(f.Length<5 || !int.TryParse(f[0],out a)||a<0||a>=6||!int.TryParse(f[1],out b)||b<0||b>=6 ||
            !f.Skip(2).Take(3).All(v=>v.Length==7 && v[0]=='#' && v.Skip(1).All(Uri.IsHexDigit)))return new Kitty();
        var pet=new Kitty {Breed=a,Pattern=b,Fur=f.Skip(2).Take(3).ToArray()};
        pet.ReadExtras(f);return pet;
    }
    static Brush B(string code) {return PanelWindow.B(code);}
    static Pen Edge(string hex,double width) {
        return new Pen(B(hex),width){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
    }
    const string ink="#302633";
    static void Shape(DrawingContext c,string geom,string fill=null,double width=0) {
        c.DrawGeometry(fill==null?null:B(fill),width==0?null:Edge(ink,width),Geometry.Parse(geom));
    }
    static void Dot(DrawingContext c,double x,double y,double w,double h,string fill) {
        c.DrawEllipse(B(fill),null,new Point(x,y),w,h);
    }
    static readonly string[] Heads={
        "M11 41 Q8 20 15 9 Q20 4 35 21 Q50 16 65 21 Q80 4 85 9 Q92 19 89 41 C112 99 -12 99 11 41Z",
        "M10 42 Q-1 32 11 22 Q23 12 35 20 Q50 16 65 20 Q77 12 89 22 Q101 32 90 42 C110 98 -10 98 10 42Z",
        "M11 37 L10 7 19 13 21 5 35 23 Q51 18 65 23 L79 5 81 13 90 7 89 37 97 48 91 47 96 61 87 59 Q82 77 63 79 L50 86 37 79 Q18 77 13 59 L4 61 9 47 3 48Z",
        "M15 44 Q6 25 9 6 Q25 11 36 25 Q50 21 64 25 Q75 11 91 6 Q94 25 85 44 Q85 65 57 80 Q50 84 43 80 Q15 65 15 44Z",
        "M12 36 Q12 14 21 15 L33 21 Q40 14 50 19 Q60 14 67 21 L79 15 Q88 14 88 36 Q102 41 93 53 Q100 69 82 72 Q73 85 61 80 Q50 89 39 80 Q27 85 18 72 Q0 69 7 53 Q-2 41 12 36Z",
        "M21 48 Q2 36 5 5 Q21 4 36 27 Q50 24 64 27 Q79 4 95 5 Q98 36 79 48 Q78 68 58 80 Q50 85 42 80 Q22 68 21 48Z"
    };
    public enum Mood { Idle, Purr, Hop, Wink, Surprise, Sleep }
    void Head(DrawingContext c,IdleMotion motion,Mood mood) {
        string a=Fur[0],b=Fur[1],d=Fur[2];
        var path=Geometry.Parse(Heads[Breed]);
        c.DrawGeometry(B(a),null,path);c.PushClip(path);
        switch(Pattern) {
            case 1: Shape(c,"M0 71 Q35 66 45 42 Q50 31 55 42 Q65 66 100 71 V92 H0Z",b);break;
            case 2: Shape(c,"M27 15 L39 14 40 38Z M44 12 H56 L50 40Z M62 14 L73 15 60 38Z M0 44 L26 55 0 51Z M0 60 L27 61 0 68Z M100 44 L74 55 100 51Z M100 60 L73 61 100 68Z",b);break;
            case 3: Dot(c,27,29,22,29,b);Dot(c,80,76,22,18,b);Dot(c,71,22,13,17,b);break;
            case 4: Dot(c,50,55,30,24,b);Dot(c,15,14,20,18,b);Dot(c,85,14,20,18,b);break;
            case 5: Dot(c,18,18,31,40,d);Dot(c,84,25,30,36,b);Shape(c,"M45 90 Q39 58 53 60 Q65 83 100 66 V90Z",b);break;
        }
        c.Pop();c.DrawGeometry(null,Edge(ink,4.8),path);
        if(Breed==1)Shape(c,"M9 39 L20 28 29 21 M91 39 L80 28 71 21",null,3.2);
        else if(Breed==5) {
            Shape(c,"M11 12 Q25 18 27 38 Q14 34 11 12 M89 12 Q75 18 73 38 Q86 34 89 12","#EB948F");
            Shape(c,"M41 33 Q50 30 59 33 M44 38 Q50 36 56 38",null,1.8);
        } else if(Breed!=4)Shape(c,"M17 17 Q23 19 29 27 L17 32Z M83 17 Q77 19 71 27 L83 32Z","#F29291");
        if(Breed==2)Shape(c,"M10 10 L7 3 M90 10 L93 3",null,3);
        double eye=Breed==4?53:50;
        foreach(int side in new[]{-1,1}) {
            double x=50+side*(Breed==5?14:17);
            if(mood==Mood.Sleep || mood==Mood.Purr || (mood==Mood.Wink && side<0)) {
                c.PushTransform(new TranslateTransform(x,eye));
                Shape(c,mood==Mood.Sleep?"M-6 0 Q0 6 6 0":"M-6 2 Q0 -6 6 2",null,3.6);c.Pop();
            } else {
                if(motion!=null){motion.Eyes.CenterY=eye;c.PushTransform(motion.Eyes);}
                if(mood==Mood.Surprise) {
                    Dot(c,x,eye,7,8,ink);Dot(c,x+2,eye+3,1.6,1.6,"#FFFFFF");
                } else if(Breed==3||Breed==5) {
                    Dot(c,x,eye,7,6,ink);Dot(c,x,eye,5,4,Breed==3?"#89E2FF":"#CFEF93");Dot(c,x,eye,2,4,ink);
                } else Dot(c,x,eye,Breed==4?5.8:4.1,Breed==4?6:5,ink);
                Dot(c,x-1.3,eye-1.8,1.4,1.4,"#FFFFFF");
                if(motion!=null)c.Pop();
            }
            Dot(c,x+side*5,eye+9,5.5,2.7,"#D9F28C91");
        }
        if(mood==Mood.Hop)Shape(c,"M43 62 Q50 65 57 62 Q50 80 43 62Z","#F77B91",2.6);
        else if(mood==Mood.Surprise)Dot(c,50,67,3.6,4.3,ink);
        else if(Breed==4 && mood==Mood.Idle)Shape(c,"M44 67 Q50 60 56 67",null,2.8);
        else Shape(c,"M42 62 Q46 69 50 61 Q54 69 58 62",null,2.8);
        Shape(c,"M46 57 Q50 55 54 57 L50 61Z",ink,1);
        if(Breed!=5)Shape(c,"M18 54 L6 51 M18 60 L5 63 M82 54 L94 51 M82 60 L95 63",null,2.5);
        Dress(c);
    }
    static void Accent(DrawingContext c,Mood mood) {
        switch(mood) {
            case Mood.Sleep:
                Shape(c,"M105 12 H118 L109 23 H119 V27 H102 V23 L111 16 H105Z M130 -2 H148 V3 L136 16 H148 V21 H128 V16 L140 3 H130Z","#C5B7FF",2);break;
            case Mood.Purr:
                Shape(c,"M118 24 C87 6 110 -6 118 6 C126 -6 149 6 118 24Z","#FF6586",2.8);
                Shape(c,"M140 24 C126 15 136 10 140 15 C144 10 154 15 140 24Z","#FFA5B5",2);break;
            case Mood.Hop:
                Shape(c,"M113 17 V2 L134 -1 V15 H130 V6 L117 8 V17Z","#AD98FF",2.4);
                c.DrawEllipse(B("#AD98FF"),Edge(ink,2.4),new Point(110,18),7,5);
                c.DrawEllipse(B("#AD98FF"),Edge(ink,2.4),new Point(127,16),7,5);break;
            case Mood.Wink:
                Shape(c,"M115 -2 Q117 10 128 11 Q117 13 115 24 Q112 13 102 11 Q112 9 115 -2Z M138 9 L141 15 147 18 141 21 138 27 135 21 129 18 135 15Z","#FFDF62",2.5);break;
            case Mood.Surprise:
                Shape(c,"M112 0 Q118 -3 124 0 L121 13 H115Z","#FF9455",2.5);
                c.DrawEllipse(B("#FF9455"),Edge(ink,2.5),new Point(118,20),3.6,3.6);break;
        }
    }
    public DrawingImage Art(bool face,IdleMotion motion=null,Mood mood=Mood.Idle) {
        var drawing=new DrawingGroup();
        using(var c=drawing.Open()) {
            if(face)Head(c,motion,mood);
            else {
                string a=Fur[0],b=Fur[1],d=Fur[2];
                c.DrawRectangle(Brushes.Transparent,null,new Rect(-2,-4,223,122));
                var tail=mood==Mood.Sleep?Geometry.Parse("M147 92 C189 121 213 92 195 81 Q187 77 183 85"):Tail(motion);
                c.DrawGeometry(null,Edge(ink,19),tail);
                c.DrawGeometry(null,Edge(Pattern==0?a:Pattern==5?d:b,10),tail);
                Body(c);
                Shape(c,"M137 84 Q117 76 107 97 Q83 95 89 110 Q104 117 136 110",a,4);
                c.PushTransform(new TranslateTransform(4,18));Head(c,motion,mood);c.Pop();
                Accent(c,mood);
                Shape(c,"M25 96 C12 95 9 113 26 113 H40 Q52 108 42 100 M70 100 Q53 98 55 111 Q69 116 82 111 Q90 99 76 97",Pattern==0?a:b,4);
            }
        }
        var image=new DrawingImage(drawing);if(motion==null)image.Freeze();return image;
    }
}
partial class App {
    public Kitty Pet=new Kitty();
    string PetFile {get{return Path.Combine(dir,"kitty.ini");}}
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
    System.Drawing.Icon petIcon;
    public void ApplyPet(Kitty kitty,bool save) {
        if(save)File.WriteAllText(PetFile,kitty.Code);
        Pet=kitty;
        var face=kitty.Art(true);
        Note.UpdatePictures(kitty);
        ShowDeskPet();
        var visual=new DrawingVisual();
        using(var ctx=visual.RenderOpen())ctx.DrawImage(face,new Rect(1,4,62,56));
        var bmp=new RenderTargetBitmap(64,64,96,96,PixelFormats.Pbgra32);bmp.Render(visual);
        Resources["PetIcon"]=bmp;
        foreach(Window window in Windows)window.Icon=bmp;
        if(tray==null)return;
        using(var stream=new MemoryStream()) {
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));enc.Save(stream);stream.Position=0;
            using(var bitmap=new System.Drawing.Bitmap(stream)) {
                var h=bitmap.GetHicon();
                try {
                    var old=petIcon;petIcon=(System.Drawing.Icon)System.Drawing.Icon.FromHandle(h).Clone();
                    tray.Icon=petIcon;if(old!=null)old.Dispose();
                } finally {DestroyIcon(h);}
            }
        }
    }
    void LoadPet() {ApplyPet(File.Exists(PetFile)?Kitty.Parse(File.ReadAllText(PetFile)):new Kitty(),false);}
}
partial class Note {
    // DynamicResource detaches weak Freezable handlers during animation ticks on older WPF.
    // Share the animated images directly and only retain weak references to their views.
    static readonly System.Collections.Generic.List<WeakReference<Image>>[] views={
        new System.Collections.Generic.List<WeakReference<Image>>(),
        new System.Collections.Generic.List<WeakReference<Image>>()};
    static readonly DrawingImage[] pictures=new DrawingImage[2];
    static readonly System.Windows.Threading.DispatcherTimer gestures=new System.Windows.Threading.DispatcherTimer {Interval=TimeSpan.FromSeconds(5)};
    static Kitty.IdleMotion motion;
    static int visiblePictures;
    static Note() {gestures.Tick+=delegate {motion.Play();};}
    public static void UpdatePictures(Kitty kitty) {
        motion=new Kitty.IdleMotion();
        for(int i=0;i<2;i++) {
            pictures[i]=kitty.Art(i==1,motion);
            views[i].RemoveAll(w=>{
                Image view;
                if(!w.TryGetTarget(out view))return true;
                view.Source=pictures[i];return false;
            });
        }
    }
    public static Image Kitten(int pose) {
        var icon=new Image {Width=92,Height=79,IsHitTestVisible=false,Stretch=Stretch.Uniform};
        int index=pose==2?1:0;
        icon.Source=pictures[index];
        icon.IsVisibleChanged+=delegate {
            visiblePictures+=icon.IsVisible?1:-1;
            if(visiblePictures==1 && icon.IsVisible)gestures.Start();
            if(visiblePictures==0)gestures.Stop();
        };
        var list=views[index];
        if(list.Count>=64)list.RemoveAll(w=>{Image view;return !w.TryGetTarget(out view);});
        list.Add(new WeakReference<Image>(icon));
        return icon;
    }
}
}
