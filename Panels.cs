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
    StackPanel Items{get{return UI<StackPanel>("Contents");}}
    void HidePanel(){
        panel=null;UI<Border>("Drawer").Visibility=Visibility.Collapsed;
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
        line.Children.Add(new TextBlock{Text=text,TextTrimming=TextTrimming.CharacterEllipsis});
        var b=new Button{Content=line,FontFamily=new FontFamily("Segoe UI"),FontSize=14,HorizontalContentAlignment=HorizontalAlignment.Stretch,
            Padding=new Thickness(8,10,8,10),ToolTip=tip};
        b.Click+=(s,e)=>action();Items.Children.Add(b);return b;
    }
    void Switch(string text,bool on,Action change){
        Row(text,on?"On  ●":"Off  ○",()=>{change();Dirty();UpdateUI();Render();});
    }
    void Panel(string which){
        if(active==null)return;
        if(which==panel){HidePanel();return;}
        Fullscreen(false);panel=which;
        UI<Border>("Drawer").Visibility=Visibility.Visible;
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
            Note("Restored tabs load when selected. Memory saver asks Chromium to reduce memory use in background tabs.");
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
            Row("Clear browsing data","",ClearData);
            Note("ToastWeb 0.1.0  ·  x64\nChromium via WebView2 "+env.BrowserVersionString);
            break;
        case "ToasterShield":
            string host=Host(active.Url);
            Note(host,true);Note(active.Url);
            Note(active.Count+" requests blocked on this page.");
            if(data.Shield&&host!=""){
                Switch("Protection for this site",!data.Exceptions.Contains(host),()=>{
                    if(!data.Exceptions.Remove(host))data.Exceptions.Add(host);ReloadSite();
                });
            }else Note("Turn on blocking in Settings to use site controls.");
            Note("Blocks known ad and tracking hosts. Some ads served by the site itself can still appear.");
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
                Rule();var input=new TextBox{FontSize=14,Padding=new Thickness(9,7,9,7),Background=Paint("Field"),Foreground=Paint("Ink"),BorderBrush=Paint("Line"),ToolTip="Filter by page or address"};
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
    void ReloadSite(){if(active.Core!=null)active.Core.Reload();}
    void Bookmark(){
        if(active==null||Web(active.Url)==null)return;
        if(data.Saved.RemoveAll(i=>i.Url==active.Url)==0)data.Saved.Insert(0,new Visit(active.Url,active.Caption.Text));
        Dirty();UpdateUI();if(panel=="Bookmarks")Render();
    }
    async void ClearHistory(){
        if(active.Core==null||MessageBox.Show("Clear browsing history? Open tabs and bookmarks will stay.","ToastWeb",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
        try{await active.Core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.BrowsingHistory);
            data.History.Clear();closedTabs.Clear();Save();Render();}
        catch(Exception e){MessageBox.Show(e.Message,"Could not clear history");}
    }
    async void ClearData(){
        if(active.Core==null||MessageBox.Show("Clear history, cookies, cached files and website storage? This signs you out and resets ToastNet shortcuts. Open tabs and bookmarks stay.","ToastWeb",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
        try{
            await active.Core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.BrowsingHistory|CoreWebView2BrowsingDataKinds.AllSite|CoreWebView2BrowsingDataKinds.DiskCache|CoreWebView2BrowsingDataKinds.DownloadHistory);
            data.History.Clear();closedTabs.Clear();jobs.RemoveAll(j=>j.State!=CoreWebView2DownloadState.InProgress);Save();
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
    async void ExtensionList(){
        Note("Chromium extensions",true);
        Note("Use a trusted unpacked extension folder. Keep the folder in place. Toolbar pop-ups and direct Chrome Web Store installation are unavailable.");
        if(active.Core==null){Note("Wait for the tab to load, then reopen this panel.");return;}
        Row("Load unpacked extension","＋",Install);
        Rule();
        try{
            var extensions=await active.Core.Profile.GetBrowserExtensionsAsync();
            if(panel!="Extensions")return;
            foreach(var ext in extensions){
                Note(ext.Name,true);
                Row(ext.IsEnabled?"Disable":"Enable","",async ()=>{
                    try{await ext.EnableAsync(!ext.IsEnabled);Render();}catch(Exception ex){MessageBox.Show(ex.Message);}
                });
                Row("Remove","",async ()=>{
                    if(MessageBox.Show("Remove "+ext.Name+"?","ToastWeb",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                    try{await ext.RemoveAsync();Render();}catch(Exception ex){MessageBox.Show(ex.Message);}
                });
                Rule();
            }
            if(!extensions.Any())Note("No extensions installed.");
        }catch(Exception e){Note(e.Message);}
    }
    async void Install(){
        var picker=new Microsoft.Win32.OpenFileDialog{Title="Select the unpacked extension's manifest.json",Filter="Extension manifest|manifest.json"};
        if(picker.ShowDialog(this)!=true)return;
        try{
            string path=Path.GetDirectoryName(picker.FileName);
            string manifest=File.ReadAllText(Path.Combine(path,"manifest.json"));
            var doc=Json.Deserialize<Dictionary<string,object>>(manifest);
            var permissions=new[]{"permissions","host_permissions","content_scripts"}.Where(doc.ContainsKey).Select(k=>k+"  "+Json.Serialize(doc[k]));
            string details=String.Join("\n",permissions);
            if(details.Length>650)details=details.Substring(0,650)+"… (review the full manifest before installing)";
            if(MessageBox.Show("Install "+doc["name"]+" from "+path+"?\n\nExtensions can read or change data on sites you visit. Only install code you trust.\n\n"+details,
               "ToastWeb extensions",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            await active.Core.Profile.AddBrowserExtensionAsync(path);Render();
        }catch(Exception ex){MessageBox.Show(ex.Message,"Extension installation failed");}
    }
}
