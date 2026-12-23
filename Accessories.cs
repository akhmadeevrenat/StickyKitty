using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace StickyKitty {
sealed partial class Kitty {
    public int[] Wear={0,0,0};
    public string[] Dye={"#9D83EA","#487CA0","#F56783"};
    public bool OnDesk=true;
    public static readonly string[][] Styles={
        new[]{"Без шапки","С помпоном","Берет","Корона","Цилиндр","Бантик на ушке"},
        new[]{"Без очков","Круглые","Прямоугольные","Солнечные","Сердечки"},
        new[]{"Без украшения","Бабочка","Бубенчик","Шарф","Косынка"}
    };
    public string Extras {get{return string.Join("|",Wear)+"|"+string.Join("|",Dye)+"|"+(OnDesk?"1":"0");}}
    void ReadExtras(string[] fields) {
        if(fields.Length!=12)return;
        for(int i=0;i<3;i++) {
            int n;
            if(int.TryParse(fields[5+i],out n) && n>=0 && n<Styles[i].Length)Wear[i]=n;
            string c=fields[8+i];
            if(c.Length==7 && c[0]=='#' && c.Skip(1).All(Uri.IsHexDigit))Dye[i]=c;
        }
        OnDesk=fields[11]!="0";
    }
    void Bow(DrawingContext c,double x,double y,string color,double size) {
        c.PushTransform(new TranslateTransform(x,y));c.PushTransform(new ScaleTransform(size,size));
        Shape(c,"M0 0 Q-24 -18 -22 -6 L-22 7 Q-23 17 0 2 Q23 17 22 7 L22 -7 Q22 -18 0 0Z",color,3);
        Shape(c,"M-5 0 L-12 -2 M5 0 L12 -2",null,2);
        c.DrawEllipse(B(color),Edge(ink,2.5),new Point(0,0),5.5,6);
        c.Pop();c.Pop();
    }
    void Dress(DrawingContext c) {
        string h=Dye[0],g=Dye[1],s=Dye[2];
        switch(Wear[0]) {
            case 1:
                Shape(c,"M21 21 C21 -16 79 -16 79 21Z",h,3);
                c.DrawEllipse(B("#FFFAEB"),Edge(ink,3),new Point(50,-10),8,8);
                Shape(c,"M20 17 Q50 12 80 17 Q86 23 80 29 Q50 24 20 29 Q14 23 20 17Z",h,3);
                Shape(c,"M30 19 v6 M40 18 v6 M50 17 v6 M60 18 v6 M70 19 v6",null,1.5);break;
            case 2:
                Shape(c,"M49 1 L45 -7",null,5);
                Shape(c,"M20 23 C-7 7 56 -12 78 5 Q94 16 74 23 Q45 18 20 23Z",h,3);
                Shape(c,"M22 21 Q50 15 75 21 L74 27 Q50 22 22 27Z",h,3);break;
            case 3:
                Shape(c,"M30 23 L24 -2 39 8 50 -10 61 8 76 -2 70 23 Q50 19 30 23Z",h,3);
                Shape(c,"M50 5 L55 11 50 17 45 11Z","#FFFAE5",1.6);break;
            case 4:
                Shape(c,"M30 18 L26 -12 Q50 -16 74 -12 L70 18Z",h,3);
                Shape(c,"M29 8 H71 V18 H29Z","#FFF0D5",2);
                Shape(c,"M18 18 Q50 14 82 18 Q88 26 80 26 H20 Q12 26 18 18Z",h,3);break;
            case 5:
                c.PushTransform(new RotateTransform(22,75,19));Bow(c,75,19,h,.86);c.Pop();break;
        }
        if(Wear[1]!=0) {
            double eye=Breed==4?53:50;
            c.PushTransform(new TranslateTransform(0,eye));
            c.DrawLine(Edge(g,4),new Point(44,-1),new Point(56,-1));
            foreach(int sign in new[]{-1,1}) {
                c.PushTransform(new TranslateTransform(50+sign*16,0));
                Brush lens=Wear[1]==3?B(g):B("#28FFFFFF");
                if(Wear[1]==4)Shape(c,"M0 13 C-29 -5 -9 -20 0 -8 C9 -20 29 -5 0 13Z",null,2);
                if(Wear[1]==4)c.DrawGeometry(lens,Edge(g,3.6),Geometry.Parse("M0 13 C-29 -5 -9 -20 0 -8 C9 -20 29 -5 0 13Z"));
                else if(Wear[1]==1)c.DrawEllipse(lens,Edge(g,3.6),new Point(),13,12);
                else c.DrawRoundedRectangle(lens,Edge(g,3.6),new Rect(-13,-10,26,20),5,5);
                if(Wear[1]==3)c.DrawLine(Edge("#DFFFFFFF",3),new Point(-7,3),new Point(-1,-4));
                c.Pop();
            }
            c.Pop();
        }
        switch(Wear[2]) {
            case 1: Bow(c,50,82,s,.91);break;
            case 2:
                Shape(c,"M25 75 Q50 83 75 75 L71 83 Q50 90 29 83Z",s,2.5);
                c.DrawEllipse(B("#FFD75E"),Edge(ink,2),new Point(50,87),7,7);
                Shape(c,"M44 86 H56 M50 90 V94",null,2);break;
            case 3:
                Shape(c,"M62 79 Q78 85 94 81 L90 94 Q68 96 56 83Z",s,2.6);
                Shape(c,"M24 73 Q50 81 76 73 Q83 79 74 85 Q50 91 26 85 Q18 80 24 73Z",s,3);break;
            case 4:
                Shape(c,"M22 74 Q50 82 78 74 L50 95Z",s,2.5);
                Dot(c,50,85,3,3,"#FFFDF9");break;
        }
    }
    // Only animate the eyes and tail during a short gesture. Between gestures
    // there are no active animation clocks or per-frame drawing updates.
    public sealed class IdleMotion {
        public readonly ScaleTransform Eyes=new ScaleTransform();
        public readonly BezierSegment Tip=new BezierSegment(new Point(178,96),new Point(197,74),new Point(186,36),true);
        int gestures;
        public void Play() {
            if(++gestures%3!=0) {
                Eyes.BeginAnimation(ScaleTransform.ScaleYProperty,App.Motion(0,1,90,.12,155,.12,260,1));
                return;
            }
            var wave=new PointAnimationUsingKeyFrames();
            int i=0;
            foreach(int dx in new[]{0,-24,21,-12,0}) {
                var time=KeyTime.FromTimeSpan(App.Duration(i++*320));
                wave.KeyFrames.Add(new SplinePointKeyFrame(new Point(186+dx,36+Math.Abs(dx)*.42),time,new KeySpline(.36,0,.64,1)));
            }
            Tip.BeginAnimation(BezierSegment.Point3Property,wave);
        }
    }
    static Geometry Tail(IdleMotion motion) {
        var path=new PathGeometry();
        var figure=new PathFigure {StartPoint=new Point(138,89),IsFilled=false};
        figure.Segments.Add(motion==null?new BezierSegment(new Point(178,96),new Point(197,74),new Point(186,36),true):motion.Tip);
        path.Figures.Add(figure);
        return path;
    }
}
}
