using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
namespace StickyKitty {
partial class PanelWindow:Window {
    readonly App app;
    readonly StackPanel body=new StackPanel();
    readonly ScrollViewer scroll=new ScrollViewer {VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    readonly Button settings,bin;
    public bool Trash;
    public static Brush B(string value) {return new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));}
    public static TextBlock T(string value,double size=14,bool bold=false) {
        return new TextBlock {Text=value,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            Foreground=B("#40364A"),TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
    }
    public static Button Btn(string text,Action click) {
        var outline=new FrameworkElementFactory(typeof(Border));
        outline.SetValue(Border.CornerRadiusProperty,new CornerRadius(13));
        outline.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        var label=new FrameworkElementFactory(typeof(ContentPresenter));
        label.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        label.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        outline.AppendChild(label);
        var button=new Button { Template=new ControlTemplate(typeof(Button)){VisualTree=outline},
            Content=text,FontSize=14,Height=38,FontWeight=FontWeights.SemiBold,Foreground=B("#40364A"),
            Background=B("#EEE8F7"),Cursor=Cursors.Hand,Margin=new Thickness(3)};
        button.MouseEnter+=delegate {button.Opacity=.76;};
        button.MouseLeave+=delegate {button.Opacity=1;};
        button.Click+=delegate {try {click();} catch(Exception ex) {Pop.Alert(ex.Message,"Sticky Kitty");}};
        return button;
    }
    public PanelWindow(App owner) {
        app=owner;SetResourceReference(IconProperty,"PetIcon");
        Title="Sticky Kitty   •   Настройки и корзина";
        Width=514;Height=Math.Min(735,SystemParameters.WorkArea.Height-16);
        MinWidth=460;MinHeight=400;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=B("#FAF8F4"); FontFamily=new FontFamily("Segoe UI");
        var root=new DockPanel {Margin=new Thickness(20,12,20,12)};
        Content=root;
        var hero=new DockPanel {Height=74,Margin=new Thickness(6,0,6,6)};
        var cat=Note.Kitten(2);cat.Opacity=.9;cat.Height=65;
        DockPanel.SetDock(cat,Dock.Right);hero.Children.Add(cat);
        var title=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
        title.Children.Add(T("Sticky Kitty",27,true));
        title.Children.Add(T("Заметки на краю экрана",13));
        hero.Children.Add(title);DockPanel.SetDock(hero,Dock.Top);root.Children.Add(hero);
        var tabs=new UniformGrid {Columns=4,Margin=new Thickness(0,0,0,9)};
        settings=Btn("Настройки",Settings);bin=Btn("Корзина",ShowBin);
        keysTab=Btn("Клавиши",KeySettings);
        petTab=Btn("Котик",delegate {EditPet();});tabs.Children.Add(settings);tabs.Children.Add(petTab);tabs.Children.Add(keysTab);tabs.Children.Add(bin);
        DockPanel.SetDock(tabs,Dock.Top);root.Children.Add(tabs);
        var bar=new UniformGrid {Columns=4,Margin=new Thickness(0,7,0,0)};
        bar.Children.Add(Btn("＋ Заметка",delegate {app.Quick(1);}));
        bar.Children.Add(Btn("Видимость",delegate {app.Quick(0);}));
        var remove=Btn("Удалить все…",delegate {app.Quick(4);});remove.Background=B("#FFE3E4");
        bar.Children.Add(remove);bar.Children.Add(Btn("Выйти",app.Quit));
        DockPanel.SetDock(bar,Dock.Bottom);root.Children.Add(bar);
        root.Children.Add(scroll);scroll.Content=body;
        PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Escape)Close();};
    }
    void SelectTab(bool trash) {
        petTab.Background=keysTab.Background=B("#ECE9E4");
        Trash=trash; body.Children.Clear();scroll.ScrollToTop();
        settings.Background=B(trash?"#ECE9E4":"#DCD0FA");
        bin.Background=B(trash?"#DCD0FA":"#ECE9E4");
        bin.Content="Корзина";
    }
    StackPanel Card() {
        var panel=new StackPanel();
        body.Children.Add(new Border {Background=Brushes.White,CornerRadius=new CornerRadius(17),Margin=new Thickness(3,4,3,6),Padding=new Thickness(16,12,16,12),Child=panel});
        return panel;
    }
    Slider Range(StackPanel parent,string title,int min,int max,int step,int current,string unit) {
        var row=new DockPanel {Margin=new Thickness(0,5,0,5)};
        var value=T(current+unit,14,true);value.Width=62;value.TextAlignment=TextAlignment.Right;
        var name=T(title);name.Width=157;
        row.Children.Add(name); DockPanel.SetDock(value,Dock.Right); row.Children.Add(value);
        var slider=new Slider {Minimum=min,Maximum=max,TickFrequency=step,IsSnapToTickEnabled=true,Value=current,VerticalAlignment=VerticalAlignment.Center};
        slider.ValueChanged+=delegate {value.Text=((int)slider.Value)+unit;};
        row.Children.Add(slider);parent.Children.Add(row);return slider;
    }
    public void Settings() {
        SelectTab(false);
        var style=Card();
        style.Children.Add(T("Цвета наклеек",17,true));
        style.Children.Add(T("Оставьте один цвет или выберите несколько.",13));
        var swatches=new UniformGrid {Columns=8,Margin=new Thickness(0,8,0,0)};
        style.Children.Add(swatches);
        int mask=App.Palette;
        string[] names={"Лимон","Мята","Роза","Небо","Сирень","Персик","Фисташка","Сакура"};
        for(int i=0;i<8;i++) {
            int bit=1<<i;
            Button swatch=null;
            swatch=Btn((mask&bit)!=0?"✓":"",delegate {
                if(mask==bit) return;
                mask^=bit;swatch.Content=(mask&bit)!=0?"✓":"";
            });
            swatch.Background=B(Note.colors[i]); swatch.ToolTip=names[i];swatch.FontSize=19;
            swatches.Children.Add(swatch);
        }
        var controls=Card();
        var speed=Range(controls,"Скорость анимаций",50,200,10,App.Speed," %");
        var font=Range(controls,"Размер шрифта",11,32,1,App.Font," px");
        var size=Range(controls,"Размер наклеек",75,150,5,App.Size," %");
        var system=Card();
        system.Children.Add(T("Экран и запуск",17,true));
        var displays=new ComboBox {Margin=new Thickness(0,8,0,5),FontSize=14,Padding=new Thickness(7,5,7,5)};
        displays.Items.Add(new Display {Name="",Label="Основной монитор"});
        displays.Items.Add(new Display {Name="*",Label="Все мониторы"});
        displays.SelectedIndex=app.Monitor=="*"?1:0;
        foreach(var d in app.Screens) {
            displays.Items.Add(d);if(d.Name==app.Monitor)displays.SelectedItem=d;
        }
        system.Children.Add(displays);
        var startup=new CheckBox {Content="Запускать при входе в Windows",IsChecked=app.StartWithWindows,Margin=new Thickness(0,6,0,5)};
        var updates=new CheckBox {Content="Проверять обновления при запуске",IsChecked=app.AutoUpdates,Margin=new Thickness(0,5,0,4)};
        system.Children.Add(startup);system.Children.Add(updates);
        var save=Btn("Применить настройки",delegate {
            app.SaveOptions(startup.IsChecked==true,updates.IsChecked==true,((Display)displays.SelectedItem).Name);
            app.Apply((int)speed.Value,(int)font.Value,(int)size.Value,mask);Close();});
        save.Background=B("#413651");save.Foreground=Brushes.White;var buttons=new UniformGrid {Columns=2};
        save.Content="Применить";buttons.Children.Add(save);
        buttons.Children.Add(Btn("Сбросить настройки",delegate {
            if(Pop.Ask("Сброс настроек","Вернуть исходное оформление и основной экран, отключить автозапуск и автопроверку обновлений? Заметки сохранятся.","Сбросить")!=null) {
                app.Defaults();Settings();
            }
        }));
        body.Children.Add(buttons);
        var version=Card();version.Children.Add(T("Sticky Kitty "+App.VersionName,16,true));
        var tools=new UniformGrid {Columns=2};
        tools.Children.Add(Btn("Что нового",delegate {Pop.Alert(App.News,"Sticky Kitty");}));
        tools.Children.Add(Btn("Проверить обновления",delegate {app.CheckUpdates(true);}));
        version.Children.Add(tools);
    }
    public void ShowBin() {
        SelectTab(true);
        var items=app.Items;
        var play=Btn("Потрясти корзину",delegate {Close();app.Play();});
        var badge=new StackPanel {Orientation=Orientation.Horizontal};
        var kitten=Note.Kitten(3);kitten.Width=32;kitten.Height=27;kitten.Opacity=.92;
        badge.Children.Add(kitten);badge.Children.Add(T("   Бумажный дождь",14,true));play.Content=badge;
        play.Background=B("#FFE7A2");var games=new UniformGrid {Columns=2};
        games.Children.Add(play);
        var toss=Btn("Бросок в корзину",delegate {Close();app.Play(true);});
        toss.Background=B("#C5ECD9");games.Children.Add(toss);body.Children.Add(games);
        if(items.Length==0) {
            var cat=Note.Kitten(1);cat.Opacity=.6;cat.Margin=new Thickness(0,65,0,15);body.Children.Add(cat);
            var empty=T("В корзине пока пусто",18,true);empty.TextAlignment=TextAlignment.Center;body.Children.Add(empty);
        }
        var info=T("В корзине  ·  "+items.Length+" из 10",15,true);
        info.Margin=new Thickness(7,6,0,12);body.Children.Add(info);
        foreach(string file in items) {
            string path=file;
            string text=File.ReadAllText(path);
            string[] meta=File.Exists(path+".style")?File.ReadAllLines(path+".style"):new string[0];
            int index=0;
            if(meta.Length>0) int.TryParse(meta[0],out index);
            var paper=new Grid {Margin=new Thickness(6,3,6,13),Background=Note.Paint(Note.PaperColor(Math.Max(index,0),Note.ReadColor(meta)))};
            paper.Effect=new System.Windows.Media.Effects.DropShadowEffect {BlurRadius=7,ShadowDepth=3,Opacity=.15};
            var wad=new Image {Source=LoosePaper.Crumpled(),Width=71,Height=66,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(6,10,0,0)};
            var folds=new System.Windows.Shapes.Path {Data=Geometry.Parse("M0 0 L112 23 32 100 66 30 Z M112 23 L212 0 202 70 Z M202 70 L336 40 400 100 Z M336 40 L385 0 400 100 Z M110 23 L161 100 44 100 Z"),Stretch=Stretch.Fill};
            folds.Fill=new LinearGradientBrush(Color.FromArgb(127,255,255,255),Color.FromArgb(30,62,46,64),72);
            paper.Children.Add(folds);paper.Children.Add(wad);
            var panel=new StackPanel {Margin=new Thickness(81,10,13,10)};
            var row=new DockPanel();
            var restore=Btn("Вернуть",delegate {app.Restore(path);});restore.Width=96;restore.Height=31;restore.Background=B("#CCFFFFFF");
            DockPanel.SetDock(restore,Dock.Right);row.Children.Add(restore);
            string group=meta.Length>2?meta[2]:"";
            row.Children.Add(T(new DateTime(long.Parse(Path.GetFileNameWithoutExtension(path)),DateTimeKind.Utc).ToLocalTime().ToString("dd.MM   HH:mm")+"   "+group,12,true));
            panel.Children.Add(row);
            var content=new TextBox {IsReadOnly=true,Text=text.Length==0?"Пустая заметка":text,FontSize=15,Foreground=B("#342E3B"),Background=Brushes.Transparent,BorderThickness=new Thickness(0),TextWrapping=TextWrapping.Wrap,MinHeight=34,MaxHeight=160,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            panel.Children.Add(content);paper.Children.Add(panel);body.Children.Add(paper);
        }
    }
}
}
