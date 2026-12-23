using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls;

namespace StickyKitty {
partial class App {
    public static int Speed=100, Font=16, Size=100, Palette=255;
    public static TimeSpan Duration(double ms) {return TimeSpan.FromMilliseconds(ms*100/Speed);}
    public static DoubleAnimationUsingKeyFrames Motion(params double[] values) {
        var a=new DoubleAnimationUsingKeyFrames();
        for(int i=0;i<values.Length;i+=2)
            a.KeyFrames.Add(new SplineDoubleKeyFrame(values[i+1],KeyTime.FromTimeSpan(Duration(values[i])),new KeySpline(.32,.08,.63,.99)));
        return a;
    }
    string SettingsPath {get{return Path.Combine(dir,"preferences.ini");}}
    string Bin {get{return Path.Combine(dir,"Trash");}}
    public string[] Items {get{return Directory.GetFiles(Bin,"*.txt").OrderByDescending(x=>x).ToArray();}}
    public void LoadPreferences() {
        Directory.CreateDirectory(Bin);
        if(!File.Exists(SettingsPath)) return;
        var values=File.ReadAllLines(SettingsPath);
        int a,b,c,d;
        if(values.Length>=4 && int.TryParse(values[0],out a) && a>=50 && a<=200 &&
           int.TryParse(values[1],out b) && b>=11 && b<=32 && int.TryParse(values[2],out c) && c>=75 && c<=150 &&
           int.TryParse(values[3],out d) && d>0 && d<=255) {Speed=a;Font=b;Size=c;Palette=d;}
        if(values.Length>=6) {Monitor=values[4];AutoUpdates=values[5]=="1";}
    }
    public void Apply(int speed,int font,int size,int palette) {
        File.WriteAllLines(SettingsPath,new[]{speed.ToString(),font.ToString(),size.ToString(),palette.ToString(),Monitor,AutoUpdates?"1":"0"});
        LoadPreferences();
        Layout();
    }
    string Unique(string folder) {
        long id=DateTime.UtcNow.Ticks;
        string path;
        do {path=Path.Combine(folder,(id++)+".txt");} while(File.Exists(path)||File.Exists(path+".style"));
        return path;
    }
    static void MoveFiles(string from,string to) {
        if(File.Exists(from+".style")) File.Copy(from+".style",to+".style");
        File.Move(from,to);
        if(File.Exists(from+".style")) File.Delete(from+".style");
    }
    void Archive(Note n) {
        if(!notes.Contains(n) || !n.Save()) return;
        MoveFiles(n.FileName,Unique(Bin));
        notes.Remove(n);
        n.DisposeNote();
        foreach(var old in Items.Skip(10)) {File.Delete(old); File.Delete(old+".style");}
    }
    public void Restore(string path) {
        string target=Unique(dir);
        MoveFiles(path,target);
        var n=new Note(this,target,0);
        notes.Add(n); if(n.Group!="") expanded.Add(n.Group);
        hidden=false; Layout(); n.Edit();
        RefreshBin();
    }
    bool asking;
    void ClearNotes() {
        if(asking || notes.Count==0 || notes.Any(n=>n.Busy)) return;
        asking=true;
        try {
            int lost=Math.Max(0,Items.Length+notes.Count-10);
            string prompt="Удалить все заметки ("+notes.Count+")?\n\nВ корзине останутся 10 последних удалённых заметок.";
            if(lost>0) prompt+="\nБудут безвозвратно удалены самые старые записи ("+lost+").";
            if(Pop.Ask("Удаление заметок",prompt,"Удалить все")!=null)
                foreach(var n in notes.ToArray()) Archive(n);
        } catch(Exception ex) { Pop.Alert(ex.Message); }
        finally { asking=false; Layout(); RefreshBin(); }
    }
    PanelWindow panel;
    void RefreshBin() {if(game!=null)game.SyncTrash(Items);if(panel!=null && panel.Trash) panel.ShowBin();}
    void Panel(bool trash) {
        if(panel==null) {
            panel=new PanelWindow(this);
            panel.Closed+=delegate {panel=null;};
        }
        if(trash) panel.ShowBin(); else panel.Settings();
        panel.Show(); panel.WindowState=WindowState.Normal; panel.Activate();
    }
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    HwndSource source;
    readonly Dictionary<int,Action> actions=new Dictionary<int,Action>();
    readonly List<string> failed=new List<string>();
    bool CheckTransfers(Note n,Note second) {
        var left=notes[2];var right=notes[3];var extra=notes[4];
        MoveTo(left,"Получатель");MoveTo(right,"Получатель");MoveTo(extra,n.Group);
        string origin=n.Group;
        var over=new Point(left.Home+left.Width/2,15);
        Enter(extra);fixedOpen.Add(origin);
        PickStack(extra,new Point(28,13),false);
        MoveStack(over);EndMove(true);
        bool ok=extra.Group==origin && Members(left).Count==2;
        PickStack(extra,new Point(28,13),false);
        MoveStack(over);EndMove(false);
        ok &= Members(left).SequenceEqual(new[]{left,right,extra}) && Members(n).Count==2;
        Fold(origin);
        PickStack(second,new Point(25,14),true);
        MoveStack(new Point(left.Home+left.Width/2,15));
        MoveStack(new Point(second.Home+second.Width/2,15));
        ok &= !hoverTimer.IsEnabled && target==null;
        EndMove(true);
        PickStack(second,new Point(25,14),true);
        MoveStack(new Point(left.Home+left.Width/2,15));
        WaitForLayout(850);
        var result=Members(left);
        ok &= moving==null && result.SequenceEqual(new[]{left,right,extra,second,n}) && !Groups().Contains(origin);
        for(int i=0;i<result.Count;i++) {
            var fields=File.ReadAllLines(result[i].Meta);
            ok &= fields[2]=="Получатель" && fields[3]==left.Position.ToString() && fields[4]==i.ToString();
        }
        return ok;
    }
    bool TestFeatures() {
        Apply(150,21,125,2);
        Palette=255;LoadPreferences();
        bool ok=Palette==2 && notes.All(n=>n.Tint==notes[0].Tint && n.Width==365 && Math.Abs(n.Editor.FontSize*1.25-21)<.01);
        while(notes.Count<12) Create();
        foreach(var item in notes)item.Group="Большая группа";
        Layout();
        ok &= notes.Count(n=>n.IsVisible)==StackLayers;
        Fold("Большая группа");
        ok &= notes.All(n=>n.IsVisible && n.Slide.Y==0);
        Fold("Большая группа");
        ok &= notes.Count(n=>n.IsVisible)==StackLayers && notes.All(n=>n.Slide.Y< -220);
        int count=0;
        foreach(var note in notes.ToArray()) {
            note.Editor.Text="Запись "+(++count);
            MoveTo(note,"Тест");
            Archive(note);
        }
        Layout();
        ok &= notes.Count==0 && Items.Length==10 && File.ReadAllText(Items[9])=="Запись "+(count-9);
        var ui=new PanelWindow(this);
        ui.Settings();ui.Show();ui.UpdateLayout();
        Snapshot(ui,"preferences.png");
        ui.EditPet();ui.UpdateLayout();Snapshot(ui,"kitty.png");
        var custom=Kitty.Parse("2|5|#FFFFFF|#DB8E48|#655652");
        custom.Wear=new[]{1,1,1};custom.Dye=new[]{"#AA91EC","#3D6577","#F18585"};
        ApplyPet(custom,true);Pet=new Kitty();LoadPet();
        ok &= Pet.Code==custom.Code;
        ui.EditPet(3);ui.UpdateLayout();Snapshot(ui,"accessories.png");
        ok &= ui.CheckAccessories();
        ApplyPet(custom,true);
        var petTest=new DeskPet(PetPositionFile);
        petTest.Position(Pet,Screens);petTest.Show();petTest.UpdateLayout();
        ok &= petTest.IsHitTestVisible && !petTest.ShowActivated && petTest.IsVisible;
        Snapshot(petTest,"desk-pet.png");
        ok &= petTest.Check();
        File.Delete(PetPositionFile);
        petTest.Close();
        File.Delete(PetFile);
        for(int k=0;k<3;k++)for(int j=0;j<Kitty.Styles[k].Length;j++) {
            var sample=Kitty.Parse(custom.Code);sample.Wear[k]=j;sample.OnDesk=false;
            ok &= Kitty.Parse(sample.Code).Code==sample.Code && sample.Art(false).Width>150;
        }
        foreach(int breed in Enumerable.Range(0,6))foreach(int pattern in Enumerable.Range(0,6)) {
            var art=new Kitty {Breed=breed,Pattern=pattern};
            ok &= art.Art(false).Width>120 && art.Art(true).Width>60;
        }
        var trayTest=MakeTrayMenu();trayTest.Show();trayTest.UpdateLayout();Snapshot(trayTest,"tray.png");trayTest.Close();
        ui.KeySettings();ui.UpdateLayout();Snapshot(ui,"hotkeys.png");
        ui.ShowBin();ui.UpdateLayout();Snapshot(ui,"basket.png");
        ui.Close();

        string restoredText=null;
        var gameTest=new BasketGame(Items,delegate(string path) {restoredText=File.ReadAllText(path);Restore(path);});
        gameTest.Show();gameTest.UpdateLayout();
        ok &= gameTest.Check();
        gameTest.UpdateLayout();gameTest.Preview();gameTest.Close();
        var beforeGame=Items;
        var liveTest=new BasketGame(new string[0],null,Screens[0].Area,false,Screens.Select(d=>d.Area).ToArray());
        liveTest.Show();ok &= liveTest.CheckLive(beforeGame);
        game=liveTest;
        Remove(notes.Single(),true);
        ok &= Items.Length==10 && liveTest.MatchesTrash(Items);
        Restore(Items.First());
        ok &= Items.SequenceEqual(beforeGame) && liveTest.MatchesTrash(Items);
        game=null;liveTest.Close();
        var tossTest=new BasketGame(beforeGame,null,null,true);
        tossTest.Show();tossTest.UpdateLayout();
        ok &= tossTest.CheckToss() && Items.SequenceEqual(beforeGame);
        tossTest.Close();
        Defaults();LoadPreferences();
        ok &= Palette==255 && Font==16 && Size==100 && Speed==100 && Items.Length==9;

        ok &= notes.Count==1 && notes[0].Group=="Тест" && notes[0].Editor.Text==restoredText && Items.Length==9;
        if(Environment.GetCommandLineArgs().Contains("--layout-only"))return ok;
        Hotkeys();
        File.WriteAllLines("key-test.log",failed);
        return ok && TestKeys();
    }
    internal static void Snapshot(Window ui,string path) {
        var root=(FrameworkElement)ui;
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render(root);
        var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var stream=File.Create(path)) png.Save(stream);
    }
    void Hotkeys() {
        source=new HwndSource(new HwndSourceParameters("Sticky Kitty.Keys"){ParentWindow=new IntPtr(-3),WindowStyle=0});
        source.AddHook(HandleKey);
        LoadKeys();
        Exit+=delegate {foreach(var id in actions.Keys) UnregisterHotKey(source.Handle,id); source.Dispose();};
        if(tray!=null && failed.Count>0) tray.ShowBalloonTip(6000,"Сочетания уже заняты",string.Join(", ",failed),System.Windows.Forms.ToolTipIcon.Warning);
    }
    IntPtr HandleKey(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled) {
        Action action;
        if(msg==0x312 && actions.TryGetValue(w.ToInt32(),out action)) {
            handled=true;
            if(!asking && !notes.Any(n=>n.Busy)) Dispatcher.BeginInvoke(action);
        }
        return IntPtr.Zero;
    }
}
partial class Note {
    System.Windows.Shapes.Path surface;
    int appliedSize,appliedPalette;
    public void StyleNote() {
        if(appliedPalette!=App.Palette) {
            appliedPalette=App.Palette;
            var color=PaperColor(Serial,CustomColor);
            if(color!=Tint){Tint=color;surface.Fill=Paint(Tint);}
        }
        if(Floating){appliedSize=0;return;}
        double factor=App.Size/100.0;
        Editor.FontSize=App.Font/factor;
        if(appliedSize==App.Size)return;
        appliedSize=App.Size;
        var root=(Grid)Content;
        root.Width=292; root.Height=268;
        root.LayoutTransform=new ScaleTransform(factor,factor);
        Width=292*factor; Height=268*factor;
    }
    public static Color SelectedColor(int serial) {
        int[] selected=Enumerable.Range(0,colors.Length).Where(i=>(App.Palette & (1<<i))!=0).ToArray();
        return InkColor(colors[selected[serial%selected.Length]]);
    }
}
}
