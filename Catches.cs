using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls;
namespace StickyKitty {
partial class BasketGame {
    int combo;
    double comboLeft;
    Border score;
    void Catch(Wad w,bool airborne) {
        scene.Children.Remove(w.View);
        contents.Children.Add(w.View);
        w.State=Mode.Inside;w.X=Math.Max(38,Math.Min(152,w.X-x));w.Y=25;
        w.VX=Clamp(w.VX*.19,95);w.VY=160;w.Spin=0;w.Age=0;
        awakeUntil=clock.Elapsed.TotalSeconds+3;
        if(!airborne)return;
        combo=comboLeft>0?combo+1:1;
        comboLeft=2.5;
        Burst();
    }
    void Scoop(double oldX,double oldY) {
        foreach(var w in papers) {
            if(w.State!=Mode.Free || held==w || reading==w)continue;
            double bottom=Limits(w.X,w.Y,31,30).Bottom;
            if(w.Y>=bottom-35 && Math.Abs(w.X-x-95)<95 && Math.Abs(y+156-bottom)<=45)Catch(w,false);
            else if(Crosses(w,w.X,w.Y,oldX,oldY))Catch(w,true);
        }
    }
    bool Crosses(Wad w,double prevX,double prevY,double oldX,double oldY) {
        if(w.Age<.2 || w.VY<=0 || w.Y>=Limits(w.X,w.Y,31,30).Bottom-35)return false;
        double a=prevY-oldY-22,b=w.Y-y-22;
        if(a>0 || b<0 || b<=a)return false;
        double t=-a/(b-a);
        double relative=(prevX-oldX)*(1-t)+(w.X-x)*t;
        return relative>=9 && relative<=181;
    }
    void Burst() {
        if(score!=null)scene.Children.Remove(score);
        var text=PanelWindow.T(combo==1?"Поймано!  +1":"КОМБО   ×"+combo,20,true);
        var box=new Border {Child=text,Padding=new Thickness(17,7,17,7),Background=B(combo%2==1?"#FFE59B":"#B2F1DC"),
            CornerRadius=new CornerRadius(19),BorderThickness=new Thickness(2),BorderBrush=B("#493B5A"),
            IsHitTestVisible=false,RenderTransformOrigin=new Point(.5,.5)};
        score=box;
        var zoom=new ScaleTransform();
        box.RenderTransform=zoom;
        Panel.SetZIndex(box,20);scene.Children.Add(box);box.Measure(new Size(Width,Height));
        double center=tossing?this.center:x+95,baseY=y-Zone(x+95,y+78).Top<95?y+177:y-49;
        Place(box,center-box.DesiredSize.Width/2,baseY);
        var pop=new DoubleAnimation(.58,1,App.Duration(340)){EasingFunction=new BackEase {Amplitude=.65,EasingMode=EasingMode.EaseOut}};
        zoom.BeginAnimation(ScaleTransform.ScaleXProperty,pop);zoom.BeginAnimation(ScaleTransform.ScaleYProperty,pop);
        var fade=new DoubleAnimation(1,0,App.Duration(360)){BeginTime=App.Duration(780)};
        fade.Completed+=delegate {scene.Children.Remove(box);if(score==box)score=null;};
        box.BeginAnimation(OpacityProperty,fade);
        box.BeginAnimation(Canvas.TopProperty,new DoubleAnimation(baseY,baseY-31,App.Duration(1100)));
        for(int i=0;i<12;i++) {
            double a=i*Math.PI/6;
            var star=PanelWindow.T(i%3==0?"●":"✦",i%3==0?11:20,true);
            star.Foreground=B(new[]{"#FFBF43","#F584A1","#AC91F8","#53CCA9"}[i%4]);
            star.IsHitTestVisible=false;
            Panel.SetZIndex(star,19);
            scene.Children.Add(star);
            var r=App.Duration(560);
            star.BeginAnimation(Canvas.LeftProperty,new DoubleAnimation(center,center+Math.Cos(a)*115,r));
            star.BeginAnimation(Canvas.TopProperty,new DoubleAnimation(baseY,baseY+Math.Sin(a)*46,r));
            var dissolve=new DoubleAnimation(1,0,r);
            dissolve.Completed+=delegate {scene.Children.Remove(star);};
            star.BeginAnimation(OpacityProperty,dissolve);
        }
    }
    bool CheckCatches() {
        for(int i=1;i<=2;i++) {
            Spill(1);
            var w=papers.First(p=>p.State==Mode.Free);
            w.X=x+95;w.Y=y+21;w.Age=.6;w.VY=330;w.VX=0;
            Step(.008);
            if(w.State!=Mode.Inside || combo!=i)return false;
        }
        double oldY=y;y=Height-156;
        Spill(1);
        var floor=papers.First(p=>p.State==Mode.Free);
        floor.X=x+95;floor.Y=Height-30;
        Scoop(x,y);y=oldY;
        return floor.State==Mode.Inside && combo==2;
    }
}
}
