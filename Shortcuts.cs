using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
namespace StickyKitty {
partial class App {
    public static readonly string[] Commands={"Показать или скрыть","Создать заметку","Открыть корзину","Настройки","Удалить все заметки"};
    public static readonly int[] Presets={3*256+'H',3*256+'N',3*256+'B',7*256+'S',7*256+'D'};
    public int[] Shortcuts=(int[])Presets.Clone();
    readonly HashSet<int> bound=new HashSet<int>();
    string KeysFile {get{return Path.Combine(dir,"shortcuts.ini");}}
    public static readonly int[] KeyList=Enumerable.Range(65,26).Concat(Enumerable.Range(48,10))
        .Concat(Enumerable.Range(112,24)).Concat(new[]{32,33,34,35,36,37,38,39,40,45,46,8,13,9,186,187,188,189,190,191,192,219,220,221,222}).ToArray();
    public static readonly int[] Mods={3,7,6,5,2,1,4,8,10,9,12,14,11,13,15,0};
    public static string ModName(int m) {
        if(m==0)return "Без модификатора";
        return string.Join(" + ",new[]{(m&2)>0?"Ctrl":"",(m&1)>0?"Alt":"",(m&4)>0?"Shift":"",(m&8)>0?"Win":""}.Where(x=>x!=""));
    }
    public static string KeyName(int key) {
        if(key>=48 && key<=57)return ((char)key).ToString();
        return KeyInterop.KeyFromVirtualKey(key).ToString();
    }
    static string Describe(int key) {return (key<256?"":ModName(key>>8)+" + ")+KeyName(key&255);}
    static string ValidateKeys(int[] keys) {
        if(keys.Length!=Commands.Length)return "Не все команды назначены.";
        for(int i=0;i<keys.Length;i++) {
            int code=keys[i],vk=code&255;
            if(!Mods.Contains(code>>8)||!KeyList.Contains(vk)||(code<256 && (vk<112||vk>135)))
                return "Для «"+Commands[i]+"» добавьте Ctrl, Alt, Shift или Win. Без них доступны только F-клавиши.";
            int j=Array.IndexOf(keys,code);
            if(j!=i)return Describe(code)+" занято командой «"+Commands[j]+"». Выберите другое сочетание для «"+Commands[i]+"».";
        }
        return null;
    }
    Action Command(int i) {
        switch(i) {
            case 0:return Toggle;
            case 1:return Add;
            case 2:return delegate {Panel(true);};
            case 3:return delegate {Panel(false);};
            default:return ClearNotes;
        }
    }
    bool Register(int code) {
        return RegisterHotKey(source.Handle,code,(uint)(0x4000|(code>>8)),(uint)(code&255));
    }
    void LoadKeys() {
        if(File.Exists(KeysFile)) {
            int[] list=File.ReadAllLines(KeysFile).Select(s=>{int v;return int.TryParse(s,out v)?v:-1;}).ToArray();
            if(ValidateKeys(list)==null)Shortcuts=list;
        }
        for(int i=0;i<Shortcuts.Length;i++) {
            int code=Shortcuts[i];
            if(Register(code)) {actions[code]=Command(i);bound.Add(code);}
            else failed.Add(Describe(code));
        }
    }
    public string SaveKeys(int[] desired) {
        string problem=ValidateKeys(desired);
        if(problem!=null)return problem;
        var added=new List<int>();
        try {
            for(int i=0;i<desired.Length;i++) {
                int code=desired[i];
                if(bound.Contains(code))continue;
                if(!Register(code))return Describe(code)+" уже занято или зарезервировано Windows. Измените сочетание для «"+Commands[i]+"».";
                added.Add(code);
            }
            string tmp=KeysFile+".tmp";
            File.WriteAllLines(tmp,desired.Select(v=>v.ToString()));
            if(File.Exists(KeysFile))File.Replace(tmp,KeysFile,null);else File.Move(tmp,KeysFile);
            foreach(int old in bound.Except(desired).ToArray()) {
                UnregisterHotKey(source.Handle,old);actions.Remove(old);bound.Remove(old);
            }
            for(int i=0;i<desired.Length;i++) {
                bound.Add(desired[i]);actions[desired[i]]=Command(i);
            }
            added.Clear();Shortcuts=(int[])desired.Clone();failed.Clear();
            return null;
        } finally {foreach(int code in added)UnregisterHotKey(source.Handle,code);}
    }
    public void Quit() {if(notes.All(n=>n.Save()))Shutdown();}
    public void Quick(int i) {Command(i)();}
    public string KeyWarning {get{return failed.Count==0?"":"Заняты или недоступны: "+string.Join(", ",failed);}}
    bool TestKeys() {
        if(failed.Count>0)return false;
        var trial=(int[])Shortcuts.Clone();trial[0]=trial[1];
        bool ok=SaveKeys(trial)!=null && Shortcuts.SequenceEqual(Presets);
        int taken=7*256+134;
        if(!RegisterHotKey(source.Handle,901,0x4007,134))return false;
        try {
            trial[0]=taken;
            ok &= SaveKeys(trial)!=null && bound.SetEquals(Presets);
        }finally {UnregisterHotKey(source.Handle,901);}
        trial[0]=Presets[1];trial[1]=Presets[0];trial[2]=taken;
        ok &= SaveKeys(trial)==null && Shortcuts.SequenceEqual(trial);
        foreach(var id in bound) {UnregisterHotKey(source.Handle,id);actions.Remove(id);}
        bound.Clear();Shortcuts=(int[])Presets.Clone();LoadKeys();
        ok &= Shortcuts.SequenceEqual(trial) && bound.SetEquals(trial);
        ok &= SaveKeys(Presets)==null && bound.SetEquals(Presets);
        if(File.Exists(KeysFile))File.Delete(KeysFile);
        return ok;
    }
}
partial class PanelWindow {
    Button keysTab;
    public void KeySettings() {
        SelectTab(false);settings.Background=B("#ECE9E4");keysTab.Background=B("#DCD0FA");
        var box=Card();box.Children.Add(T("Горячие клавиши",17,true));
        box.Children.Add(T("Выберите модификаторы и клавишу для каждой команды. Сочетания работают и в других окнах.",13));
        var warning=T(app.KeyWarning,13,true);warning.Foreground=B("#9A3248");
        var mods=new List<ComboBox>();var keys=new List<ComboBox>();
        for(int i=0;i<App.Commands.Length;i++) {
            var title=T(App.Commands[i],14,true);title.Margin=new Thickness(0,12,0,5);box.Children.Add(title);
            var row=new DockPanel();
            var key=new ComboBox {Width=115,Padding=new Thickness(6),Margin=new Thickness(8,0,0,0)};
            var mod=new ComboBox {Padding=new Thickness(6)};
            foreach(int v in App.Mods)mod.Items.Add(App.ModName(v));
            foreach(int v in App.KeyList)key.Items.Add(App.KeyName(v));
            mods.Add(mod);keys.Add(key);
            DockPanel.SetDock(key,Dock.Right);row.Children.Add(key);row.Children.Add(mod);box.Children.Add(row);
        }
        Action<int[]> display=delegate(int[] values) {
            for(int i=0;i<values.Length;i++) {
                mods[i].SelectedIndex=Array.IndexOf(App.Mods,values[i]>>8);
                keys[i].SelectedIndex=Array.IndexOf(App.KeyList,values[i]&255);
            }
        };
        display(app.Shortcuts);
        warning.Margin=new Thickness(0,9,0,0);box.Children.Add(warning);
        var buttons=new UniformGrid {Columns=2};
        var save=Btn("Сохранить клавиши",delegate {
            int[] values=Enumerable.Range(0,mods.Count).Select(i=>App.Mods[mods[i].SelectedIndex]*256+App.KeyList[keys[i].SelectedIndex]).ToArray();
            var error=app.SaveKeys(values);
            warning.Text=error??"Сочетания сохранены.";
            warning.Foreground=B(error==null?"#256451":"#9A3248");
            if(error!=null)Pop.Alert(error+"\n\nПрежние назначения сохранены.","Проверьте сочетания");
        });
        save.Background=B("#BEE9DB");
        buttons.Children.Add(save);buttons.Children.Add(Btn("По умолчанию",delegate {display(App.Presets);warning.Text="Нажмите «Сохранить клавиши»."; }));
        body.Children.Add(buttons);
    }
}
}
