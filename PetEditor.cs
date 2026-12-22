using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Forms=System.Windows.Forms;
namespace StickyKitty {
partial class PanelWindow {
    Button petTab;
    public void EditPet() {
        SelectTab(false);settings.Background=B("#ECE9E4");petTab.Background=B("#DCD0FA");
        var draft=Kitty.Parse(app.Pet.Code);
        var portrait=new Image {Height=122,Stretch=Stretch.Uniform,Margin=new Thickness(0,8,0,9)};
        var top=new Border {Background=B("#FFF1D4"),CornerRadius=new CornerRadius(18),Child=portrait,Margin=new Thickness(3,0,3,6)};
        body.Children.Add(top);
        var tabs=new UniformGrid {Columns=3};body.Children.Add(tabs);
        var options=new UniformGrid {Columns=3,Margin=new Thickness(0,4,0,4)};
        body.Children.Add(options);
        var hint=T("",13);hint.Margin=new Thickness(7,3,5,8);body.Children.Add(hint);
        int tab=0;
        Action refresh=null;
        refresh=delegate {
            portrait.Source=draft.Art(false);
            for(int j=0;j<tabs.Children.Count;j++)((Button)tabs.Children[j]).Background=B(j==tab?"#DCD0FA":"#FFFFFF");
            options.Children.Clear();
            int used=draft.Pattern==0?1:draft.Pattern==5?3:2;
            hint.Text=tab==2?"Нажмите на цвет, чтобы открыть палитру. Для трёх цветов выберите «Триколор».":"Цветов в этом окрасе — "+used+". Изменить их можно на вкладке «Цвета».";
            if(tab==2) {
                for(int i=0;i<3;i++) {
                    int slot=i;
                    var color=Btn("",delegate {
                        using(var dialog=new Forms.ColorDialog {FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(draft.Fur[slot])}) {
                            if(dialog.ShowDialog()!=Forms.DialogResult.OK)return;
                            draft.Fur[slot]="#"+dialog.Color.R.ToString("X2")+dialog.Color.G.ToString("X2")+dialog.Color.B.ToString("X2");
                            refresh();
                        }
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
            for(int j=0;j<6;j++) {
                int index=j;
                var example=Kitty.Parse(draft.Code);
                if(tab==0)example.Breed=j;else example.Pattern=j;
                var button=Btn("",delegate {if(tab==0)draft.Breed=index;else draft.Pattern=index;refresh();});
                var stack=new StackPanel();
                stack.Children.Add(new Image {Source=example.Art(true),Height=61,Width=73,Stretch=Stretch.Uniform});
                var name=T((tab==0?Kitty.Breeds:Kitty.Patterns)[j],13,true);name.HorizontalAlignment=HorizontalAlignment.Center;
                stack.Children.Add(name);button.Height=96;button.Content=stack;
                button.Background=B((tab==0?draft.Breed:draft.Pattern)==j?"#BEE9DB":"#FFFFFF");
                options.Children.Add(button);
            }
        };
        for(int i=0;i<3;i++) {
            int choice=i;
            tabs.Children.Add(Btn(new[]{"Мордочка","Окрас","Цвета"}[i],delegate {tab=choice;refresh();}));
        }
        var tools=new UniformGrid {Columns=2};
        var apply=Btn("Применить",delegate {app.ApplyPet(Kitty.Parse(draft.Code),true);hint.Text="Готово! Новый котик появился на наклейках и в трее.";});
        apply.Background=B("#453858");apply.Foreground=Brushes.White;
        tools.Children.Add(apply);tools.Children.Add(Btn("По умолчанию",delegate {draft=new Kitty();refresh();}));
        body.Children.Add(tools);refresh();
    }
}
}
