using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Controls;

namespace StickyKitty {
partial class App {
    readonly HashSet<string> expanded=new HashSet<string>();
    readonly HashSet<string> fixedOpen=new HashSet<string>();
    readonly DispatcherTimer hoverTimer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(700)};
    Note moving,target;
    double grabX,lastX;
    bool arranging;
    public bool IsMoving {get{return moving!=null;}}
    public IEnumerable<string> Groups() {return new[]{""}.Concat(notes.Select(n=>n.Group)).Distinct();}
    public bool Folded(string group) {return !fixedOpen.Contains(group);}
    public void Fold(string group) {
        if(fixedOpen.Remove(group))expanded.Remove(group);
        else {fixedOpen.Add(group);expanded.Add(group);}
        LayoutGroup(group);
    }
    List<Note> Members(Note n) {
        return n.Floating || n.Group==""?new List<Note>{n}:notes.Where(a=>!a.Floating && a.Group==n.Group).OrderBy(a=>a.Order).ToList();
    }
    public void MoveTo(Note n,string group) {
        var member=notes.FirstOrDefault(a=>a!=n && a.Group==group && group!="");
        if(group!=n.Group) {n.Position=member==null?-1:member.Position;if(member!=null)n.DisplayName=member.DisplayName;n.Order=int.MaxValue;}
        n.Group=group;
        n.SaveStyle();
        Layout();
    }
    public void Enter(Note n) {
        if(groupPopup!=null || arranging || moving!=null || hidden || !notes.Contains(n))return;
        if(!n.Floating && n.Group!="" && expanded.Add(n.Group)) LayoutGroup(n.Group);
        n.RaisePaper();n.Open(true);
    }
    public void Leave(Note n) {
        if(n.Floating || groupPopup!=null || moving!=null || !notes.Contains(n) || fixedOpen.Contains(n.Group))return;
        if(n.KeepOpen || (n.Group!="" && notes.Any(a=>!a.Floating && a.Group==n.Group && a.KeepOpen)))return;
        if(n.Group!="" && expanded.Remove(n.Group)) LayoutGroup(n.Group);
        else n.Open(false);
    }
    // Expanding a stack changes its rows, not the anchors of the other notes.
    void LayoutGroup(string name) {
        if(arranging)return;
        var group=notes.Where(n=>!n.Floating && n.Group==name).OrderBy(n=>n.Order).ToList();
        if(group.Count==0)return;
        arranging=true;
        try {ArrangeGroup(group,ScreenFor(group[0].DisplayName).Area);}
        finally {arranging=false;}
    }
    void Layout() {
        if(arranging)return;
        arranging=true;
        try {
            for(int i=0;i<notes.Count;i++) {
                var n=notes[i];
                n.StyleNote();
                if(n.Floating)ArrangePinned(n);
                else if(n.Group=="")n.Number(i+1,0);
            }
            var groups=notes.Where(n=>!n.Floating)
                .GroupBy(n=>n.Group==""?(object)n:n.Group)
                .Select(g=>g.OrderBy(n=>n.Order).ToList());
            foreach(var batch in groups.GroupBy(g=>ScreenFor(g[0].DisplayName))) {
                var area=batch.Key.Area;
                double width=292*Size/100.0,limit=Math.Max(0,area.Width-width);
                var row=batch.ToList();
                double step=Math.Min(width-2,limit/Math.Max(1,row.Count-1));
                double center=(limit-step*(row.Count-1))/2;
                for(int i=0;i<row.Count;i++) {
                    var n=row[i][0];
                    n.Home=n.Position<0?center+step*i:limit*n.Position/100000.0;
                }
                row=row.OrderBy(g=>g[0].Home).ToList();
                double gap=Math.Min(step,width*.52);
                for(int i=1;i<row.Count;i++)row[i][0].Home=Math.Max(row[i][0].Home,row[i-1][0].Home+gap);
                double bound=limit;
                for(int i=row.Count-1;i>=0;i--) {
                    var n=row[i][0];
                    n.Home=Math.Max(0,Math.Min(bound,n.Home));bound=n.Home-gap;
                    n.Home+=area.Left;
                }
                foreach(var group in row)ArrangeGroup(group,area);
            }
        } finally {arranging=false;}
    }
    const int StackLayers=4,AnimatedStackLimit=6;
    void ArrangeGroup(List<Note> group,Rect area) {
        var first=group[0];
        bool stack=group.Count>1,open=stack && expanded.Contains(first.Group);
        double width=first.Width,height=first.Height;
        double right=Math.Max(area.Left,area.Right-width);
        int rows=Math.Max(1,(int)(area.Height/height));
        double[] columns=null;
        if(open) {
            int cols=(group.Count+rows-1)/rows;
            double stride=Math.Min(width-3,(right-area.Left)/Math.Max(1,cols-1));
            double start=Math.Max(area.Left,Math.Min(first.Home,right-(cols-1)*stride));
            columns=Enumerable.Range(0,cols).Select(k=>start+k*stride).OrderBy(v=>Math.Abs(v-first.Home)).ToArray();
        }
        for(int j=group.Count-1;j>=0;j--) {
            var n=group[j];
            n.Home=first.Home;
            n.StackSize=group.Count;
            n.StackLeader=j==0;
            if(n.Group!="")n.Number(0,stack&&!open?group.Count:0);
            // All deeper layers would occupy the same pixels as the fourth.
            int layer=Math.Min(j,StackLayers-1);
            double x=open?columns[j/rows]:Math.Min(right,n.Home+layer*4);
            double y=area.Top+(open?(j%rows)*(height-3):layer*5);
            n.Slot=new Point(Math.Round(x),Math.Round(y));
            bool visible=!hidden && (open || j<StackLayers);
            bool animate=visible && n.IsVisible && group.Count<=AnimatedStackLimit;
            if(!visible && n.IsVisible)n.Hide();
            if(visible)n.DockAt(n.Slot.X,n.Slot.Y,stack && animate,j);
            if(stack)n.Open(open,animate);
            else if(!n.KeepOpen)n.Open(false);
            if(visible && !n.IsVisible)n.Show();
            if(visible && stack && (open || j==0))n.RaisePaper();
        }
    }
    enum StackDrag { None, Bundle, Sort }
    StackDrag stackDrag;
    List<Note> dragList;
    Point[] slots;
    double offsetX,offsetY;
    int insertion;
    public bool ClosedStack(Note n) {
        return !n.Floating && n.StackSize>1 && !expanded.Contains(n.Group);
    }
    public bool OpenStack(Note n) {
        return !n.Floating && n.StackSize>1 && expanded.Contains(n.Group);
    }
    public void PickStack(Note n,Point grab,bool whole) {
        hoverTimer.Stop();
        hoverTimer.Tick-=MergeHeld;hoverTimer.Tick+=MergeHeld;
        dragDisplay=ScreenFor(n.DisplayName);moving=n;target=null;lastX=double.NaN;
        stackDrag=whole?StackDrag.Bundle:StackDrag.Sort;
        dragList=Members(n);
        insertion=dragList.IndexOf(n);
        slots=dragList.Select(a=>a.Slot).ToArray();
        offsetX=grab.X+(whole?n.Left-n.Home:0);offsetY=grab.Y;
        for(int i=(whole?Math.Min(StackLayers,dragList.Count):dragList.Count)-1;i>=0;i--) {
            var item=dragList[i];
            item.StopHover();
            item.DockAt(slots[i].X,slots[i].Y,false,0);
            if(whole)item.RaisePaper();
        }
        if(!whole) {n.RaisePaper();n.Opacity=.83;n.SortHint(insertion+1,dragList.Count);}
    }
    Note TargetAt(double x,double radius) {
        double best=double.MaxValue;
        Note hit=null;
        foreach(var n in notes) {
            if(n==moving || n.Floating || !n.StackLeader || (moving.Group!="" && moving.Group==n.Group))continue;
            double distance=Math.Abs(n.Home+n.Width/2-x);
            if(distance>=best || distance>=n.Width*radius || ScreenFor(n.DisplayName)!=dragDisplay)continue;
            best=distance;hit=n;
        }
        return hit;
    }
    void TrackStackTarget(Point cursor) {
        bool bundle=stackDrag==StackDrag.Bundle;
        Note hit=null;
        if(cursor.Y>=dragDisplay.Area.Top-4 && cursor.Y<=dragDisplay.Area.Top+65) {
            hit=TargetAt(cursor.X,.48);
            if(hit!=null && (hit.Group=="" || (bundle && hit.StackSize<2)))hit=null;
        }
        if(hit==target && (!bundle || hit==null || Math.Abs(cursor.X-lastX)<10))return;
        hoverTimer.Stop();
        if(target!=null)target.ClearDropHint();
        target=hit;lastX=cursor.X;
        if(hit==null) {
            if(!bundle)moving.SortHint(insertion+1,dragList.Count);
            return;
        }
        hit.ShowDropHint(bundle);
        if(bundle)hoverTimer.Start();
        else moving.DestinationHint(hit.Group);
    }
    void JoinGroup(Note source,Note destination,bool bundle) {
        string origin=source.Group;
        var combined=Members(destination);
        if(bundle)combined.AddRange(dragList);
        else combined.Add(source);
        string name=destination.Group;
        double home=destination.Home;
        for(int i=0;i<combined.Count;i++) {
            var item=combined[i];
            item.Group=name;
            item.Order=i;
            PositionAt(item,home,ScreenFor(destination.DisplayName));
        }
        if(notes.Count(a=>a.Group==origin)<2) {
            expanded.Remove(origin);fixedOpen.Remove(origin);
        }
        if(!fixedOpen.Contains(name))expanded.Remove(name);
    }
    public void MoveStack(Point cursor) {
        var n=moving;
        dragDisplay=At(cursor);
        var area=dragDisplay.Area;
        double limit=area.Right-n.Width;
        double left=Math.Max(area.Left,Math.Min(limit,cursor.X-offsetX));
        TrackStackTarget(cursor);
        if(stackDrag==StackDrag.Bundle) {
            // PickStack has already stopped all window animations.
            for(int i=0;i<Math.Min(StackLayers,dragList.Count);i++) {
                var layer=dragList[i];
                layer.Left=Math.Min(limit,left+i*4);
                if(layer.Top!=area.Top+i*5)layer.Top=area.Top+i*5;
            }
            return;
        }
        n.Left=left;n.Top=Math.Max(area.Top,Math.Min(area.Bottom-50,cursor.Y-offsetY));
        if(target!=null)return;
        int next=-1;
        double best=double.MaxValue;
        for(int i=0;i<slots.Length;i++) {
            var delta=cursor-slots[i];
            if(delta.X< -4 || delta.X>n.Width+4 || delta.Y< -4 || delta.Y>n.Height+4)continue;
            double d=(delta-new Vector(n.Width/2,n.Height/2)).LengthSquared;
            if(d<best) {best=d;next=i;}
        }
        if(next<0 && cursor.Y>area.Top+65)next=insertion<0?dragList.IndexOf(n):insertion;
        if(next==insertion)return;
        insertion=next;
        var order=dragList.ToList();
        order.Remove(n);
        order.Insert(next<0?dragList.IndexOf(n):next,n);
        for(int i=0;i<order.Count;i++)if(order[i]!=n)order[i].DockAt(slots[i].X,slots[i].Y,order.Count<=AnimatedStackLimit,0);
        n.SortHint(next+1,dragList.Count);
    }
    void FinishStack(Note n,bool cancel,Note destination,bool merge) {
        var kind=stackDrag;
        stackDrag=StackDrag.None;
        if(cancel)return;
        if(destination!=null && notes.Contains(destination) && destination.Group!="" && destination.Group!=n.Group &&
            (kind==StackDrag.Sort || merge)) {
            JoinGroup(n,destination,kind==StackDrag.Bundle);
            return;
        }
        if(kind==StackDrag.Bundle) {
            double dest=dragList[0].Left;
            var other=notes.Where(a=>!a.Floating && ScreenFor(a.DisplayName)==dragDisplay && a.Group!=n.Group && Math.Abs(a.Home-dest)<n.Width*.36)
                .OrderBy(a=>Math.Abs(a.Home-dest)).FirstOrDefault();
            if(other!=null && Math.Abs(dest-n.Home)>Math.Abs(dest-other.Home)) {
                dest=other.Home;
                foreach(var a in Members(other))PositionAt(a,n.Home,ScreenFor(n.DisplayName));
            }
            foreach(var item in dragList)PositionAt(item,dest,dragDisplay);
        } else if(insertion<0) {
            n.Group="";n.Order=int.MaxValue;PositionAt(n,n.Left,dragDisplay);
        } else {
            dragList.Remove(n);dragList.Insert(insertion,n);
            for(int i=0;i<dragList.Count;i++) {
                dragList[i].Order=i;PositionAt(dragList[i],n.Home);
            }
        }
    }
    public void BeginMove(Note n,double offset) {
        moving=n;grabX=offset;target=null;lastX=double.NaN;
        hoverTimer.Tick-=MergeHeld;hoverTimer.Tick+=MergeHeld;
        dragDisplay=ScreenFor(n.DisplayName);n.DockAt(n.Left,dragDisplay.Area.Top,false,0);n.Open(true);n.RaisePaper();n.Opacity=.88;
    }
    public void Track(double cursor,double y=0) {
        if(moving==null)return;
        var n=moving;
        dragDisplay=At(new Point(cursor,y));
        var area=dragDisplay.Area;
        n.Top=area.Top;
        n.Left=Math.Max(area.Left,Math.Min(area.Right-n.Width,cursor-grabX));
        var find=TargetAt(cursor,.46);
        if(find==target && !double.IsNaN(lastX) && (find==null || Math.Abs(cursor-lastX)<9))return;
        lastX=cursor;
        hoverTimer.Stop();
        target=find;
        n.MoveHint(target!=null);
        if(target!=null)hoverTimer.Start();
    }
    void MergeHeld(object sender,EventArgs e) {EndMove(false,true);}
    void PositionAt(Note n,double left,Display display=null) {
        display=display??ScreenFor(n.DisplayName);
        n.DisplayName=display.Name;
        left-=display.Area.Left;
        double range=Math.Max(1,display.Area.Width-n.Width);
        n.Position=(int)Math.Round(100000*Math.Min(1,Math.Max(0,left/range)));
        n.SaveStyle();
    }
    public void EndMove(bool cancel,bool merge=false) {
        hoverTimer.Stop();
        if(moving==null)return;
        var n=moving;var other=target;moving=target=null;
        if(other!=null)other.ClearDropHint();
        n.Opacity=1;
        if(n.IsMouseCaptured)n.ReleaseMouseCapture();
        n.StopMove();
        try {
            if(stackDrag!=StackDrag.None)FinishStack(n,cancel,other,merge);
            else if(!cancel && notes.Contains(n)) {
                if(other!=null && notes.Contains(other) && merge) {
                    string group=other.Group;
                    if(group=="") {
                        int i=1;while(Groups().Contains("Группа "+i))i++;
                        group="Группа "+i;other.Group=group;
                    }
                    n.Group=group;n.Order=int.MaxValue;
                    foreach(var a in Members(other))PositionAt(a,other.Home,dragDisplay);
                    expanded.Remove(group);fixedOpen.Remove(group);
                    foreach(var a in Members(n))a.Open(false);
                } else {
                    if(Members(n).Count>1)n.Group="";
                    if(other!=null && notes.Contains(other)) {
                        foreach(var a in Members(other))PositionAt(a,n.Home,ScreenFor(n.DisplayName));
                        PositionAt(n,other.Home,dragDisplay);
                    } else PositionAt(n,n.Left,dragDisplay);
                }
            }
        } catch(Exception ex) {Pop.Alert(ex.Message);}
        dragList=null;slots=null;
        Layout();
        foreach(var item in notes)item.Recheck();
    }
}
partial class Note {
    public bool StackLeader;
    public int StackSize;
    public int Position=-1,Order=int.MaxValue;
    public Point Slot;
    readonly DispatcherTimer hoverOpen=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(240)};
    public void StopHover() {hoverOpen.Stop();delay.Stop();}
    Border dropHint;
    public void ClearDropHint() {
        if(dropHint!=null) {
            ((Grid)Content).Children.Remove(dropHint);
            dropHint=null;
        }
    }
    public void ShowDropHint(bool bundle) {
        ClearDropHint();
        var text=PanelWindow.T((bundle?"Объединить с «":"Перенести в «")+Group+"»",13,true);
        text.TextAlignment=TextAlignment.Center;
        text.TextWrapping=TextWrapping.NoWrap;
        text.TextTrimming=TextTrimming.CharacterEllipsis;
        var panel=new StackPanel();panel.Children.Add(text);
        if(bundle) {
            var line=new Border {Height=4,Background=Ink("#337A67"),Margin=new Thickness(0,6,0,0)};
            var scale=new ScaleTransform(0,1);line.RenderTransform=scale;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(700)));
            panel.Children.Add(line);
        }
        dropHint=new Border {Background=Ink("#C2F1D8"),BorderBrush=Ink("#47876D"),BorderThickness=new Thickness(1),
            Padding=new Thickness(10,7,10,7),CornerRadius=new CornerRadius(12),Child=panel,
            VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(8,5,8,0),IsHitTestVisible=false};
        ((Grid)Content).Children.Add(dropHint);
        RaisePaper();
    }
    public void DestinationHint(string name) {
        MoveHint(false);
        var label=PanelWindow.T("Отпустите для переноса в «"+name+"»",13,true);
        label.TextAlignment=TextAlignment.Center;
        moveTip.Child=label;moveTip.Background=Ink("#C2F1D8");
    }
    public void SortHint(int number,int total) {
        MoveHint(false);
        var label=PanelWindow.T(number==0?"Вынести из группы":"Место "+number+" из "+total,13,true);
        label.TextAlignment=TextAlignment.Center;moveTip.Child=label;
        moveTip.Background=Ink(number==0?"#FFE3B4":"#C7F2DC");
    }
    public double Home;
    public bool KeepOpen {get{return IsMouseOver || pinned || dragging || IsMouseCaptured || (IsActive && Editor.IsKeyboardFocusWithin);}}
    bool sliding;
    Border moveTip;
    public void MoveHint(bool merge) {
        if(moveTip==null) {
            moveTip=new Border {CornerRadius=new CornerRadius(10),Padding=new Thickness(8,7,8,7),
                Margin=new Thickness(9,0,9,19),VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false};
            ((Grid)Content).Children.Add(moveTip);
        }
        moveTip.Visibility=sliding?Visibility.Visible:Visibility.Hidden;
        moveTip.Background=Ink(merge?"#C2F1D8":"#FFF9E8");
        var label=PanelWindow.T(merge?"Удерживайте для объединения":"Перемещение вдоль края",13,true);
        label.TextAlignment=TextAlignment.Center;
        var hint=new StackPanel();hint.Children.Add(label);
        if(merge) {
            var fill=new Border {Height=3,Background=Ink("#417458"),Margin=new Thickness(0,5,0,0),RenderTransformOrigin=new Point(0,.5)};
            var grow=new ScaleTransform(0,1);fill.RenderTransform=grow;
            grow.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(700)));
            hint.Children.Add(fill);
        }
        moveTip.Child=hint;
    }
    public void StopMove(){sliding=false;if(moveTip!=null)moveTip.Visibility=Visibility.Hidden;}
    public void Recheck(){if(IsVisible && opened){delay.Stop();delay.Start();}}
    public void DockAt(double x,double y,bool animate,int index) {
        double oldX=Left,oldY=Top;
        if(oldX==x && oldY==y && !HasAnimatedProperties)return;
        BeginAnimation(LeftProperty,null);BeginAnimation(TopProperty,null);
        Left=x;Top=y;
        if(!animate || double.IsNaN(oldX) || double.IsNaN(oldY))return;
        var ease=new CubicEase {EasingMode=EasingMode.EaseOut};
        var duration=App.Duration(180+Math.Min(5,index)*15);
        if(Math.Abs(oldX-x)>1)BeginAnimation(LeftProperty,new DoubleAnimation(oldX,x,duration){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
        if(Math.Abs(oldY-y)>1)BeginAnimation(TopProperty,new DoubleAnimation(oldY,y,duration){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
    }
}
}

