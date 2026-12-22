using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace StickyKitty {
partial class Note {
    public int CustomColor=-1;
    public static int ReadColor(string[] fields) {
        int value;
        return fields.Length>5 && int.TryParse(fields[5],out value) && value>=0 && value<colors.Length?value:-1;
    }
    public static Color PaperColor(int serial,int custom) {
        return custom<0?SelectedColor(serial):InkColor(colors[custom]);
    }
    public void SetColor(int value) {
        int old=CustomColor;
        CustomColor=value;
        try { SaveStyle(); }
        catch {CustomColor=old;throw;}
        Tint=PaperColor(Serial,CustomColor);
        surface.Fill=Paint(Tint);
    }
    public Pop NoteMenu(App app,Action toggle,bool textArea) {
        var menu=new Pop("Наклейка",356);
        var row=new UniformGrid {Columns=8,Margin=new Thickness(1,0,1,5)};
        string[] names={"Лимон","Мята","Роза","Небо","Сирень","Персик","Фисташка","Сакура"};
        for(int i=0;i<colors.Length;i++) {
            int index=i;
            var swatch=PanelWindow.Btn(Tint==InkColor(colors[i])?"✓":"",delegate {
                SetColor(index);menu.Close();
            });
            swatch.Background=Ink(colors[i]);swatch.ToolTip=names[i];swatch.Height=31;
            swatch.FontSize=17;row.Children.Add(swatch);
        }
        menu.Rows.Children.Add(row);
        menu.Row("Цвет из настроек",CustomColor<0?"✓":"",delegate {SetColor(-1);});
        menu.Row("Переместить в группу","›",delegate {ChooseGroup(app,null);},"#E8DEF9");
        menu.Row(pinned?"Открепить":"Закрепить","",delegate {
            toggle();
            if(pinned)app.Enter(this);else Recheck();
        },"#D4F3E6");
        if(Group!="")menu.Row("Меню группы","›",delegate {app.ShowGroupMenu(this);});
        if(textArea) {
            var tools=new UniformGrid {Columns=3};
            var copy=PanelWindow.Btn("Копировать",delegate {menu.Close();Editor.Copy();});
            var cut=PanelWindow.Btn("Вырезать",delegate {menu.Close();Editor.Cut();});
            var paste=PanelWindow.Btn("Вставить",delegate {menu.Close();Edit();Editor.Paste();});
            copy.IsEnabled=cut.IsEnabled=Editor.SelectionLength>0;
            if(!copy.IsEnabled)copy.Opacity=cut.Opacity=.45;
            tools.Children.Add(cut);tools.Children.Add(copy);tools.Children.Add(paste);
            menu.Rows.Children.Add(tools);
        }
        menu.Row("Удалить наклейку…","",delegate {app.Remove(this);},"#FFE3E4");
        return menu;
    }
}
partial class App {
    public void ShowNoteMenu(Note n,Action toggle,bool textArea) {
        if(asking || IsMoving || n.Busy)return;
        if(groupPopup!=null)groupPopup.Close();
        n.StopHover();
        groupPopup=n.NoteMenu(this,toggle,textArea);
        groupPopup.Closed+=delegate {
            groupPopup=null;
            foreach(var note in notes)note.Recheck();
        };
        groupPopup.AtCursor();
    }
    bool CheckNoteMenu() {
        Create();
        var note=notes.Last();
        Layout();
        int old=note.CustomColor;
        var menu=note.NoteMenu(this,delegate {},false);
        menu.Show();menu.UpdateLayout();Snapshot(menu,"note-menu.png");menu.Close();
        note.SetColor(5);
        var reloaded=new Note(this,note.FileName,0);
        bool ok=reloaded.CustomColor==5 && reloaded.Tint==note.Tint && note.Tint==Note.PaperColor(0,5);
        reloaded.DisposeNote();
        Archive(note);
        ok &= Note.ReadColor(File.ReadAllLines(Items[0]+".style"))==5;
        Restore(Items[0]);
        var restored=notes.Last();
        ok &= restored.CustomColor==5 && restored.Tint==Note.PaperColor(0,5);
        restored.SetColor(old);
        ok &= restored.Tint==Note.SelectedColor(restored.Serial);
        Archive(restored);
        return ok;
    }
}
}


