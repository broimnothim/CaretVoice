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
        managing=true;
        var panel=new StackPanel{Margin=new Thickness(22,12,22,18)};
        var dialog=new Window{Title="CaretVoice · Library",Width=Math.Min(536,SystemParameters.WorkArea.Width),Height=Math.Min(545,SystemParameters.WorkArea.Height),WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Foreground,FontFamily=FontFamily,Content=new ScrollViewer{Background=Background,Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
        var mint=(Brush)FindResource("Accent");
        var muted=(Brush)FindResource("Muted");
        var card=new SolidColorBrush(Color.FromRgb(30,35,46));
        TextBlock Text(string text,bool heading=false)=>new(){Text=text,Foreground=heading?Foreground:muted,FontSize=heading?17:13,FontWeight=heading?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,heading?14:3,0,4)};
        Button Action(string label)=>new(){Content=label,Background=card,Foreground=mint,Padding=new Thickness(14,0,14,0),Height=36};
        panel.Children.Add(Text("Speech models",true));
        panel.Children.Add(Text("Included   ·   Parakeet Ultra  /  Bangla Zipformer"));
        var status=Text("Optional models download from GitHub and run offline.");
        CancellationTokenSource? active=null;
        foreach(var index in new[]{0,1})
        {
            var model=Model.All[index];
            var row=new DockPanel{Margin=new Thickness(0,8,0,0)};
            var button=Action("Download");
            DockPanel.SetDock(button,Dock.Right);
            row.Children.Add(button);
            var label=Text(index==0?"Parakeet V2   ·   English   ·   482 MB":"Parakeet V3   ·   Multilingual   ·   488 MB");
            label.VerticalAlignment=VerticalAlignment.Center;
            row.Children.Add(label);
            panel.Children.Add(row);
            void Update(){
                button.IsEnabled=!Library.Complete(Library.Root(models,model));
                button.Content=button.IsEnabled?"Download":"Installed";
            }
            Update();
            button.Click+=async (_,_)=>{
                if(active!=null){if(button.Content as string=="Cancel"){active.Cancel();status.Text="Canceling…";}else status.Text="Finish the current download first.";return;}
                using var cancel=new CancellationTokenSource();
                active=cancel;button.Content="Cancel";status.Text="Connecting to GitHub…";
                try{
                    await Library.Install(model.Folder,new Progress<string>(s=>{if(active==cancel)status.Text=s;}),cancel.Token);
                    status.Text="Installed. Choose "+(index==0?"English":"Auto-detect")+" in Settings, then select "+model.Title+".";
                    RefreshModels();
                }catch(OperationCanceledException){status.Text="Download canceled or timed out.";}
                catch(Exception ex){status.Text="Download failed. "+ex.Message;}
                finally{active=null;Update();}
            };
        }
        panel.Children.Add(status);
        panel.Children.Add(Text("Session history",true));
        panel.Children.Add(Text(settings.History?"Last 10 transcripts · cleared on quit":"Off · enable under Settings → Writing."));
        var list=new ListBox{ItemsSource=recent,Height=120,Background=card,Foreground=Foreground,BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch};
        panel.Children.Add(list);
        var buttons=new DockPanel{Margin=new Thickness(0,14,0,0)};
        var done=Action("Done");DockPanel.SetDock(done,Dock.Right);buttons.Children.Add(done);
        var clear=Action("Clear");clear.IsEnabled=recent.Count>0;buttons.Children.Add(clear);
        var copy=Action("Copy selected");copy.Margin=new Thickness(10,0,10,0);copy.IsEnabled=false;list.SelectionChanged+=(_,_)=>copy.IsEnabled=list.SelectedItem!=null;buttons.Children.Add(copy);
        panel.Children.Add(buttons);
        clear.Click+=(_,_)=>{recent.Clear();clear.IsEnabled=false;};
        copy.Click+=(_,_)=>{if(list.SelectedItem is string text)try{Clipboard.SetText(text);}catch(Exception){status.Text="Clipboard busy. Try again.";}};
        done.Click+=(_,_)=>dialog.Close();
        dialog.Closing+=(_,args)=>{if(active!=null){args.Cancel=true;active.Cancel();status.Text="Canceling…";}};
        if(!IsLoaded){Snapshot((FrameworkElement)dialog.Content,520,478,"library.png");managing=false;return;}
        dialog.Owner=this;
        try{dialog.ShowDialog();}
        finally{managing=false;}


    }
}
