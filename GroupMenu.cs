using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace StickyKitty {
partial class App {
    Pop groupPopup;
    bool NameAvailable(string oldName,string name) {
        return !string.IsNullOrWhiteSpace(name) && !notes.Any(n=>n.Group!=oldName &&
            string.Equals(n.Group,name,StringComparison.CurrentCultureIgnoreCase));
    }
    void RenameGroup(string original,string name) {
        if(original=="" || name==original || !NameAvailable(original,name))return;
        foreach(var n in notes.Where(a=>a.Group==original).ToList()) {
            n.Group=name;n.SaveStyle();
        }
        if(expanded.Remove(original))expanded.Add(name);
        if(fixedOpen.Remove(original))fixedOpen.Add(name);
        Layout();
    }
    void RenameDialog(string original) {
        if(asking)return;
        asking=true;
        try {
            string value=original;
            string prompt="Название группы";
            while(true) {
                value=Pop.Ask("Переименовать группу",prompt,"Сохранить",true,value);
                if(value==null)return;
                if(NameAvailable(original,value)) {RenameGroup(original,value);return;}
                prompt="Это название уже занято. Введите другое.";
            }
        } finally {asking=false;}
    }
    void Ungroup(Note anchor) {
        string name=anchor.Group;
        if(name=="" || !notes.Contains(anchor))return;
        var group=notes.Where(n=>n.Group==name).OrderBy(n=>n.Order).ToList();
        expanded.Remove(name);fixedOpen.Remove(name);
        double range=Math.Max(0,ScreenFor(anchor.DisplayName).Area.Width-anchor.Width);
        double step=Math.Min(anchor.Width-2,range/Math.Max(1,group.Count-1));
        double span=(group.Count-1)*step;
        double start=Math.Max(0,Math.Min(range-span,anchor.Home-ScreenFor(anchor.DisplayName).Area.Left-span/2));
        for(int i=0;i<group.Count;i++) {
            var n=group[i];
            n.Group="";n.Order=int.MaxValue;
            PositionAt(n,ScreenFor(anchor.DisplayName).Area.Left+start+step*i,ScreenFor(anchor.DisplayName));
        }
        Layout();
    }
    void DeleteGroup(Note anchor,Func<string,bool> confirm) {
        if(asking || anchor.Group=="" || !notes.Contains(anchor) || notes.Any(a=>a.Busy))return;
        string name=anchor.Group;
        var group=notes.Where(n=>n.Group==name).OrderBy(n=>n.Order).ToList();
        asking=true;
        try {
            int lost=Math.Max(0,Items.Length+group.Count-10);
            string prompt="Удалить группу «"+name+"» и все её заметки ("+group.Count+")?\n\n"+
                "В корзине хранятся последние 10 удалённых заметок.";
            if(lost>0)prompt+="\n\nСамые старые записи будут удалены безвозвратно ("+lost+").";
            if(group.Count>10)prompt+=" Из этой группы можно будет вернуть только 10 заметок.";
            if(!confirm(prompt))return;
            if(!group.SequenceEqual(notes.Where(n=>n.Group==name).OrderBy(n=>n.Order)) || anchor.Group!=name || group.Any(n=>!n.Save()))return;
            foreach(var n in group)Archive(n);
            expanded.Remove(name);fixedOpen.Remove(name);
        } finally {
            asking=false;Layout();RefreshBin();
        }
    }
    Pop GroupMenu(Note anchor) {
        string name=anchor.Group;
        var menu=new Pop(name,338);
        menu.Row("Переименовать группу…","",delegate {RenameDialog(name);},"#E8DEF9");
        menu.Row("Разгруппировать все","",delegate {Ungroup(anchor);},"#FFF0BD");
        menu.Row("Удалить всю группу…",notes.Count(n=>n.Group==name).ToString(),delegate {
            DeleteGroup(anchor,prompt=>Pop.Ask("Удаление группы",prompt,"Удалить группу")!=null);
        },"#FFE3E4");
        return menu;
    }
    public void ShowGroupMenu(Note anchor) {
        if(asking || IsMoving || anchor.Group=="" || anchor.Busy)return;
        if(groupPopup!=null)groupPopup.Close();
        foreach(var member in Members(anchor))member.StopHover();
        groupPopup=GroupMenu(anchor);
        groupPopup.Closed+=delegate {
            groupPopup=null;
            foreach(var n in notes)n.Recheck();
        };
        groupPopup.AtCursor();
    }
    bool CheckGroupMenu() {
        int others=notes.Count;
        Create();var a=notes.Last();Create();var b=notes.Last();
        MoveTo(a,"Проекты");MoveTo(b,"Проекты");
        var menu=GroupMenu(a);
        menu.Show();menu.UpdateLayout();Snapshot(menu,"group-menu.png");menu.Close();
        bool ok=menu.Rows.Children.Count==3 && !NameAvailable("Проекты","Получатель");
        RenameGroup("Проекты","Идеи");
        ok &= a.Group=="Идеи" && b.Group==a.Group && File.ReadAllLines(a.Meta)[2]=="Идеи";
        Ungroup(b);
        ok &= a.Group=="" && b.Group=="" && a.Position!=b.Position && notes.Count==others+2;
        MoveTo(a,"Идеи");MoveTo(b,"Идеи");
        int prompts=0;
        DeleteGroup(a,p=>{prompts++;return false;});
        ok &= Items.Length==0 && notes.Count==others+2;
        DeleteGroup(b,p=>{prompts++;return true;});
        return ok && prompts==2 && notes.Count==others && Items.Length==2 &&
            Items.All(p=>File.ReadAllLines(p+".style")[2]=="Идеи") && !Groups().Contains("Идеи");
    }
}
}
