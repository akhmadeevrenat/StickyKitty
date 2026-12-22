using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Shape=System.Windows.Shapes.Path;
namespace StickyKitty {
partial class Note {
    static readonly Random random=new Random();
    public static readonly string[] colors={"#FFE781","#A9E4D3","#FFBFC6","#ACD9FA","#D7C3FB","#FFC999","#CDE997","#F6BCE2"};
    public int Serial;
    public string Group="";
    public Color Tint;
    int cat;
    public string Meta {get{return FileName+".style";}}
    public void SaveStyle() {
        File.WriteAllLines(Meta,new[]{Serial.ToString(),cat.ToString(),Group,Position.ToString(),Order.ToString(),CustomColor.ToString(),GeometryLine()});
    }
    void ReadStyle(int index) {
        Serial=index; cat=random.Next(4);
        if(File.Exists(Meta)) {
            var fields=File.ReadAllLines(Meta);
            int a,b;
            if(fields.Length>=3 && int.TryParse(fields[0],out a) && a>=0 && int.TryParse(fields[1],out b) && b>=0 && b<4) {
                Serial=a; cat=b; Group=fields[2];CustomColor=ReadColor(fields);
                if(fields.Length>6)ReadGeometry(fields[6]);
                int pos;
                if(fields.Length>3 && int.TryParse(fields[3],out pos) && pos>=0 && pos<=100000)Position=pos;
                int rank;
                if(fields.Length>4 && int.TryParse(fields[4],out rank) && rank>=0)Order=rank;
            }
        } else SaveStyle();
        Tint=PaperColor(Serial,CustomColor);
    }
    public static Brush Paint(Color c) {
        var g=new LinearGradientBrush {StartPoint=new Point(.3,0),EndPoint=new Point(.45,1)};
        g.GradientStops.Add(new GradientStop(c,0));
        g.GradientStops.Add(new GradientStop(Color.FromRgb((byte)(c.R*.59+104),(byte)(c.G*.59+104),(byte)(c.B*.59+104)),.82));
        g.GradientStops.Add(new GradientStop(c,.99));
        return g;
    }
    void Decorate(Grid paper) {
        double angle=new[]{-1.7,1.25,-.65,2.05,-1.1,.75}[Serial%6];
        var transform=new TransformGroup();
        transform.Children.Add(new RotateTransform(angle,144,126));
        transform.Children.Add(Slide);
        paper.RenderTransform=transform;
        var shape=new Shape {Stretch=Stretch.Fill,Fill=Paint(Tint),Data=Geometry.Parse(
            Serial%2==0?"M0 0 L270 0 L270 205 Q269 241 248 248 Q161 255 0 249 Z":
            "M0 0 L270 0 L270 250 Q141 254 20 248 Q2 244 0 212 Z")};
        shape.Effect=new System.Windows.Media.Effects.DropShadowEffect {BlurRadius=10,ShadowDepth=4,Direction=80,Opacity=.32};
        surface=shape;
        paper.Children.Add(shape);
        var fold=new Shape {Data=Geometry.Parse("M0 34 Q26 31 34 0 Q34 25 0 34Z"),
            Fill=new LinearGradientBrush(InkColor("#55FFFFFF"),InkColor("#27000000"),45),
            VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=Serial%2==0?HorizontalAlignment.Right:HorizontalAlignment.Left,
            Margin=new Thickness(1,0,1,3),IsHitTestVisible=false};
        if(Serial%2!=0) fold.LayoutTransform=new ScaleTransform(-1,1);
        paper.Children.Add(fold);
        var kitten=Kitten(cat);
        kitten.HorizontalAlignment=Serial%3==2?HorizontalAlignment.Left:HorizontalAlignment.Right;
        kitten.VerticalAlignment=VerticalAlignment.Bottom;
        kitten.Margin=new Thickness(19,0,19,34);
        paper.Children.Add(kitten);
        paper.Children.Add(new Border {Height=1,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(13,43,13,0),Background=Ink("#36393042")});
    }
    static Color InkColor(string s) {return (Color)ColorConverter.ConvertFromString(s);}
    public static Shape Kitten(int pose) {
        string[] poses={
            "M24 27 L22 10 35 18 Q45 15 54 18 L66 9 65 29 Q71 43 58 48 C69 58 66 75 60 78 L28 78 Q17 70 29 48 Q17 42 24 27 M29 48 Q41 53 58 48 M62 74 C94 80 92 51 81 56 C74 60 88 67 68 68 M34 67 L34 77 M45 65 L45 77 M53 67 L53 77 M33 32 l0 2 M55 32 l0 2 M40 37 q3 4 5 0 q2 4 5 0 M26 35 l-13 -3 M26 39 l-13 3 M63 35 l12 -3 M63 39 l13 3",
            "M15 48 Q9 31 27 20 C59 0 95 23 86 54 Q80 73 46 66 C31 63 41 51 52 54 C81 60 77 30 60 30 M16 47 L13 28 27 35 41 33 52 24 52 44 Q60 61 37 63 Q10 67 16 47 M20 48 q4 5 8 0 M38 47 q4 5 8 0 M31 53 l3 1 M7 10 h9 l-9 10 h10 M24 1 h6 l-6 7 h7",
            "M9 68 H95 M20 67 Q11 56 21 35 L19 15 36 25 Q49 21 60 25 L77 13 75 37 Q86 54 77 67 M28 67 C27 54 43 57 42 68 C42 81 28 80 28 67 M59 67 C56 54 74 56 73 68 C73 80 59 82 59 67 M32 42 l0 3 M65 42 l0 3 M44 48 q4 5 6 0 q2 5 6 0 M8 43 l17 4 M10 55 l14 -3 M74 47 l16 -4 M75 52 l16 3",
            "M34 77 Q25 65 36 48 Q21 41 27 24 L26 10 38 16 Q47 12 58 16 L69 6 70 27 Q75 40 61 48 Q76 66 66 77 Z M37 48 Q49 52 61 48 M65 76 C98 76 79 45 92 42 M33 60 C22 62 11 56 12 43 C12 34 23 33 23 44 Q23 52 32 49 M35 30 q4 -5 8 0 M54 30 q4 -5 8 0 M44 35 q4 5 6 0 q2 5 6 0 M47 66 v10 M10 19 C-2 11 4 3 10 9 C17 2 22 12 10 19 Z"};
        return new Shape {Data=Geometry.Parse(poses[pose]),Stroke=Ink("#44374A"),StrokeThickness=2.3,
            StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            Opacity=.23,IsHitTestVisible=false,Stretch=Stretch.Uniform,Width=92,Height=79};
    }
    public void ChooseGroup(App app,Button button) {

        var menu=new Pop("Группы");
        foreach(string name in app.Groups()) {
            string choice=name;
            menu.Row(name==""?"Без группы":name,name==Group?"✓":"",delegate {app.MoveTo(this,choice);},name==Group?"#BEE9DB":"#FFFFFF");
        }
        if(Group!="") menu.Row(app.Folded(Group)?"Закрепить раскрытой":"Свернуть группу","",delegate {app.Fold(Group);});
        menu.Row("＋  Создать группу","",delegate {
            var value=Pop.Ask("Новая группа","Название группы","Создать",true);
            if(value!=null) app.MoveTo(this,value);
        },"#E9DEFF");
        menu.Closed+=delegate {delay.Start();};
        delay.Stop();menu.AtCursor();
    }
}
}
