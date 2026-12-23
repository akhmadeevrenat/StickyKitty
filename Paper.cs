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
    Image kitten;
    public string Meta {get{return FileName+".style";}}
    string[] savedStyle;
    public void SaveStyle() {
        var fields=new[]{Serial.ToString(),cat.ToString(),Group,Position.ToString(),Order.ToString(),CustomColor.ToString(),GeometryLine()};
        if(savedStyle!=null && fields.SequenceEqual(savedStyle))return;
        File.WriteAllLines(Meta,fields);
        savedStyle=fields;
    }
    void ReadStyle(int index) {
        Serial=index; cat=random.Next(4);
        if(File.Exists(Meta)) {
            var fields=savedStyle=File.ReadAllLines(Meta);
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
        kitten=Kitten(cat);kitten.Opacity=.32;kitten.Visibility=Visibility.Hidden;
        kitten.HorizontalAlignment=Serial%3==2?HorizontalAlignment.Left:HorizontalAlignment.Right;
        kitten.VerticalAlignment=VerticalAlignment.Bottom;
        kitten.Margin=new Thickness(19,0,19,34);
        paper.Children.Add(kitten);
        paper.Children.Add(new Border {Height=1,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(13,43,13,0),Background=Ink("#36393042")});
    }
    static Color InkColor(string s) {return (Color)ColorConverter.ConvertFromString(s);}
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
