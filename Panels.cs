using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

partial class Browser {
    string panel;
    List<CoreWebView2DownloadOperation> jobs=new List<CoreWebView2DownloadOperation>();
    DispatcherTimer progressTimer;
    StackPanel Items{get{return UI<StackPanel>(panel=="ToastWeb"?"MenuRows":"Contents");}}
    void HidePanel(){
        panel=null;UI<System.Windows.Controls.Primitives.Popup>("Flyout").IsOpen=false;UI<Border>("Drawer").Visibility=Visibility.Collapsed;
        if(progressTimer!=null)progressTimer.Stop();
    }
    void Note(string text,bool strong=false){
        Items.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(7,9,6,7),
            FontSize=strong?14:13,FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,
            Foreground=Paint(strong?"Ink":"Muted")});
    }
    void Rule(){Items.Children.Add(new Border{Height=1,Background=Paint("Line"),Margin=new Thickness(5,10,5,10)});}
    Button Row(string text,string hint,Action action,string tip=null){
        var line=new DockPanel();
        var label=new TextBlock{Text=hint,Foreground=Paint("Muted"),FontSize=12,Margin=new Thickness(9,2,0,0)};
        DockPanel.SetDock(label,Dock.Right);line.Children.Add(label);
        if(panel=="ToastWeb"){
            var glyphs=new Dictionary<string,string>{{"New tab","\uE710"},{"Bookmarks","\uE734"},{"History","\uE81C"},{"Downloads","\uE896"},{"ToasterShield","\uEA18"},{"Extensions","\uEA86"},{"Settings","\uE713"},{"Full screen","\uE740"},{"Exit","\uE8BB"}};
            if(glyphs.ContainsKey(text))line.Children.Add(new TextBlock{Text=glyphs[text],FontSize=15,FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),Width=30,VerticalAlignment=VerticalAlignment.Center,Foreground=Paint(text=="ToasterShield"?"Accent":"Muted")});
        }
        line.Children.Add(new TextBlock{Text=text,TextTrimming=TextTrimming.CharacterEllipsis});
        var b=new Button{Content=line,FontFamily=new FontFamily("Segoe UI"),FontSize=14,HorizontalContentAlignment=HorizontalAlignment.Stretch,
            Padding=new Thickness(11,10,11,10),ToolTip=tip};
        b.Click+=(s,e)=>action();Items.Children.Add(b);return b;
    }
    void Switch(string text,bool on,Action change){
        var button=Row(text,"",()=>{change();Dirty();UpdateUI();Render();});
        var track=new Border{Background=Paint(on?"Accent":"Line"),CornerRadius=new CornerRadius(11),Width=37,Height=21,
            Child=new Border{Width=15,Height=15,CornerRadius=new CornerRadius(8),HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left,
                Margin=new Thickness(3),Background=on?Paint("Bar"):Paint("Muted")}};
        var row=(DockPanel)button.Content;
        DockPanel.SetDock(track,Dock.Right);row.Children.Insert(0,track);
        System.Windows.Automation.AutomationProperties.SetName(button,text+(on?" on":" off"));
    }
    void Panel(string which){
        if(active==null)return;
        if(which==panel){HidePanel();return;}
        Fullscreen(false);HidePanel();panel=which;
        if(which=="ToastWeb"){
            var fly=UI<System.Windows.Controls.Primitives.Popup>("Flyout");
            if(fly.PlacementTarget==null)fly.PlacementTarget=B("More");
            fly.IsOpen=true;
        }else{
            var drawer=UI<Border>("Drawer");drawer.Visibility=Visibility.Visible;
            var shift=new TranslateTransform(0,0);drawer.RenderTransform=shift;
            if(SystemParameters.ClientAreaAnimation)shift.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(20,0,TimeSpan.FromMilliseconds(180)){DecelerationRatio=.8});
        }
        UI<ScrollViewer>("PanelScroll").ScrollToTop();
        Items.BeginAnimation(OpacityProperty,new DoubleAnimation(.2,1,TimeSpan.FromMilliseconds(170)));
        Render();
    }
    void Render(){
        if(panel==null)return;
        if(progressTimer!=null)progressTimer.Stop();
        Items.Children.Clear();
        UI<TextBlock>("Heading").Text=panel;
        switch(panel){
        case "Load unpacked":case "Review extension":ExtensionPanels();break;
        case "Tab recovery":
            Note("Chromium stopped this tab twice. The other tabs are still available.");
            Row("Retry page","",()=>Retry(active));Row("Go home","",()=>{active.Url=Start;Retry(active);});break;
        case "Recovery":
            Note("ToastWeb did not close normally. Restored pages stay asleep until you select them.");
            Row("Continue","",HidePanel);Row("Manage extensions","",()=>Panel("Extensions"));break;
        case "ToastWeb":
            Row("New tab","Ctrl+T",()=>New(Start));
            Row("Bookmarks","Ctrl+B",()=>Panel("Bookmarks"));
            Row("History","Ctrl+H",()=>Panel("History"));
            Row("Downloads","Ctrl+J",()=>Panel("Downloads"));
            Rule();
            Row("ToasterShield",data.Shield?"On":"Off",()=>Panel("ToasterShield"));
            Row("Extensions","",()=>Panel("Extensions"));
            Row("Settings","Ctrl+,",()=>Panel("Settings"));
            Rule();
            Row("Full screen","F11",()=>Fullscreen(true));
            Row("Exit","Alt+F4",Close);
            break;
        case "Settings":
            Note("Appearance",true);
            Switch("Light theme",data.Light,()=>{data.Light=!data.Light;Theme();});
            Switch("Restore previous session",data.Restore,()=>data.Restore=!data.Restore);
            Switch("Memory saver",data.Saver,()=>{data.Saver=!data.Saver;foreach(var t in tabs)Memory(t,t!=active);});
            Note("Restored pages load on selection. After five minutes, idle tabs can sleep. Playing audio and downloads keep tabs awake.");
            Rule();Note("ToasterSearch",true);
            foreach(var name in new[]{"Brave","Google","Bing"}){
                string id=name.ToLowerInvariant();
                Row(name+" Search",data.Engine==id?"Selected":"",()=>{
                    data.Engine=id;Dirty();Render();
                    foreach(var t in tabs)if(t.Core!=null&&t.Url==Start)t.Core.Reload();
                });
            }
            Rule();
            Switch("Block ads and trackers",data.Shield,()=>{data.Shield=!data.Shield;ReloadSite();});
            FilterControls();
            Row("Clear browsing data","",ClearData);
            Note("ToastWeb 1.1.0  ·  x64\nChromium via WebView2 "+env.BrowserVersionString);
            break;
        case "ToasterShield":
            string host=Host(active.Url);
            Note(host,true);Note(active.Url);
            counts=new TextBlock{Foreground=Paint("Accent"),Margin=new Thickness(7,9,4,7),TextWrapping=TextWrapping.Wrap};Items.Children.Add(counts);UpdateCounts();
            if(data.Shield&&host!=""){
                Switch("Protection for this site",!data.Exceptions.Contains(host),()=>{
                    if(!data.Exceptions.Remove(host))data.Exceptions.Add(host);ReloadSite();
                });
            }else Note("Turn on blocking in Settings to use site controls.");
            Note("Network filtering and cosmetic hiding are separate. Hidden elements do not count as blocked requests.");
            FilterControls();
            Row("Open settings","",()=>Panel("Settings"));
            if(data.Exceptions.Count>0){Rule();Note("Allowed sites",true);}
            foreach(string item in data.Exceptions.ToArray())Row(item,"Protect",()=>{data.Exceptions.Remove(item);Dirty();UpdateUI();Render();if(item==host)ReloadSite();});
            break;
        case "Bookmarks":
        case "History":
            bool saved=panel=="Bookmarks";
            var source=saved?data.Saved:data.History;
            if(saved)Row(source.Any(v=>v.Url==active.Url)?"Remove current bookmark":"Bookmark this page","Ctrl+D",Bookmark);
            else if(source.Count>0)Row("Clear history","",ClearHistory);
            if(source.Count==0)Note(saved?"Press Ctrl+D to save your first page.":"No pages visited yet.");
            else{
                Rule();var input=InputBox("Filter by page or address");
                Note("Filter by page or address");Items.Children.Add(input);
                int keep=Items.Children.Count;
                Action list=()=>{
                    Items.Children.RemoveRange(keep,Items.Children.Count-keep);
                    var matches=source.Where(v=>((v.Title??"")+" "+v.Url).IndexOf(input.Text,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
                    int index=0;
                    Action more=null;more=()=>{
                        foreach(var visit in matches.Skip(index).Take(50)){
                            Row(String.IsNullOrWhiteSpace(visit.Title)?Host(visit.Url):visit.Title,saved?Host(visit.Url):visit.Date,()=>Go(visit.Url),visit.Url);
                            index++;
                        }
                        if(index<matches.Length)Row("Show more","",()=>{Items.Children.RemoveAt(Items.Children.Count-1);more();});
                    };
                    more();
                };
                input.TextChanged+=(s,e)=>list();list();
            }
            break;
        case "Downloads":DownloadList();break;
        case "Extensions":ExtensionList();break;
        }
    }
    void ReloadSite(){
        foreach(var t in tabs)if(t.Core!=null&&!t.Closed){if(t==active)t.Core.Reload();else SyncCosmetics(t);}
    }
    void ClearBackup(){if(File.Exists(StatePath+".prev"))File.Delete(StatePath+".prev");}
    void Bookmark(){
        if(active==null||Web(active.Url)==null)return;
        if(data.Saved.RemoveAll(i=>i.Url==active.Url)==0)data.Saved.Insert(0,new Visit(active.Url,active.Caption.Text));
        Dirty();UpdateUI();if(panel=="Bookmarks")Render();
    }
    async void ClearHistory(){
        if(active.Core==null||MessageBox.Show("Clear browsing history? Open tabs and bookmarks will stay.","ToastWeb",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
        try{await active.Core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.BrowsingHistory);
            data.History.Clear();closedTabs.Clear();Save();ClearBackup();Render();}
        catch(Exception e){MessageBox.Show(e.Message,"Could not clear history");}
    }
    async void ClearData(){
        if(active.Core==null||MessageBox.Show("Clear history, cookies, cached files and website storage? This signs you out and resets ToastNet shortcuts. Open tabs and bookmarks stay.","ToastWeb",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
        try{
            await active.Core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.BrowsingHistory|CoreWebView2BrowsingDataKinds.AllSite|CoreWebView2BrowsingDataKinds.DiskCache|CoreWebView2BrowsingDataKinds.DownloadHistory);
            data.History.Clear();closedTabs.Clear();jobs.RemoveAll(j=>j.State!=CoreWebView2DownloadState.InProgress);Save();ClearBackup();
            MessageBox.Show("Browsing data cleared.","ToastWeb");
        }catch(Exception ex){MessageBox.Show(ex.Message,"Could not clear data");}
    }
    void Download(CoreWebView2DownloadStartingEventArgs e){
        if(Testing){e.ResultFilePath=DownloadTestPath;e.Handled=true;}
        var job=e.DownloadOperation;jobs.Insert(0,job);if(Testing)Log("Download started "+job.State);
        job.StateChanged+=(s,a)=>{if(Testing)Log("Download "+job.State+" "+job.InterruptReason);if(!leaving&&panel=="Downloads")Dispatcher.BeginInvoke(new Action(Render));};
        if(panel=="Downloads")Dispatcher.BeginInvoke(new Action(Render));
    }
    void DownloadList(){
        Note("This session",true);
        if(jobs.Count==0)Note("No downloads yet.");
        var updates=new List<Action>();
        foreach(var job in jobs){
            string file=job.ResultFilePath;
            Note(Path.GetFileName(file),true);
            var info=new TextBlock{Foreground=Paint("Muted"),Margin=new Thickness(7,0,4,4)};Items.Children.Add(info);
            Action show=()=>info.Text=job.State+"  ·  "+(job.BytesReceived/1024.0).ToString("N1")+" KB";
            show();
            if(job.State==CoreWebView2DownloadState.InProgress){
                updates.Add(show);
                Row("Pause","",()=>job.Pause());
                Row("Cancel download","",()=>job.Cancel());
            }else if(job.State==CoreWebView2DownloadState.Completed){
                Row("Show in folder","",()=>{if(File.Exists(file))Process.Start("explorer.exe","/select,\""+file+"\"");});
            }else {Note(job.InterruptReason.ToString());if(job.CanResume)Row("Resume","",()=>job.Resume());}
            Rule();
        }
        if(updates.Count>0){
            progressTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
            progressTimer.Tick+=(s,e)=>updates.ForEach(a=>a());progressTimer.Start();
        }
        Row("Open Downloads folder","",()=>Process.Start("explorer.exe","shell:Downloads"));
    }
}
