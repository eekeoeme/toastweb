using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

partial class Browser {
    class ExtensionInfo {
        public string Name,Folder,Popup,Options,Logo,Summary,Source;
        public int Version;
        public string ReleaseVersion,Access;
        public byte[] Package;
        public Release Developer;
    }
    static object Lookup(object map,string key){
        var d=map as Dictionary<string,object>;object val;
        return d!=null&&d.TryGetValue(key,out val)?val:null;
    }
    static string LocalPath(string folder,string relative){
        if(String.IsNullOrWhiteSpace(relative)||relative.Contains(":")||relative.StartsWith("\\")||relative.StartsWith("//"))return null;
        string path=Path.GetFullPath(Path.Combine(folder,relative.TrimStart('/').Replace('/','\\')));
        if(!path.StartsWith(folder.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase)||!File.Exists(path))return null;
        for(string p=path;p!=null&&!String.Equals(p,folder,StringComparison.OrdinalIgnoreCase);p=Path.GetDirectoryName(p))
            if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return null;
        return path;
    }
    static ExtensionInfo Inspect(string input){
        string path=(input??"").Trim().Trim('"');
        if(path.Length<3||!Char.IsLetter(path[0])||path[1]!=':'||(path[2]!='\\'&&path[2]!='/'))
            throw new InvalidDataException("Choose a local extension folder or its manifest.json.");
        path=Path.GetFullPath(path);
        if(String.Equals(Path.GetFileName(path),"manifest.json",StringComparison.OrdinalIgnoreCase))path=Path.GetDirectoryName(path);
        string file=LocalPath(path,"manifest.json");
        if(file==null||new FileInfo(file).Length>1024*1024)throw new InvalidDataException("Manifest missing or larger than 1 MB.");
        return InspectManifest(path,File.ReadAllText(file));
    }
    static ExtensionInfo InspectManifest(string path,string contents){
        var info=new ExtensionInfo{Folder=path,Source=contents};
        var parsed=new System.Web.Script.Serialization.JavaScriptSerializer{RecursionLimit=40}.DeserializeObject(info.Source);
        info.Name=Lookup(parsed,"name") as string;
        var version=Lookup(parsed,"manifest_version");
        if(!(version is int)||((int)version!=3&&(int)version!=2)||String.IsNullOrWhiteSpace(info.Name)||!(Lookup(parsed,"version") is string))
            throw new InvalidDataException("Expected an extension name, version and manifest_version 3 or 2.");
        info.Version=(int)version;
        info.ReleaseVersion=(string)Lookup(parsed,"version");
        info.Access=AccessSummary(parsed);
        object action=Lookup(parsed,"action")??Lookup(parsed,"browser_action")??Lookup(parsed,"page_action");
        object icon=Lookup(action,"default_icon")??Lookup(parsed,"icons");
        string logo=icon as string;
        foreach(string size in new[]{"32","38","24","48","19","16","64","128"})logo=logo??Lookup(icon,size) as string;
        info.Logo=path==null?null:LocalPath(path,logo);
        info.Popup=Lookup(action,"default_popup") as string;
        info.Options=Lookup(Lookup(parsed,"options_ui"),"page") as string??Lookup(parsed,"options_page") as string;
        var items=new List<string>();
        foreach(string k in new[]{"permissions","host_permissions","optional_permissions","optional_host_permissions","content_scripts","externally_connectable","chrome_url_overrides","devtools_page"}){
            var value=Lookup(parsed,k);
            if(value!=null)items.Add(k.Replace('_',' ')+"\n"+Json.Serialize(value));
        }
        info.Summary=items.Count>0?String.Join("\n\n",items):"No host, content script or API permissions listed.";
        if(info.Summary.Length>16000)throw new InvalidDataException("Permissions are too long for safe review.");
        return info;
    }
    static IEnumerable<string> ManifestStrings(object value){
        return (value as object[]??new object[0]).OfType<string>();
    }
    static string AccessSummary(object manifest){
        var required=ManifestStrings(Lookup(manifest,"permissions"));
        var hosts=ManifestStrings(Lookup(manifest,"host_permissions"))
            .Concat(required.Where(x=>x.Contains("://")||x=="<all_urls>"));
        foreach(var script in Lookup(manifest,"content_scripts") as object[]??new object[0]){
            var matches=ManifestStrings(Lookup(script,"matches"));
            hosts=hosts.Concat(matches);
        }
        var domains=hosts.Distinct().ToArray();
        var lines=new List<string>();
        if(domains.Contains("<all_urls>")||domains.Contains("*://*/*"))
            lines.Add("Can read or change content on all websites.");
        else if(domains.Length>0)lines.Add("Website access: "+String.Join(", ",domains));
        var apis=required.Where(x=>!x.Contains("://")&&x!="<all_urls>").ToArray();
        if(apis.Length>0)lines.Add("Browser permissions: "+String.Join(", ",apis));
        var optional=ManifestStrings(Lookup(manifest,"optional_permissions")).Concat(
            ManifestStrings(Lookup(manifest,"optional_host_permissions"))).ToArray();
        if(optional.Length>0)lines.Add("Optional access: "+String.Join(", ",optional));
        return String.Join("\n\n",lines);
    }
    static BitmapImage IconPng(string path){
        try{
            if(path==null||new FileInfo(path).Length>1024*1024)return null;
            var bytes=File.ReadAllBytes(path);
            if(bytes.Length<24||bytes[0]!=137||bytes[1]!=80||bytes[2]!=78||bytes[3]!=71)return null;
            foreach(int i in new[]{16,20})if(bytes[i]!=0||bytes[i+1]!=0||bytes[i+2]>=4)return null;
            var img=new BitmapImage();
            using(var stream=new MemoryStream(bytes,false)){
                img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelWidth=36;img.StreamSource=stream;img.EndInit();img.Freeze();
            }
            return img;
        }catch(Exception){return null;}
    }
    // Keep selection inside ToastWeb. This never asks the Windows shell to
    // load third-party preview providers or shell extensions.
    bool changing;
    string browseFolder;
    int browseTicket;
    IEnumerable<string> Folders(string start){
        return Directory.EnumerateDirectories(start).Where(entry=>{
            try{return (File.GetAttributes(entry)&(FileAttributes.Hidden|FileAttributes.ReparsePoint|FileAttributes.System))==0;}
            catch(Exception){return false;}
        }).Take(501).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase);
    }
    void BrowseFolder(string input){
        try{
            var raw=(input??"").Trim().Trim('"');
            if(raw.Length==0)raw=Root;
            if(raw.Length<3||!Char.IsLetter(raw[0])||raw[1]!=':'||(raw[2]!='\\'&&raw[2]!='/'))
                throw new IOException("Enter a full local folder path.");
            var folder=Path.GetFullPath(raw);
            if(String.Equals(Path.GetFileName(folder),"manifest.json",StringComparison.OrdinalIgnoreCase)){Review(folder);return;}
            if(!Directory.Exists(folder))throw new IOException("Folder not found. Choose another local folder.");
            browseFolder=folder;extensionMessage=null;Render();
        }catch(Exception ex){ExtensionError(ex);}
    }
    async void FolderRows(string folder){
        var ticket=++browseTicket;
        Note(folder,true);
        if(File.Exists(Path.Combine(folder,"manifest.json")))Row("Review manifest.json","→",()=>Review(folder));
        var up=Directory.GetParent(folder);
        if(up!=null)Row("Up one folder","↑",()=>BrowseFolder(up.FullName));
        Row("Choose another location","",()=>{browseFolder=null;Render();});
        try{
            string[] dirs=await Task.Run(()=>Folders(folder).ToArray());
            if(leaving||panel!="Load unpacked"||ticket!=browseTicket||browseFolder!=folder)return;
            foreach(string dir in dirs.Take(500))Row(Path.GetFileName(dir),"›",()=>BrowseFolder(dir),dir);
            if(dirs.Length>500)Note("Showing 500 folders. Paste the full path to open another.");
            if(dirs.Length==0&&!File.Exists(Path.Combine(folder,"manifest.json")))Note("This folder has no manifest.json.");
        }catch(Exception){if(panel=="Load unpacked"&&ticket==browseTicket)Note("Unable to list this folder.");}
    }
    void AllowFolderDrop(TextBox input){
        input.AllowDrop=true;
        input.PreviewDragOver+=(s,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        input.PreviewDrop+=(s,e)=>{
            e.Handled=true;
            try{
                var items=e.Data.GetData(DataFormats.FileDrop) as string[];
                if(items!=null&&items.Length==1){input.Text=items[0];Review(input.Text);}
            }catch(Exception ex){ExtensionError(ex);}
        };
    }
    int scan;
    string extensionMessage;
    ExtensionInfo pending;
    readonly Dictionary<string,ExtensionInfo> known=new Dictionary<string,ExtensionInfo>();
    Window pop;
    WebView2 popupView;
    void ExtensionError(Exception ex){
        if(leaving)return;
        extensionMessage=ex is InvalidDataException||ex is IOException?ex.Message:
           "Could not load this extension. Check its manifest, files and WebView2 compatibility. "+ex.Message;
        if(panel=="Load unpacked"||panel=="Review extension"||panel=="Extensions")Render();
        else if(!Testing)Panel("Extensions");
    }
    void Review(string input){
        try{pending=Inspect(input);extensionMessage=null;Panel("Review extension");}
        catch(Exception ex){pending=null;ExtensionError(ex);}
    }
    void ExtensionPanels(){
        if(extensionMessage!=null)Note(extensionMessage,true);
        if(panel=="Load unpacked"){
            if(browseFolder!=null){FolderRows(browseFolder);return;}
            Note("Drop an extension folder or manifest.json onto the field, paste its path, or browse. Keep the folder in place after installing.");
            var input=InputBox("Extension folder or manifest.json");
            AllowFolderDrop(input);Items.Children.Add(input);
            Row("Browse folders","…",()=>BrowseFolder(input.Text));
            foreach(string drive in Directory.GetLogicalDrives())Row("Browse "+drive,"›",()=>BrowseFolder(drive));
            Row("Review extension","→",()=>Review(input.Text));
            Row("Cancel","",()=>Panel("Extensions"));return;
        }
        if(pending==null){Note("Choose an extension first.");Row("Back","",()=>Panel("Extensions"));return;}
        var info=pending;
        Note(info.Name+"  "+info.ReleaseVersion,true);
        if(info.Developer!=null){
            Note("SHA-256 matched the GitHub release from "+info.Developer.Repo+". Updates are manual.");
        }else Note(info.Folder);
        Note("Manifest V"+info.Version+"  ·  Only install code you trust. Extensions may read or change your data on matching sites.");
        if(info.Version==2)Note("Legacy format. This runtime may reject Manifest V2. ToastWeb cannot override that decision.");
        Note("Requested access",true);
        if(String.IsNullOrEmpty(info.Access))Note(info.Summary);
        else{
            Note(info.Access);
            Items.Children.Add(new Expander{Header="Full manifest permissions",Foreground=Paint("Ink"),Margin=new Thickness(7,6,7,9),
                Content=new TextBlock{Text=info.Summary,Foreground=Paint("Muted"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(5,6,5,8)}});
        }
        var install=Primary(changing?"Installing…":"Install extension",()=>ChangeExtension(async ()=>{
            if(info.Package!=null)await InstallPackage(info);else await AddExtension(info);
        },true));
        install.IsEnabled=!changing;
        Row("Cancel","",()=>Panel("Extensions")).IsEnabled=!changing;
    }
    async Task<CoreWebView2BrowserExtension> AddExtension(ExtensionInfo reviewed){
        if(active==null||active.Core==null)throw new IOException("Wait for the browser to finish starting.");
        var current=Inspect(reviewed.Folder);
        if(current.Source!=reviewed.Source)throw new IOException("The manifest changed. Review it again before installing.");
        var ext=await active.Core.Profile.AddBrowserExtensionAsync(current.Folder);
        data.ExtensionFolders[ext.Id]=current.Folder;known[ext.Id]=current;Save();
        return ext;
    }
    async void ChangeExtension(Func<Task> change,bool installed=false){
        if(changing)return;
        changing=true;extensionMessage=null;
        if(panel=="Review extension")Render();
        try{
            ClosePopup();await change();Save();pending=null;changing=false;
            if(installed)extensionMessage="Installed. Reload existing pages to activate content scripts.";
            if(!leaving){if(panel=="Review extension")Panel("Extensions");else if(panel=="Extensions")Render();else RefreshExtensions(false);}
        }catch(Exception ex){ExtensionError(ex);}
        finally{changing=false;if(!leaving&&panel=="Review extension")Render();}
    }
    void ExtensionList(){
        if(extensionMessage!=null)Note(extensionMessage,true);
        Row("Browse Chrome Web Store","↗",()=>New(StoreHome));
        Row("Load unpacked","＋",()=>{extensionMessage=null;pending=null;browseFolder=null;Panel("Load unpacked");});
        Rule();Note("Developer builds",true);
        Note("Review selected GitHub releases. These are separate from Chrome Web Store installs.");
        foreach(var release in Releases){
            bool installed=HasRelease(release);
            Row(release.Name,installed?"Installed":release.Version,()=>ShowRelease(release)).IsEnabled=!installed&&!changing;
        }
        Rule();Note("Installed extensions",true);RefreshExtensions(true);
    }
    async void RefreshExtensions(bool show){
        if(active==null||active.Core==null){if(show)Note("Waiting for Chromium…");return;}
        int ticket=++scan;
        try{
            var list=await active.Core.Profile.GetBrowserExtensionsAsync();
            if(leaving||ticket!=scan)return;
            if(!changing){
                var orphaned=data.ExtensionFolders.Where(p=>IsPackageFolder(p.Value)&&!list.Any(x=>x.Id==p.Key)).ToList();
                foreach(var entry in orphaned){data.ExtensionFolders.Remove(entry.Key);known.Remove(entry.Key);}
                if(orphaned.Count>0){Dirty();SyncStoreBar();if(show&&panel=="Extensions"){Render();return;}}
            }
            var tools=UI<StackPanel>("ExtensionTools");tools.Children.Clear();
            show=show&&panel=="Extensions";
            foreach(var ext in list){
                string id=ext.Id,folder;ExtensionInfo info=null;
                if(!known.TryGetValue(id,out info)&&data.ExtensionFolders.TryGetValue(id,out folder)){
                    try{info=Inspect(folder);known[id]=info;}catch(Exception){info=null;}
                }
                if(ext.IsEnabled&&info!=null&&tools.Children.Count<4&&(info.Popup!=null||info.Options!=null||info.Logo!=null)){
                    var png=IconPng(info.Logo);
                    var btn=new Button{ToolTip=ext.Name+(info.Popup!=null?"":" · "+(info.Options!=null?"Options":"Manage")),Content="\uEA86",Padding=new Thickness(7)};
                    if(png!=null)btn.Content=new Image{Width=18,Height=18,Source=png};
                    btn.Click+=(s,e)=>{if(info.Popup!=null||info.Options!=null)ShowExtension(ext,info,info.Popup??info.Options);else if(panel!="Extensions")Panel("Extensions");};
                    tools.Children.Add(btn);
                }
                if(!show)continue;
                Note(ext.Name,true);
                if(data.ExtensionFolders.TryGetValue(id,out folder)&&OriginOf(folder)!=null)
                    Note("Developer build from "+OriginOf(folder).Repo+" · Manual updates");
                Note((ext.IsEnabled?"Enabled":"Disabled")+(info!=null?"  ·  MV"+info.Version:""));
                if(info!=null){
                    var view=new Expander{Header="Requested permissions",Foreground=Paint("Ink"),Margin=new Thickness(6),Content=new TextBlock{Text=info.Summary,Foreground=Paint("Muted"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(6)}};
                    Items.Children.Add(view);
                    if(ext.IsEnabled&&info.Popup!=null)Row("Open popup","↗",()=>ShowExtension(ext,info,info.Popup));
                    if(ext.IsEnabled&&info.Options!=null)Row("Options","↗",()=>ShowExtension(ext,info,info.Options));
                    if(info.Popup==null)Note("No static popup. Chrome action clicks and activeTab grants are unavailable.");
                }else Note("Load this folder again to read its manifest and toolbar settings.");
                Row(ext.IsEnabled?"Disable":"Enable","",()=>ChangeExtension(()=>ext.EnableAsync(!ext.IsEnabled)));
                Row("Remove","",()=>{
                    if(MessageBox.Show(this,"Remove "+ext.Name+"?","ToastWeb",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)
                        ChangeExtension(async ()=>{await RemoveExtension(ext);});
                });Rule();
            }
            if(show&&!list.Any())Note("No extensions installed.");
        }catch(Exception ex){if(!leaving&&show&&ticket==scan&&panel=="Extensions")Note("Could not read extensions. "+ex.Message);}
    }
    async Task RemoveExtension(CoreWebView2BrowserExtension ext){
        string id=ext.Id,folder;
        data.ExtensionFolders.TryGetValue(id,out folder);
        await ext.RemoveAsync();known.Remove(id);data.ExtensionFolders.Remove(id);SyncStoreBar();Save();
        if(IsPackageFolder(folder))await Task.Run(()=>RemovePackageFiles(folder));
    }
    void ClosePopup(){if(pop!=null)pop.Close();}
    async void ShowExtension(CoreWebView2BrowserExtension ext,ExtensionInfo info,string path){
        try{await OpenPopup(ext,info,path);}
        catch(Exception ex){ClosePopup();ExtensionError(ex);}
    }
    async Task OpenPopup(CoreWebView2BrowserExtension ext,ExtensionInfo info,string path){
        ClosePopup();
        if(!ext.IsEnabled||String.IsNullOrWhiteSpace(path))throw new IOException("This extension has no enabled popup.");
        var origin=new Uri("chrome-extension://"+ext.Id+"/");
        Uri uri;
        if(!Uri.TryCreate(origin,path,out uri)||uri.Scheme!=origin.Scheme||uri.Host!=origin.Host||uri.UserInfo!="")
            throw new InvalidDataException("The extension popup must be local to this extension.");
        var w=new Window{Owner=this,Title=ext.Name,WindowStyle=WindowStyle.None,ShowInTaskbar=false,ShowActivated=false,
            Background=Paint("Bar"),Width=path==info.Options?520:392,Height=Math.Min(534,ActualHeight-96),ResizeMode=ResizeMode.NoResize};
        var frame=new DockPanel{Margin=new Thickness(10)};
        var title=new DockPanel{Margin=new Thickness(8,1,2,8)};
        var close=new Button{Content="×",FontFamily=new FontFamily("Segoe UI"),ToolTip="Close"};
        close.Click+=(s,e)=>w.Close();DockPanel.SetDock(close,Dock.Right);title.Children.Add(close);
        if(path!=info.Options&&!String.IsNullOrEmpty(info.Options)){
            var opts=new Button{Content="Settings",FontFamily=new FontFamily("Segoe UI"),FontSize=12,ToolTip="Open extension settings"};
            opts.Click+=(s,e)=>ShowExtension(ext,info,info.Options);
            DockPanel.SetDock(opts,Dock.Right);title.Children.Add(opts);
        }
        title.Children.Add(new TextBlock{Text=ext.Name,TextTrimming=TextTrimming.CharacterEllipsis,Foreground=Paint("Ink"),VerticalAlignment=VerticalAlignment.Center,FontWeight=FontWeights.SemiBold});
        DockPanel.SetDock(title,Dock.Top);frame.Children.Add(title);
        var view=new WebView2();frame.Children.Add(view);w.Content=frame;
        foreach(System.Collections.DictionaryEntry pair in shell.Resources)w.Resources[pair.Key]=pair.Value;
        var anchor=PointToScreen(new Point(ActualWidth-14,96));
        anchor=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(anchor);
        w.Left=anchor.X-w.Width;w.Top=anchor.Y;
        w.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)w.Close();};
        w.Closed+=(s,e)=>{if(pop==w){pop=null;popupView=null;}view.Dispose();};
        w.Deactivated+=(s,e)=>{if(!Testing&&pop==w)w.Close();};
        w.SourceInitialized+=(s,e)=>RoundWindow(w,22);
        pop=w;popupView=view;w.Show();
        await view.EnsureCoreWebView2Async(env);if(w!=pop)return;
        var c=view.CoreWebView2;
        c.Settings.AreHostObjectsAllowed=false;c.Settings.IsWebMessageEnabled=false;
        c.NavigationStarting+=(s,e)=>{
            Uri next;
            if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out next)||next.Scheme!=origin.Scheme||next.Host!=origin.Host){
                e.Cancel=true;if(e.IsUserInitiated&&Web(e.Uri)!=null){string link=e.Uri;Dispatcher.BeginInvoke(new Action(()=>New(link)));}
            }
        };
        c.NewWindowRequested+=(s,e)=>{e.Handled=true;if(e.IsUserInitiated&&Web(e.Uri)!=null){string link=e.Uri;Dispatcher.BeginInvoke(new Action(()=>New(link)));}};
        c.WindowCloseRequested+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{if(pop==w)w.Close();}));
        c.NavigationCompleted+=(s,e)=>{
            if(e.IsSuccess&&pop==w&&!Testing)Dispatcher.BeginInvoke(new Action(()=>{if(pop==w)w.Activate();}));
            if(!e.IsSuccess&&pop==w&&e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled)
            Dispatcher.BeginInvoke(new Action(()=>{if(pop==w){ClosePopup();ExtensionError(new IOException("WebView2 could not display this extension page."));}}));};
        c.Navigate(uri.AbsoluteUri);
    }
}
