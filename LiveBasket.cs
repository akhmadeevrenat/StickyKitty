using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
namespace StickyKitty {
partial class BasketGame {
    Rect[] zones;
    Rect SetupWorld(Rect initial,Rect[] screens) {
        var regions=screens==null || screens.Length==0?new[]{initial}:screens;
        var world=regions.Aggregate((a,b)=>Rect.Union(a,b));
        Width=world.Width;Height=world.Height;Left=world.Left;Top=world.Top;
        zones=regions.Select(r=>new Rect(r.X-world.X,r.Y-world.Y,r.Width,r.Height)).ToArray();
        return new Rect(initial.X-world.X,initial.Y-world.Y,initial.Width,initial.Height);
    }
    static double Fit(double p,double low,double high) {return Math.Max(low,Math.Min(high,p));}
    Rect Zone(double px,double py) {
        double best=double.MaxValue;Rect answer=zones[0];
        foreach(var r in zones) {
            if(r.Contains(px,py))return r;
            double dx=px-Fit(px,r.Left,r.Right),dy=py-Fit(py,r.Top,r.Bottom);
            double distance=dx*dx+dy*dy;
            if(distance<best) {best=distance;answer=r;}
        }
        return answer;
    }
    // Let objects straddle a shared edge while keeping the exterior edges solid.
    Rect Limits(double px,double py,double rx,double ry) {
        var r=Zone(px,py);
        if(zones.Length==1)return r;
        double l=r.Left,t=r.Top,b=r.Bottom,h=r.Right;
        foreach(var z in zones) {
            if(z==r)continue;
            if(py>=z.Top+ry && py<=z.Bottom-ry) {
                if(Math.Abs(z.Left-r.Right)<1)h=z.Right;
                if(Math.Abs(r.Left-z.Right)<1)l=z.Left;
            }
            if(px>=z.Left+rx && px<=z.Right-rx) {
                if(Math.Abs(z.Top-r.Bottom)<1)b=z.Bottom;
                if(Math.Abs(r.Top-z.Bottom)<1)t=z.Top;
            }
        }
        return new Rect(new Point(l,t),new Point(h,b));
    }
    void AddFile(string file) {
        int i=papers.Count,serial=i;
        if(File.Exists(file+".style"))int.TryParse(File.ReadLines(file+".style").FirstOrDefault(),out serial);
        MakePaper(i,Math.Max(0,serial),file);
    }
    string[] queuedItems;
    public void SyncTrash(string[] files) {
        if(tossing && (charging || flying)) {queuedItems=files;return;}
        queuedItems=null;
        if(files.Length==0 && papers.Any(w=>w.File==null))return;
        foreach(var w in papers.Where(p=>p.File==null || !files.Contains(p.File)).ToArray()) {
            if(w==held)FinishDrag(press,true);
            if(w==reading)ClearPage();
            contents.Children.Remove(w.View);scene.Children.Remove(w.View);papers.Remove(w);
        }
        foreach(var file in files)if(!papers.Any(p=>p.File==file))AddFile(file);
        awakeUntil=clock.Elapsed.TotalSeconds+3;
        if(tossing) {
            if(papers.Count==0)for(int i=0;i<5;i++)MakePaper(i,i,null);
            foreach(var w in papers){w.View.Visibility=Visibility.Hidden;w.View.IsHitTestVisible=false;}
            Ready();
        } else {
            tip.Visibility=Visibility.Hidden;
            RenderScene();
        }
    }
    public bool MatchesTrash(string[] files) {
        return count.Text==files.Length+" / "+files.Length && papers.Count==files.Length
            && files.All(f=>papers.Any(p=>p.File==f));
    }
    public bool CheckLive(string[] files) {
        SyncTrash(files.Take(2).ToArray());
        bool ok=papers.Count==2 && count.Text=="2 / 2";
        Spill(1);
        var first=papers.First(w=>w.State==Mode.Free);
        SyncTrash(files.Take(4).ToArray());
        ok &= papers.Contains(first) && count.Text=="3 / 4";
        SyncTrash(files.Skip(2).ToArray());
        ok &= !papers.Contains(first) && papers.Count==files.Length-2;
        foreach(var area in zones) {
            double nx=area.Left+(area.Width-190)/2,ny=area.Top+area.Height/2-78;
            MoveBasket(nx,ny,clock.Elapsed.TotalSeconds);
            ok &= Math.Abs(x-nx)<1 && Math.Abs(y-ny)<1;
        }
        SyncTrash(new string[0]);
        return ok && count.Text=="0 / 0" && papers.Count==0;
    }
}
}
