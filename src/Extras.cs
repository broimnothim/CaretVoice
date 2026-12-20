using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading;

namespace CaretVoice;

public partial class MainWindow
{
    readonly ObservableCollection<string> recent = new();
    bool managing;
    static void Snapshot(FrameworkElement element,int w,int h,string fileName)
    {
        element.Measure(new Size(w,h));element.Arrange(new Rect(0,0,w,h));element.UpdateLayout();
        var image=new System.Windows.Media.Imaging.RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        image.Render(element);
        var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
        using var output=System.IO.File.Create(fileName);png.Save(output);
    }
    void OpenLibrary(object sender,RoutedEventArgs e)
    {
        if(phase!=0 || managing)return;
        returnToSettings=Preferences.Visibility==Visibility.Visible;
        managing=true;
        Home.Visibility=Preferences.Visibility=Footer.Visibility=Options.Visibility=Brand.Visibility=Visibility.Collapsed;
        BackHeader.Visibility=LibraryPage.Visibility=Visibility.Visible;
        PageTitle.Text="Library";
        Reveal(LibraryPage);
        var panel=new StackPanel();
        LibraryPage.Content=panel;
        LibraryPage.ScrollToTop();
        var mint=(Brush)FindResource("Accent");
        var muted=(Brush)FindResource("Muted");
        var card=new SolidColorBrush(Color.FromRgb(27,28,32));
        TextBlock Text(string text,bool heading=false)=>new(){Text=text,Foreground=heading?Foreground:muted,FontSize=heading?17:13,FontWeight=heading?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,heading?6:3,0,4)};
        Button Action(string label)=>new(){Content=label,Background=new SolidColorBrush(Color.FromRgb(39,41,46)),Foreground=mint,Padding=new Thickness(14,0,14,0),Height=36,FontSize=13};
        Border Card(UIElement content)=>new(){Child=content,Background=card,CornerRadius=new CornerRadius(16),Padding=new Thickness(18,12,18,14),Margin=new Thickness(0,0,0,14)};
        var modelsPanel=new StackPanel();
        panel.Children.Add(Card(modelsPanel));
        modelsPanel.Children.Add(Text("Speech models",true));
        modelsPanel.Children.Add(Text("Included with CaretVoice   ·   Parakeet Ultra and Bangla Zipformer"));
        var status=Text(NeedsEnglish ? "Download Parakeet V2 to use "+languages[settings.Language]+"." : "Downloads need internet. Dictation works offline.");
        status.Margin=new Thickness(0,16,0,0);
        foreach(var index in new[]{0,1})
        {
            var model=Model.All[index];
            var row=new DockPanel{Margin=new Thickness(0,16,0,0)};
            var button=Action("Download");
            DockPanel.SetDock(button,Dock.Right);
            row.Children.Add(button);
            var label=new StackPanel();
            label.Children.Add(new TextBlock{Text=model.Title,FontWeight=FontWeights.SemiBold});
            label.Children.Add(Text(index==0?"English   ·   482 MB":"Multilingual   ·   488 MB"));
            row.Children.Add(label);
            modelsPanel.Children.Add(row);
            void Update(){
                button.IsEnabled=!Library.Complete(Library.Root(models,model));
                button.Content=button.IsEnabled?"Download":"Installed";
            }
            Update();
            button.Click+=async (_,_)=>{
                if(download!=null){if(button.Content as string=="Cancel"){download.Cancel();status.Text="Canceling…";}else status.Text="Finish the current download first.";return;}
                using var cancel=new CancellationTokenSource();
                download=cancel;button.Content="Cancel";status.Text="Connecting to GitHub…";
                try{
                    await Library.Install(model.Folder,new Progress<string>(s=>{if(download==cancel)status.Text=s;}),cancel.Token);
                    RefreshModels();
                    Configure();
                    status.Text=model.Title+" is ready. Select it in Settings under Speech model.";
                }catch(OperationCanceledException){status.Text="Download canceled or timed out.";}
                catch(Exception ex){status.Text="Download failed. "+ex.Message;}
                finally{download=null;Update();}
            };
        }
        modelsPanel.Children.Add(status);
        var historyPanel=new StackPanel();
        panel.Children.Add(Card(historyPanel));
        historyPanel.Children.Add(Text("Session history",true));
        historyPanel.Children.Add(Text(settings.History?"Your last 10 transcripts are cleared when you quit.":"Enable session history in Settings under Writing."));
        var empty=Text("No transcripts yet");
        empty.HorizontalAlignment=HorizontalAlignment.Center;
        var list=new ListBox{ItemsSource=recent,Background=Brushes.Transparent,Foreground=Foreground,BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch};
        var area=new Grid{Height=132};
        area.Children.Add(list);
        area.Children.Add(empty);
        historyPanel.Children.Add(new Border{Background=Background,CornerRadius=new CornerRadius(10),Margin=new Thickness(0,10,0,14),Padding=new Thickness(8),Child=area});
        var buttons=new DockPanel();
        var clear=Action("Clear");clear.Foreground=muted;clear.IsEnabled=recent.Count>0;
        empty.Visibility=clear.IsEnabled?Visibility.Collapsed:Visibility.Visible;
        buttons.Children.Add(clear);
        var copy=Action("Copy selected");copy.HorizontalAlignment=HorizontalAlignment.Right;copy.IsEnabled=false;
        list.SelectionChanged+=(_,_)=>copy.IsEnabled=list.SelectedItem!=null;
        buttons.Children.Add(copy);
        historyPanel.Children.Add(buttons);
        clear.Click+=(_,_)=>{recent.Clear();clear.IsEnabled=false;empty.Visibility=Visibility.Visible;};
        copy.Click+=(_,_)=>{if(list.SelectedItem is string text)try{Clipboard.SetText(text);copy.Content="Copied";}catch(Exception){status.Text="Clipboard busy. Try again.";}};
    }
    private CancellationTokenSource? download;
}
