using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.5.0.0")]
[assembly: System.Reflection.AssemblyTitle("Sticky Kitty")]
[assembly: System.Reflection.AssemblyProduct("Sticky Kitty")]
[assembly: System.Reflection.AssemblyDescription("Sticky Kitty — цветные заметки и котик на рабочем столе Windows")]

namespace StickyKitty {
partial class App : Application {
    readonly List<Note> notes = new List<Note>();
    Forms.NotifyIcon tray;
    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StickyTop");
    bool hidden;
    
    [STAThread]
    static int Main(string[] args) {
        if(args.Contains("--probe-release"))return Probe();
        bool updated=args.Length==2 && args[0]=="--updated";
        bool test = args.Contains("--test");
        bool first;
        using(var mutex = new System.Threading.Mutex(true,test ? null : "Local\\StickyTop.Renat.v1",out first)) {
            if(!first) {
                if(!updated)return 0;
                try {if(!mutex.WaitOne(15000))return 1;}catch(System.Threading.AbandonedMutexException){}
            }
            if(updated)CleanupUpdate(args[1]);
            var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            try {
                if(test) app.dir = Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
                app.Testing=test;
                app.Start(test);
                return app.Run();
            } catch(Exception e) {
                if(test) File.WriteAllText("test-error.log",e.ToString());
                else Pop.Alert(e.Message,"Sticky Kitty");
                return 1;
            } finally { if(app.tray!=null) app.tray.Dispose();if(app.petIcon!=null)app.petIcon.Dispose(); }
        }
    }
    internal static void WaitForLayout(int ms) {
        var frame=new DispatcherFrame();
        var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(ms)};
        timer.Tick+=delegate {timer.Stop();frame.Continue=false;};
        timer.Start();Dispatcher.PushFrame(frame);
    }
    void Start(bool test) {
        Directory.CreateDirectory(dir);
        bool firstUse=!Directory.Exists(Bin);
        LoadPreferences();LoadPet();
        foreach(string path in Directory.GetFiles(dir,"*.txt").OrderBy(x=>x))
            notes.Add(new Note(this,path,notes.Count==0?0:notes.Max(x=>x.Serial)+1));
        if(firstUse && notes.Count==0) for(int i=0;i<3;i++) Create();
        Layout();
        if(test) {
            var n=notes[0];
            n.Open(true);
            n.Editor.Text="Проверка\r\nTest ✓";
            var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(850)};
            timer.Tick+=delegate {
                timer.Stop();
                bool ok=File.ReadAllText(n.FileName)==n.Editor.Text && n.Editor.IsVisible && n.Slide.Y==0 && notes.Count==3;
                var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(292,268,96,96,PixelFormats.Pbgra32);
                bitmap.Render((Visual)n.Content);
                var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
                png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                using(var output=File.Create("sample.png")) png.Save(output);
                ok &= notes.Select(x=>x.Tint).Distinct().Count()==3;
                ok &= TestDesktop();
                MoveTo(n,"Тест"); MoveTo(notes[1],"Тест");
                Fold("Тест");
                ok &= expanded.Contains("Тест") && File.ReadAllLines(n.Meta)[2]=="Тест";
                Fold("Тест");
                ok &= !expanded.Contains("Тест") && notes[0].Home==notes[1].Home;
                MoveTo(notes[1],"");MoveTo(n,"");
                while(notes.Count<Math.Ceiling(SystemParameters.PrimaryScreenWidth/270)+2) Create();
                Layout();
                ok &= notes.All(x=>x.IsVisible) && notes[3].Left-notes[2].Left<268;
                var second=notes[1];
                double old=n.Home;
                BeginMove(n,n.Width/2);Track(second.Home+second.Width/2);EndMove(false);
                ok &= n.Home>old && second.Home<n.Home && File.ReadAllLines(n.Meta).Length==7;
                var probe=new Note(this,n.FileName,0);
                ok &= probe.Position==n.Position && probe.Position>=0;
                probe.DisposeNote();
                BeginMove(n,n.Width/2);Track(second.Home+second.Width/2);
                WaitForLayout(820);
                ok &= n.Group!="" && n.Group==second.Group && n.Home==second.Home;
                Enter(n);fixedOpen.Add(n.Group);WaitForLayout(460);
                ok &= expanded.Contains(n.Group) && n.Slide.Y==0 && second.Slide.Y==0 &&
                    (Math.Abs(n.Top-second.Top)>200 || Math.Abs(n.Left-second.Left)>200);
                PickStack(n,new Point(25,18),false);
                MoveStack(new Point(second.Slot.X+60,second.Slot.Y+45));EndMove(false);
                ok &= Members(n)[0]==second && n.Order==1 && second.Order==0;
                var orderCheck=new Note(this,n.FileName,0);
                ok &= orderCheck.Order==1;
                orderCheck.DisposeNote();
                Fold(n.Group);WaitForLayout(450);
                ok &= Math.Abs(n.Top-second.Top)<=16 && n.Slide.Y< -220 && second.Slide.Y< -220;
                double before=second.Home;
                PickStack(second,new Point(25,18),true);
                MoveStack(new Point(SystemParameters.PrimaryScreenWidth-5,14));EndMove(false);
                ok &= n.Home==second.Home && n.Position==second.Position && second.Home>before && n.Group==second.Group;
                ok &= CheckTransfers(n,second);
                ok &= CheckGroupMenu();
                ok &= CheckNoteMenu();
                n.Open(false);
                var ghost=new LoosePaper(n.Editor.Text,n.Tint);
                ok &= TestFeatures();
                ghost.Finish(true,new Point(),delegate { Shutdown(ok?0:2); });
                foreach(var item in notes) { File.Delete(item.FileName); File.Delete(item.Meta); }
                foreach(var path in Directory.GetFiles(Bin)) File.Delete(path);
                Directory.Delete(Bin);
                File.Delete(SettingsPath);
                Directory.Delete(dir);
            };
            timer.Start();
            return;
        }
        tray=new Forms.NotifyIcon { Icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location),
            Text="Sticky Kitty — заметки",Visible=true };
        tray.MouseUp+=TrayClick;
        Hotkeys();
        if(AutoUpdates)Dispatcher.BeginInvoke(new Action(delegate {CheckUpdates(false);}));
        ApplyPet(Pet,false);
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=delegate { Dispatcher.BeginInvoke(new Action(RefreshScreens)); };
        SessionEnding+=delegate { foreach(var n in notes) n.Save(); };
    }
    void Toggle() { if(notes.Count==0) {Panel(true);return;} hidden=!hidden; Layout(); }
    void Create() {
        string path;
        do { path=Path.Combine(dir,DateTime.UtcNow.Ticks+".txt"); } while(notes.Any(n=>n.FileName==path));
        File.WriteAllText(path,"");
        notes.Add(new Note(this,path,notes.Count==0?0:notes.Max(x=>x.Serial)+1));
    }
    public void Add() {
        var display=UnderMouse();
        if(notes.Count(x=>!x.Floating && x.Group=="" && ScreenFor(x.DisplayName)==display)*105+292*Size/100.0>display.Area.Width) {
            Pop.Alert("На верхней кромке нет места для ещё одной заметки.","Sticky Kitty"); return;
        }
        try { Create(); } catch(Exception e) { Pop.Alert(e.Message,"Sticky Kitty"); return; }
        notes.Last().DisplayName=display.Name;notes.Last().SaveStyle();
        hidden=false;
        Layout();
        notes.Last().Edit();
    }
    public void Remove(Note n,bool torn=false) {
        if(!torn && n.Editor.Text.Length>0 && Pop.Ask("В корзину?","Заметку можно будет вернуть из корзины.","Удалить")==null) return;
        if(!torn) { n.CrushHere(this); return; }
        try {Archive(n);} catch(Exception ex) {Pop.Alert(ex.Message);}
        RefreshBin();
        Layout();
    }
}

partial class Note : Window {
    public readonly string FileName;
    public readonly TextBox Editor;
    public readonly TranslateTransform Slide=new TranslateTransform(0,-226);
    readonly TextBlock preview,number,placeholder;
    readonly DispatcherTimer delay=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(390)};
    readonly DispatcherTimer write=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(300)};
    bool pinned,dirty,opened,closing,saving;
    static Brush Ink(string hex) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); }
    static TextBlock Label(string text,double size) {
        return new TextBlock {Text=text,FontSize=size,Foreground=Ink("#604A18"),VerticalAlignment=VerticalAlignment.Center};
    }
    static FrameworkElement Symbol(string key) {
        string path;
        switch(key) {
            case "\uE710": path="M8 1 V15 M1 8 H15"; break;
            case "\uE8B7": path="M1 13 V3 Q1 2 2 2 H6 L8 4 H14 Q15 4 15 5 V13 Q15 14 14 14 H2 Q1 14 1 13 Z M1 6 H15"; break;
            case "\uE74D": path="M1 4 H15 M6 4 V2 H10 V4 M3 4 L4 14 Q4 15 5 15 H11 Q12 15 12 14 L13 4 M6.5 7 V12 M9.5 7 V12"; break;
            case "\uE77A": path="M1 8 L6 13 15 3"; break;
            default: path="M7 1 L15 9 M8 2 L4 7 1 8 8 15 9 12 14 8 M4.5 11.5 L1 15"; break;
        }
        var icon=new System.Windows.Shapes.Path {Data=Geometry.Parse(path),Width=16,Height=16,StrokeThickness=1.45,
            StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        icon.SetBinding(System.Windows.Shapes.Shape.StrokeProperty,new System.Windows.Data.Binding("Foreground"){
            RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor,typeof(Button),1)});
        return icon;
    }
    static Button Tool(string glyph,string tip) {
        var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(14));
        border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        var content=new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        border.AppendChild(content);
        var template=new ControlTemplate(typeof(Button)){VisualTree=border};
        var state=new Trigger { Property=UIElement.IsMouseOverProperty,Value=true };
        state.Setters.Add(new Setter(Control.BackgroundProperty,Ink("#CCFFFFFF")));
        template.Triggers.Add(state);
        var down=new Trigger {Property=Button.IsPressedProperty,Value=true};
        down.Setters.Add(new Setter(Control.BackgroundProperty,Ink("#40000000")));
        template.Triggers.Add(down);
        return new Button {Content=Symbol(glyph),ToolTip=tip,Template=template,FontFamily=new FontFamily("Segoe MDL2 Assets"),
            Margin=new Thickness(2,0,2,0),Background=Brushes.Transparent,FontSize=14,Foreground=Ink("#40364A"),Width=28,Height=28,Cursor=Cursors.Hand,Focusable=false};
    }
    public Note(App app,string path,int index) {
        SetResourceReference(IconProperty,"PetIcon");FileName=path;
        ReadStyle(index);
        WindowStyle=WindowStyle.None;
        AllowsTransparency=true;
        Background=Brushes.Transparent;
        ResizeMode=ResizeMode.NoResize;
        ShowInTaskbar=false;
        ShowActivated=false;
        Topmost=true;
        Height=268;
        FontFamily=new FontFamily("Segoe UI");
        Title="Sticky Kitty";
        var root=new Grid {ClipToBounds=true};
        Content=root;
        var paper=new Grid {Margin=new Thickness(10,0,10,14)};
        Decorate(paper);
        root.Children.Add(paper);
        var head=new DockPanel {Height=44,VerticalAlignment=VerticalAlignment.Top,Background=Brushes.Transparent};
        paper.Children.Add(head);
        var actions=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,6,0)};
        DockPanel.SetDock(actions,Dock.Right);
        var island=new Border {Child=actions,CornerRadius=new CornerRadius(16),Background=Ink("#63FFFFFF"),Height=32,Margin=new Thickness(0,0,8,0)};
        actions.Margin=new Thickness(2,0,2,0);
        DockPanel.SetDock(island,Dock.Right);
        head.Children.Add(island);
        number=Label("",12);
        number.Margin=new Thickness(13,0,0,0);
        number.FontWeight=FontWeights.SemiBold;
        number.TextTrimming=TextTrimming.CharacterEllipsis;
        head.Children.Add(number);
        var plus=Tool("\uE710","Добавить заметку");
        var pin=Tool("\uE718","Оставить открытой");
        var trash=Tool("\uE74D","Удалить заметку");
        trash.Foreground=Ink("#A2464E");
        var folder=Tool("\uE8B7","Группы заметок");
        folder.Click+=delegate {ChooseGroup(app,folder);};
        actions.Children.Add(plus); actions.Children.Add(folder); actions.Children.Add(pin); actions.Children.Add(trash);
        plus.Click+=delegate { app.Add(); };
        trash.Click+=delegate { app.Remove(this); };
        pinButton=pin;SetGrip(root);
        Action toggle=delegate {
            SetPinned(app,!pinned);
        };
        pin.Click+=delegate { toggle(); };
        Editor=new TextBox {Text=File.ReadAllText(path),Margin=new Thickness(12,50,10,18),Padding=new Thickness(0),
            BorderThickness=new Thickness(0),Background=Brushes.Transparent,Foreground=Ink("#392F16"),
            FontSize=16,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        paper.Children.Add(Editor);
        placeholder=Label("Напишите заметку…",16);
        placeholder.Margin=new Thickness(14,50,0,0);
        placeholder.VerticalAlignment=VerticalAlignment.Top;
        placeholder.Opacity=.62;
        placeholder.IsHitTestVisible=false;
        paper.Children.Add(placeholder);
        preview=Label("",13);
        preview.Margin=new Thickness(23,0,23,4);
        preview.Height=24;
        Editor.Opacity=0;
        placeholder.Opacity=0;
        preview.VerticalAlignment=VerticalAlignment.Bottom;
        preview.TextTrimming=TextTrimming.CharacterEllipsis;
        preview.FontWeight=FontWeights.Medium;
        paper.Children.Add(preview);
        Editor.TextChanged+=delegate { Refresh(); dirty=true; write.Stop(); write.Start(); };
        write.Tick+=delegate { Save(); };
        hoverOpen.Tick+=delegate {
            hoverOpen.Stop();
            if(IsMouseOver && !IsMouseCaptured && !app.IsMoving)app.Enter(this);
        };
        MouseEnter+=delegate {
            delay.Stop();
            if(app.IsMoving)return;
            if(app.ClosedStack(this))hoverOpen.Start();else app.Enter(this);
        };
        MouseLeave+=delegate {hoverOpen.Stop();delay.Start();};
        Deactivated+=delegate { Save(); delay.Start(); };
        delay.Tick+=delegate {
            delay.Stop();
            app.Leave(this);
        };
        PreviewMouseRightButtonUp+=delegate(object sender,MouseButtonEventArgs e) {
            e.Handled=true;
            if(app.ClosedStack(this) || (Group!="" && head.IsMouseOver))app.ShowGroupMenu(this);
            else app.ShowNoteMenu(this,toggle,Editor.IsMouseOver && opened);
        };
        PreviewMouseRightButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
            StopHover();e.Handled=true;
        };
        EnableDrag(app,paper,head);
        PreviewKeyDown+=delegate(object s,KeyEventArgs e) {
            if(e.Key==Key.Escape && freeDrag) {FinishFree(app,true);e.Handled=true;return;}
            if(e.Key==Key.Escape && sliding) {app.EndMove(true);e.Handled=true;return;}
            if(e.Key==Key.Escape) { if(pinned) toggle(); Keyboard.ClearFocus(); Open(false); e.Handled=true; }

        };
        Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e) {
            if(!closing) { e.Cancel=true; Save(); Open(false); }
        };
    }
        public void CrushHere(App app) {
        if(dragging) return;
        dragging=true;
        var ghost=new LoosePaper(Editor.Text,Tint);
        ghost.Left=Left+Width/2-155;
        ghost.Top=Top;
        Opacity=0;
        ghost.Finish(true,new Point(),delegate {
            dragging=false; Opacity=1; app.Remove(this,true);
        });
    }
    Border line;
    public bool Busy {get{return dragging || sliding || freeDrag;}}
    bool dragging;
    void EnableDrag(App app,Grid paper,DockPanel head) {
        Point? start=null;
        bool bundle=false,sort=false;
        var grip=new Border {Height=19,VerticalAlignment=VerticalAlignment.Bottom,Background=Brushes.Transparent,Cursor=Cursors.SizeAll};
        line=new Border {Height=3,Width=36,Background=Ink("#50805B00"),CornerRadius=new CornerRadius(2)};
        line.Visibility=Visibility.Hidden;
        grip.Child=line;
        paper.Children.Add(grip);
        head.Cursor=Cursors.SizeAll;
        grip.ToolTip="Потяните вниз, чтобы оторвать заметку.";
        head.MouseEnter+=delegate {
            head.ToolTip=pinned?"Переместить закреплённую заметку":app.OpenStack(this)
                ?"Тяните на другой листок для сортировки или на стопку для переноса. За нижний край можно оторвать заметку."
                :"Вбок — переместить, вниз — оторвать. Подержите над другой заметкой для объединения.";
        };
        PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
            if(dragging || (!app.ClosedStack(this) && head.IsMouseOver && e.GetPosition(head).X>head.ActualWidth-142 && Slide.Y>-1)) return;
            if(pinned && (head.IsMouseOver || resizeGrip.IsMouseOver)) {StartFree(e.GetPosition(this));e.Handled=true;return;}
            bundle=app.ClosedStack(this);
            sort=app.OpenStack(this) && head.IsMouseOver;
            if(bundle || head.IsMouseOver || grip.IsMouseOver || Slide.Y< -1 || preview.IsMouseOver) {
                StopHover();
                start=e.GetPosition(this);
                CaptureMouse();
                e.Handled=true;
            }
        };
        LostMouseCapture+=delegate {if(freeDrag)FinishFree(app,true);start=null;if(sliding)app.EndMove(true);};
        PreviewMouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e) {
            if(freeDrag) {FinishFree(app,false);e.Handled=true;return;}
            if(sliding) {app.EndMove(false);e.Handled=true;return;}
            if(start==null) return;
            start=null; ReleaseMouseCapture(); if(bundle)app.Enter(this);else Edit(); e.Handled=true;
        };
        PreviewMouseMove+=delegate(object sender,MouseEventArgs e) {
            if(freeDrag) {var p=e.GetPosition(this);FreeMotion(app,new Point(Left+p.X,Top+p.Y));e.Handled=true;return;}
            if(!start.HasValue || e.LeftButton!=MouseButtonState.Pressed)return;
            var pos=e.GetPosition(this);
            double dx=pos.X-start.Value.X,dy=pos.Y-start.Value.Y;
            double cursor=Left+pos.X;
            if(pinned && dy<38)return;
            if(bundle || sort) {
                var screenPoint=new Point(cursor,Top+pos.Y);
                if(!sliding && (Math.Abs(dx)>7 || Math.Abs(dy)>7)) {
                    sliding=true;Activate();app.PickStack(this,start.Value,bundle);
                }
                if(sliding)app.MoveStack(screenPoint);
                e.Handled=true;return;
            }
            if(!pinned && !sliding && ((Math.Abs(dx)>10 && Math.Abs(dx)>Math.Abs(dy)) ||
                (app.Monitor=="*" && (dy< -18 || (Math.Abs(dy)>10 && Keyboard.Modifiers==ModifierKeys.Shift))))) {
                sliding=true;delay.Stop();Activate();app.BeginMove(this,start.Value.X);
            }
            if(sliding) {app.Track(cursor,Top+pos.Y);e.Handled=true;return;}
            if(dy<38)return;
            start=null; ReleaseMouseCapture();
            if(!Save()) return;
            dragging=true;
            delay.Stop();
            var ghost=new LoosePaper(Editor.Text,Tint);
            bool released=false,cancel=false;
            QueryContinueDragEventHandler query=delegate(object src,QueryContinueDragEventArgs args) {
                cancel |= args.EscapePressed || (args.KeyStates & DragDropKeyStates.RightMouseButton)!=0;
                released |= (args.KeyStates & DragDropKeyStates.LeftMouseButton)==0;
                if(cancel) { args.Action=DragAction.Cancel; args.Handled=true; }
            };
            GiveFeedbackEventHandler feedback=delegate(object src,GiveFeedbackEventArgs args) {
                ghost.Follow((args.Effects & DragDropEffects.Copy)!=0);
            };
            QueryContinueDrag+=query; GiveFeedback+=feedback;
            Opacity=0;
            var result=DragDropEffects.None;
            try {
                var data=new DataObject();
                data.SetData(DataFormats.UnicodeText,Editor.Text,true);
                result=DragDrop.DoDragDrop(this,data,DragDropEffects.Copy);
            } catch(System.Runtime.InteropServices.COMException) { cancel=true; }
            finally { QueryContinueDrag-=query; GiveFeedback-=feedback; }
            bool remove=released && !cancel && result==DragDropEffects.None;
            Open(pinned);
            ghost.Finish(remove,new Point(Left+Width/2,Top+13),delegate {
                dragging=false;
                Opacity=1;
                if(remove) app.Remove(this,true);
                else if(IsMouseOver) Open(true);
            });
        };
    }
    int stackCount;
    public void Number(int i,int count) {
        string title=Group==""?"№ "+i.ToString("00"):Group+(count>0?"  ×"+count:"");
        if(stackCount==count && number.Text==title)return;
        stackCount=count;
        preview.ToolTip=count>1?"Тяните вбок для перемещения. Подержите над другой стопкой, чтобы объединить.":null;
        preview.Cursor=count>1?Cursors.SizeWE:Cursors.Hand;
        number.Text=title;
        Refresh();
    }
    void Refresh() {
        string text=Editor.Text;
        int start=0;
        while(start<text.Length && char.IsWhiteSpace(text[start]))start++;
        int end=start;
        while(end<text.Length && text[end]!='\r' && text[end]!='\n')end++;
        string line=text.Substring(start,end-start);
        preview.Text=stackCount>0?"▤  "+Group+"   ×"+stackCount:Group!=""?Group+"  ·  "+(line.Length==0?"Заметка":line):line.Length==0?"Заметка "+number.Text:line;
        placeholder.Visibility=text.Length==0?Visibility.Visible:Visibility.Hidden;
    }
    public void Open(bool show,bool animate=true) {
        if(opened==show) return;
        opened=show;
        kitten.Visibility=show?Visibility.Visible:Visibility.Hidden;
        line.Visibility=show?Visibility.Visible:Visibility.Hidden;
        Editor.Opacity=show?1:0;
        placeholder.Opacity=show ? .62 : 0;
        preview.IsHitTestVisible=!show;
        if(!animate) {
            Slide.BeginAnimation(TranslateTransform.YProperty,null);
            preview.BeginAnimation(OpacityProperty,null);
            Slide.Y=show?0:-226;
            preview.Opacity=show?0:1;
            return;
        }
        var anim=new DoubleAnimation(show?0:-226,App.Duration(show?260:215));
        anim.EasingFunction=new CubicEase {EasingMode=EasingMode.EaseOut};
        Slide.BeginAnimation(TranslateTransform.YProperty,anim);
        preview.BeginAnimation(OpacityProperty,new DoubleAnimation(show?0:1,App.Duration(130)));
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    public void RaisePaper() { SetWindowPos(new System.Windows.Interop.WindowInteropHelper(this).Handle,new IntPtr(-1),0,0,0,0,19); }
    public void Edit() { Open(true); Activate(); Editor.Focus(); }
    public bool Save() {
        write.Stop();
        if(!dirty) return true;
        if(saving) return false;
        saving=true;
        try {
            string tmp=FileName+".tmp";
            File.WriteAllText(tmp,Editor.Text);
            if(File.Exists(FileName)) File.Replace(tmp,FileName,null); else File.Move(tmp,FileName);
            dirty=false;
            return true;
        } catch(Exception e) { Pop.Alert("Не удалось сохранить заметку. "+e.Message,"Sticky Kitty"); return false; }
        finally { saving=false; }
    }
    public void DisposeNote() { closing=true; write.Stop(); StopHover(); dirty=false; Close(); }
}
}
