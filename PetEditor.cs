using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Forms=System.Windows.Forms;
namespace StickyKitty {
partial class PanelWindow {
    Button petTab;
    public bool CheckAccessories() {
        var categories=(UniformGrid)body.Children[2];
        var tiles=(UniformGrid)body.Children[3];
        for(int slot=0;slot<3;slot++) {
            categories.Children[slot].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(tiles.Columns!=3 || tiles.Children.Count!=Kitty.Styles[slot].Length)return false;
            tiles.Children[slot+2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            UpdateLayout();
            App.Snapshot(this,"accessories-"+slot+".png");
        }
        var tools=(UniformGrid)body.Children[body.Children.Count-1];
        tools.Children[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        return app.Pet.Wear[0]==2 && app.Pet.Wear[1]==3 && app.Pet.Wear[2]==4;
    }
    static string PickColor(string value) {
        using(var dialog=new Forms.ColorDialog {FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(value)}) {
            if(dialog.ShowDialog()!=Forms.DialogResult.OK)return value;
            return "#"+dialog.Color.R.ToString("X2")+dialog.Color.G.ToString("X2")+dialog.Color.B.ToString("X2");
        }
    }
    public void EditPet(int initial=0) {
        SelectTab(false);settings.Background=B("#ECE9E4");petTab.Background=B("#DCD0FA");
        var draft=Kitty.Parse(app.Pet.Code);
        var portrait=new Image {Height=97,Stretch=Stretch.Uniform,Margin=new Thickness(0,4,0,4)};
        var top=new Border {Background=B("#FFF1D4"),CornerRadius=new CornerRadius(18),Child=portrait,Margin=new Thickness(3,0,3,6)};
        body.Children.Add(top);
        var tabs=new UniformGrid {Columns=4};body.Children.Add(tabs);
        var categories=new UniformGrid {Columns=4};
        body.Children.Add(categories);
        var dyeChip=new Border {Width=21,Height=21,CornerRadius=new CornerRadius(7),BorderThickness=new Thickness(1),
            BorderBrush=B("#3030293C"),Margin=new Thickness(0,0,7,0)};
        var options=new UniformGrid {Columns=3,Margin=new Thickness(0,4,0,4)};
        body.Children.Add(options);
        var hint=T("",13);hint.Margin=new Thickness(7,3,5,8);body.Children.Add(hint);
        var desk=new CheckBox {Content="Показывать котика на рабочем столе",IsChecked=draft.OnDesk,Margin=new Thickness(9,3,0,3)};
        body.Children.Add(desk);
        var tip=T("Нажмите на котика или перетащите его в другое место.",12);
        tip.Margin=new Thickness(28,0,0,7);body.Children.Add(tip);
        int tab=initial,accessory=0;
        Action refresh=null;
        refresh=delegate {
            portrait.Source=draft.Art(false);
            for(int j=0;j<tabs.Children.Count;j++)((Button)tabs.Children[j]).Background=B(j==tab?"#DCD0FA":"#FFFFFF");
            options.Children.Clear();
            categories.Visibility=tab==3?Visibility.Visible:Visibility.Collapsed;
            if(tab==3) {
                for(int i=0;i<3;i++)((Button)categories.Children[i]).Background=B(accessory==i?"#DCD0FA":"#EEE8F7");
                dyeChip.Background=B(draft.Dye[accessory]);
            }
            int used=draft.Pattern==0?1:draft.Pattern==5?3:2;
            hint.Text=tab==2?"Нажмите на цвет, чтобы открыть палитру. Для трёх цветов выберите «Триколор».":"Цветов в этом окрасе — "+used+". Изменить их можно на вкладке «Цвета».";
            if(tab==3)hint.Text="Выберите аксессуар или нажмите «Цвет», чтобы его перекрасить.";
            if(tab==2) {
                for(int i=0;i<3;i++) {
                    int slot=i;
                    var color=Btn("",delegate {
                        draft.Fur[slot]=PickColor(draft.Fur[slot]);refresh();
                    });
                    var chip=new StackPanel();
                    chip.Children.Add(new Border {Background=B(draft.Fur[i]),Height=54,Width=86,CornerRadius=new CornerRadius(14),BorderThickness=new Thickness(1),BorderBrush=B("#2530293C")});
                    var name=T(new[]{"Основа","Рисунок","Пятна"}[i],13,true);name.HorizontalAlignment=HorizontalAlignment.Center;
                    var hex=T(draft.Fur[i],12);hex.HorizontalAlignment=HorizontalAlignment.Center;
                    chip.Children.Add(name);chip.Children.Add(hex);color.Content=chip;color.Height=120;
                    color.Background=Brushes.White; color.IsEnabled=i<used;
                    if(!color.IsEnabled)color.Opacity=.42;
                    options.Children.Add(color);
                }
                return;
            }
            string[] names=tab==0?Kitty.Breeds:tab==1?Kitty.Patterns:Kitty.Styles[accessory];
            int selected=tab==0?draft.Breed:tab==1?draft.Pattern:draft.Wear[accessory];
            for(int j=0;j<names.Length;j++) {
                int index=j;
                var example=Kitty.Parse(draft.Code);
                if(tab==0)example.Breed=j;
                else if(tab==1)example.Pattern=j;
                else example.Wear[accessory]=j;
                var button=Btn("",delegate {
                    if(tab==0)draft.Breed=index;
                    else if(tab==1)draft.Pattern=index;
                    else draft.Wear[accessory]=index;
                    portrait.Source=draft.Art(false);
                    ((Button)options.Children[selected]).Background=Brushes.White;
                    selected=index;
                    ((Button)options.Children[selected]).Background=B("#BEE9DB");
                    if(tab==1)hint.Text="Цветов в этом окрасе — "+(index==0?1:index==5?3:2)+". Изменить их можно на вкладке «Цвета».";
                });
                var stack=new StackPanel();
                stack.Children.Add(new Image {Source=example.Art(true),Height=tab==3?45:61,Width=73,Stretch=Stretch.Uniform});
                var name=T(names[j],13,true);name.HorizontalAlignment=HorizontalAlignment.Center;
                stack.Children.Add(name);button.Height=tab==3?74:96;button.Content=stack;
                button.Background=B(selected==j?"#BEE9DB":"#FFFFFF");
                options.Children.Add(button);
            }
        };
        for(int i=0;i<4;i++) {
            int choice=i;
            tabs.Children.Add(Btn(new[]{"Мордочка","Окрас","Цвета","Аксессуары"}[i],delegate {tab=choice;refresh();}));
        }
        for(int i=0;i<3;i++) {
            int slot=i;
            categories.Children.Add(Btn(new[]{"На голову","Очки","На шею"}[i],delegate {accessory=slot;refresh();}));
        }
        var dye=Btn("",delegate {
            draft.Dye[accessory]=PickColor(draft.Dye[accessory]);refresh();
        });
        var swatch=new StackPanel {Orientation=Orientation.Horizontal};
        swatch.Children.Add(dyeChip);
        swatch.Children.Add(T("Цвет",13,true));
        dye.Content=swatch;dye.Background=Brushes.White;categories.Children.Add(dye);
        var tools=new UniformGrid {Columns=2};
        var apply=Btn("Применить",delegate {draft.OnDesk=desk.IsChecked==true;app.ApplyPet(Kitty.Parse(draft.Code),true);hint.Text="Готово! Новый котик появился на наклейках и в трее.";});
        apply.Background=B("#453858");apply.Foreground=Brushes.White;
        tools.Children.Add(apply);tools.Children.Add(Btn("По умолчанию",delegate {draft=new Kitty();desk.IsChecked=true;refresh();}));
        body.Children.Add(tools);refresh();
    }
}
}
