using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using Microsoft.Win32;
using HtmlAgilityPack;

partial class Browser {
    static readonly string[] Imports={"Bookmarks","History","Saved logins"};
    static readonly string[] Browsers={"Google Chrome","Microsoft Edge","Mozilla Firefox","Brave","Vivaldi","Opera","Opera GX","Chromium","LibreWolf","Waterfox","Zen"};
    static readonly string[] Executables={"chrome.exe","msedge.exe","firefox.exe","brave.exe","vivaldi.exe","opera.exe","opera.exe","chrome.exe","librewolf.exe","waterfox.exe","zen.exe"};
    static readonly string[] RelativeApps={@"Google\Chrome\Application\chrome.exe",@"Microsoft\Edge\Application\msedge.exe",@"Mozilla Firefox\firefox.exe",@"BraveSoftware\Brave-Browser\Application\brave.exe",@"Vivaldi\Application\vivaldi.exe",@"Opera\launcher.exe",@"Opera GX\launcher.exe",@"Chromium\Application\chrome.exe",@"LibreWolf\librewolf.exe",@"Waterfox\waterfox.exe",@"Zen Browser\zen.exe"};
    static readonly string[] Tokens={"google chrome","microsoft edge","firefox","brave","vivaldi","opera stable","opera gx","chromium","librewolf","waterfox","zen browser"};
    static List<string> Installed(){
        var found=new HashSet<string>();
        var roots=new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs")};
        for(int i=0;i<Browsers.Length;i++){
            if(roots.Any(root=>root!=""&&File.Exists(Path.Combine(root,RelativeApps[i]))))found.Add(Browsers[i]);
        }
        foreach(var hive in new[]{RegistryHive.LocalMachine,RegistryHive.CurrentUser})
        foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32}){
            try{
                using(var key=RegistryKey.OpenBaseKey(hive,view)){
                    using(var menu=key.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet")){
                        if(menu!=null)foreach(var sub in menu.GetSubKeyNames())using(var entry=menu.OpenSubKey(sub)){
                            if(entry==null)continue;
                            string label=(Convert.ToString(entry.GetValue(""))+" "+sub).ToLowerInvariant();
                            for(int i=0;i<Tokens.Length;i++)if(label.Contains(Tokens[i]))found.Add(Browsers[i]);
                        }
                    }
                    for(int i=0;i<Browsers.Length;i++)using(var app=key.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\"+Executables[i])){
                        if(app==null)continue;
                        string path=Convert.ToString(app.GetValue("")).Trim('"');
                        if(path.IndexOf('\\')!=2||!File.Exists(path))continue;
                        if(Executables[i]=="chrome.exe"){found.Add(path.ToLowerInvariant().Contains("chromium")?"Chromium":"Google Chrome");continue;}
                        if(Executables[i]=="opera.exe"){found.Add(path.ToLowerInvariant().Contains("opera gx")?"Opera GX":"Opera");continue;}
                        found.Add(Browsers[i]);
                    }
                }
            }catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}catch(IOException){}
        }
        return Browsers.Where(found.Contains).ToList();
    }
    static string LocalFile(string input){
        string name=(input??"").Trim().Trim('"').Replace('/','\\');
        if(name.Length<3||!Char.IsLetter(name[0])||name[1]!=':'||name[2]!='\\'||name.IndexOf(':',2)>=0)throw new InvalidDataException();
        string full=Path.GetFullPath(name);
        if(new DriveInfo(Path.GetPathRoot(full)).DriveType==DriveType.Network)throw new InvalidDataException();
        return full;
    }
    static string Picked(string value,string[] extensions,long limit){
        string name=LocalFile(value);
        var f=new FileInfo(name);
        if(!extensions.Contains(f.Extension.ToLowerInvariant())||!f.Exists||f.Length<1||f.Length>limit||(f.Attributes&FileAttributes.ReparsePoint)!=0)
            throw new InvalidDataException();
        return name;
    }
    class Preview {
        public List<Visit> Entries=new List<Visit>();
        public int Duplicate,Skipped;
        public void Add(string url,string text,HashSet<string> seen,int max){
            if(String.IsNullOrWhiteSpace(url)||url.Length>8192||url.Any(Char.IsControl)){Skipped++;return;}
            var u=Web(url.Trim());
            if(u==null||u.HostNameType==UriHostNameType.Unknown){Skipped++;return;}
            if(!seen.Add(u.AbsoluteUri)){Duplicate++;return;}
            if(Entries.Count>=max){Skipped++;return;}
            string label=String.IsNullOrWhiteSpace(text)?u.IdnHost:text.Trim();
            Entries.Add(new Visit(u.AbsoluteUri,label.Substring(0,Math.Min(label.Length,180))){Date="Imported"});
        }
    }
    static Preview ReadExport(string file,int kind,Visit[] old){
        var seen=new HashSet<string>(StringComparer.Ordinal);
        foreach(var i in old){var uri=Web(i.Url);if(uri!=null)seen.Add(uri.AbsoluteUri);}
        var result=new Preview();
        if(kind==0){
            string path=Picked(file,new[]{".html",".htm"},16*1024*1024);
            var html=new HtmlDocument{OptionMaxNestedChildNodes=128};
            html.LoadHtml(File.ReadAllText(path));
            var nodes=html.DocumentNode.SelectNodes("//a[@href]");
            if(nodes==null)throw new InvalidDataException();
            foreach(var n in nodes)
                result.Add(WebUtility.HtmlDecode(n.GetAttributeValue("href","")),WebUtility.HtmlDecode(n.InnerText),seen,Math.Max(0,10000-old.Length));
        }else if(kind==1){
            string path=Picked(file,new[]{".json"},16*1024*1024);
            var doc=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=17000000,RecursionLimit=32}.DeserializeObject(File.ReadAllText(path));
            var rows=(Lookup(doc,"Browser History")??Lookup(doc,"history")??doc) as object[];
            if(rows==null)throw new InvalidDataException();
            foreach(var row in rows)
                result.Add(Lookup(row,"url") as string,Lookup(row,"title") as string,seen,Math.Max(0,1500-old.Length));
        }else throw new InvalidDataException();
        return result;
    }
    List<string> installed;
    string source,importNotice;
    int kind;
    Preview preview;
    TextBox exportPath;
    string folderView,chosenFile;
    void BrowseExports(string folder){
        try{
            folderView=LocalFile(folder);chosenFile=null;importNotice=null;ShowSection();
        }catch(Exception){folderView=null;importNotice="Choose a local folder on this computer.";ShowSection();}
    }
    async void BrowsePage(string folder,int ticket){
        Card("Choose an export");
        Note(folder);
        Row("Return to import","‹",()=>{folderView=null;ShowSection();});
        var parent=Directory.GetParent(folder);
        if(parent!=null)Row("Parent folder","↑",()=>BrowseExports(parent.FullName));
        try{
            string[] suffixes=kind==0?new[]{".htm",".html"}:kind==1?new[]{".json"}:new[]{".csv"};
            var entries=await Task.Run(()=>new DirectoryInfo(folder).EnumerateFileSystemInfos()
                .Where(f=>(f.Attributes&(FileAttributes.Hidden|FileAttributes.System|FileAttributes.ReparsePoint))==0)
                .Where(f=>f is DirectoryInfo||suffixes.Contains(f.Extension.ToLowerInvariant()))
                .Take(501).OrderBy(f=>f is DirectoryInfo).ThenBy(f=>f.Name,StringComparer.OrdinalIgnoreCase).ToArray());
            if(sectionToken!=ticket||leaving)return;
            if(entries.Length==0)Note("No matching files here.");
            foreach(var f in entries.Take(500)){
                if(f is DirectoryInfo)Row(f.Name,"Folder   ›",()=>BrowseExports(f.FullName));
                else Row(f.Name,"Select",()=>{chosenFile=f.FullName;folderView=null;ShowSection();});
            }
            if(entries.Length>500)Note("Only the first 500 items are shown. You can paste the full path on the import page.");
        }catch(Exception){if(ticket==sectionToken)Note("Unable to list this folder. Choose a different location.");}
    }
    void ResetImport(){
        folderView=chosenFile=null;exportPath=null;preview=null;source=null;importNotice=null;kind=0;
    }
    void ChooseSource(string name){
        source=name;folderView=chosenFile=null;preview=null;importNotice=null;ShowSection();
    }
    void ImportPage(){
        if(folderView!=null){BrowsePage(folderView,sectionToken);return;}
        if(installed==null)installed=Installed();
        if(source==null){
            Card("Import from previous browser");
            Note("Choose where you’re moving from. ToastWeb checks Windows app registrations and installation folders. It reads only the export you select.");
            if(installed.Count>0){
                foreach(var item in installed)Row(item,"Detected   ›",()=>ChooseSource(item));
            }else Note("No registered browser detected. You can still choose your browser below.");
            Row("Check again","↻",()=>{installed=null;ShowSection();});
            Card("Other sources");
            foreach(var item in Browsers.Where(n=>!installed.Contains(n)))Row(item,"›",()=>ChooseSource(item));
            Row("Another browser","›",()=>ChooseSource("Another browser"));return;
        }
        Card("From "+source);Row("Change browser","‹",()=>ChooseSource(null));
        Choices(Imports,kind,i=>{kind=i;chosenFile=null;preview=null;importNotice=null;});
        bool firefox=source=="Mozilla Firefox"||source=="LibreWolf"||source=="Waterfox"||source=="Zen";
        if(kind==0){
            Note(firefox?"In the browser’s Bookmarks library, choose Import and Backup, then Export Bookmarks to HTML.":
                source=="Microsoft Edge"?"In Favourites, open More options and select Export favourites. Save the HTML file.":"In the browser’s bookmark manager, export bookmarks to HTML.");
            Note("Web links are merged into Bookmarks. Existing entries stay in place. Folders are flattened.");
        }else if(kind==1){
            Note("Use an exported BrowserHistory.json from Google Takeout, or a JSON list with url and title fields. Some browsers do not offer a history export.");
            Note("Existing history is kept. Imported links are labelled Imported. ToastWeb keeps up to 1,500 entries.");
        }else{
            Note("Choose a CSV you exported yourself from the browser’s password manager. Supported columns are url, username and password. You will need to sign in again.");
            Note("A CSV is readable by anyone with the file. Keep it local. Never share it in chat. Remove it once you’ve verified the import.");
        }
        if(importNotice!=null){
            Card("Import status");Note(importNotice);
            if(importNotice.StartsWith("Added ")){
                Primary(kind==2?"View imported logins":"Open "+Imports[kind].ToLowerInvariant(),()=>{if(kind==2)Preferences("Passwords");else Panel(Imports[kind]);});
                Row("Import another file","",()=>{importNotice=null;ShowSection();});return;
            }
        }
        if(preview!=null){
            Card("Review before importing");
            Note(preview.Entries.Count+" new   ·   "+preview.Duplicate+" duplicates   ·   "+preview.Skipped+" unsupported or over the limit");
            foreach(var v in preview.Entries.Take(4))Note(v.Title+"  ·  "+Host(v.Url));
            if(preview.Entries.Count>4)Note("And "+(preview.Entries.Count-4)+" more");
            if(preview.Entries.Count>0)Primary("Import "+preview.Entries.Count+" "+Imports[kind].ToLowerInvariant(),CommitPreview);
            Row("Cancel","",()=>{preview=null;ShowSection();});return;
        }
        Card("Choose a "+new[]{"bookmark HTML","history JSON","password CSV"}[kind]+" file");
        Note("Browse, drop the file into the field or paste its full Windows path.");
        var path=exportPath=InputBox("Full path to the exported file");
        var field=new Border{Background=Paint("Field"),CornerRadius=new CornerRadius(16),Padding=new Thickness(7),Margin=new Thickness(5,4,5,5),BorderBrush=Paint("Line"),BorderThickness=new Thickness(1),Child=path,AllowDrop=true};
        path.BorderThickness=new Thickness(0);path.AllowDrop=true;
        field.PreviewDragOver+=(s,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        field.PreviewDrop+=(s,e)=>{
            e.Handled=true;try{var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null&&files.Length==1)path.Text=files[0];}catch(Exception){path.Text="";}
        };
        Items.Children.Add(field);if(chosenFile!=null)path.Text=chosenFile;
        var places=new WrapPanel{Margin=new Thickness(4,4,4,4)};
        Action<string,string> addPlace=(title,location)=>{
            var b=new Button{Content=title,FontFamily=new FontFamily("Segoe UI"),FontSize=13,Padding=new Thickness(14,9,14,9),Margin=new Thickness(2),Background=Paint("Field")};
            b.Click+=(s,e)=>BrowseExports(location);places.Children.Add(b);
        };
        addPlace("Downloads",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"));
        addPlace("Documents",Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        addPlace("Desktop",Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
        foreach(string drive in Directory.GetLogicalDrives())addPlace(drive,drive);
        Items.Children.Add(places);
        if(kind==2){VaultImport(path);return;}
        Primary("Preview import",()=>PreparePreview(path));
    }
    async void PreparePreview(TextBox box){
        int ticket=sectionToken,selected=kind;string path=box.Text;
        chosenFile=path;
        var existing=(selected==0?data.Saved:data.History).ToArray();
        try{
            var plan=await Task.Run(()=>ReadExport(path,selected,existing));
            if(ticket!=sectionToken||leaving)return;
            preview=plan;importNotice=null;
        }catch(Exception){if(ticket!=sectionToken)return;importNotice="The export could not be read. Check the format, local path and 16 MB size limit.";}
        ShowSection();
    }
    void CommitPreview(){
        if(preview==null||kind==2)return;
        var list=kind==0?data.Saved:data.History;
        var old=new List<Visit>(list);var knownUrls=new HashSet<string>(list.Select(t=>t.Url));
        int room=Math.Max(0,(kind==0?10000:1500)-list.Count);
        var added=preview.Entries.Where(t=>knownUrls.Add(t.Url)).Take(room).ToArray();
        list.AddRange(added);
        if(!Save()){list.Clear();list.AddRange(old);importNotice="Could not save. Check free space and try again.";}
        else importNotice="Added "+added.Length+" entries. Existing data was kept.";
        preview=null;ShowSection();
    }
}
