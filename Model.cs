using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;

[assembly: AssemblyTitle("ToastWeb")]
[assembly: AssemblyProduct("ToastWeb")]
[assembly: AssemblyVersion("1.3.2.0")]

public class Visit {
    public string Url, Title, Date;
    public Visit(){}
    public Visit(string url,string title){Url=url;Title=title;Date=DateTime.Now.ToString("dd MMM  HH:mm");}
}
public class ProfileData {
    public List<Visit> Saved=new List<Visit>(),History=new List<Visit>(),Tabs=new List<Visit>();
    public List<string> Exceptions=new List<string>();
    public bool Light=false,ForceDark=false,Restore=true,Shield=true,Saver=true;
    public string Engine="brave";
    public int Selected;
    public bool ShowHome=true,ShowDownloads=true,KeepHistory=true,OpenDownloads=false;
    public int Zoom=100,IdleMinutes=5;
    public bool ReduceMotion=false;
    public string LookId,MusicTrack="morning";
    public bool MusicEnabled=false;
    public int MusicVolume=25;
    public Dictionary<string,string> ExtensionFolders=new Dictionary<string,string>();
}
class PageTab {
    public string Url,Title,Pending;
    public bool Busy,Closed,Failed,StoreNoticeShown;
    public WebView2 View;
    public CoreWebView2 Core;
    public Border Chip;
    public TextBlock Caption,Symbol;
    public int Count,Popups,Failures;
    public DateTime Hidden,LastCrash;
    public bool Suspending,Recovering,UpdateShield;
    public bool DarkApplied,DarkPending,DarkUnavailable;
    public ulong Navigation;
    public void Dispose(){
        Closed=true;
        try{if(View!=null) View.Dispose();}catch(InvalidOperationException){}
        Core=null;
    }
}
partial class Browser {
    const string Start="https://toastnet-home.sturdy-cake-8631.chatgpt.site/";
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=32000000};
    static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
    static bool Testing;
    static string DataPath;
    static string StatePath {get{return Path.Combine(DataPath,"profile.json");}}
    ProfileData data;
    static string Read(string key){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(key)))
            return reader.ReadToEnd();
    }
    static readonly HashSet<string> Rules=new HashSet<string>(Regex.Split(Read("domains.txt").Trim(),@"\s+"),StringComparer.OrdinalIgnoreCase);
    static readonly string HomeScript=Read("Home.js").Replace("ICONS",Json.Serialize(new {
        github=Read("github.svg"),youtube=Read("youtube.svg"),spotify=Read("spotify.svg"),
        wikipedia=Read("wikipedia.svg"),chatgpt=Read("openai.svg")}));
    static bool Listed(string host){
        host=host.TrimEnd('.');
        for(;;){
            if(Rules.Contains(host)||Extra.Contains(host))return true;
            int i=host.IndexOf('.');
            if(i<0)return false;
            host=host.Substring(i+1);
        }
    }
    static Uri Web(string text){
        Uri u;
        if(!Uri.TryCreate(text,UriKind.Absolute,out u)||!String.IsNullOrEmpty(u.UserInfo)||
           (u.Scheme!="http"&&u.Scheme!="https")||String.IsNullOrEmpty(u.Host))return null;
        return u;
    }
    static string Host(string url){var u=Web(url);return u==null?"":u.IdnHost.TrimEnd('.').ToLowerInvariant();}
    string Resolve(string input){
        string s=input.Trim();
        if(s.Length==0||s.Equals("Home",StringComparison.OrdinalIgnoreCase))return Start;
        Uri u=Web(s);
        if(u!=null)return u.AbsoluteUri;
        var authority=s.Split('/','?','#')[0].Split(':')[0];
        bool numeric=Regex.IsMatch(authority,@"^[0-9.]+$");
        bool complete=authority.Split('.').Length==4&&authority.Split('.').All(v=>{
            byte octet;
            return (v=="0"||!v.StartsWith("0"))&&byte.TryParse(v,out octet);
        });
        if(!Regex.IsMatch(s,@"\s")&&(!numeric||complete)){
            bool local=Regex.IsMatch(s,@"^(localhost|127\.0\.0\.1|\[::1\])([:/]|$)",RegexOptions.IgnoreCase);
            var candidate=Web((local?"http://":"https://")+s);
            if(candidate!=null&&(local||candidate.Host.Contains(".")||candidate.Host.Contains(":")))return candidate.AbsoluteUri;
        }
        if(Regex.IsMatch(s,@"^[a-zA-Z][a-zA-Z0-9.+-]*://")||s.Length>16000)return null;
        var engine=data.Engine=="google"?"https://www.google.com/search?safe=active&q=":
            data.Engine=="bing"?"https://www.bing.com/search?adlt=strict&q=":"https://search.brave.com/search?q=";
        return engine+Uri.EscapeDataString(s);
    }
    static ProfileData ParseProfile(string file){
        var p=Json.Deserialize<ProfileData>(File.ReadAllText(file));
        if(p==null)throw new InvalidDataException();
        foreach(var list in new[]{p.Tabs,p.Saved,p.History}){
            if(list==null)throw new InvalidDataException();
            list.RemoveAll(v=>v==null||Web(v.Url)==null);
        }
        if(p.Zoom<50||p.Zoom>200)p.Zoom=100;
        if(p.IdleMinutes<1||p.IdleMinutes>60)p.IdleMinutes=5;
        if(p.LookId!=null&&FindLook(p.LookId)==null)p.LookId=null;
        if(p.MusicVolume<0||p.MusicVolume>100)p.MusicVolume=25;
        if(!MusicIds.Contains(p.MusicTrack)){p.MusicTrack="morning";p.MusicEnabled=false;}
        if(p.Exceptions==null)p.Exceptions=new List<string>();
        p.Exceptions.RemoveAll(String.IsNullOrWhiteSpace);
        if(p.ExtensionFolders==null)p.ExtensionFolders=new Dictionary<string,string>();
        if(p.Engine!="google"&&p.Engine!="bing")p.Engine="brave";
        return p;
    }
    ProfileData ReadProfile(){
        foreach(string file in new[]{StatePath,StatePath+".new",StatePath+".prev"}){
            if(!File.Exists(file))continue;
            try{return ParseProfile(file);}
            catch(Exception ex){
                if(ex is IOException||ex is UnauthorizedAccessException)throw;
                File.Move(file,file+"."+DateTime.UtcNow.Ticks+".invalid");
            }
        }
        return new ProfileData();
    }
    bool Save(){
        if(data==null||tabs.Count==0)return false;
        data.Selected=Math.Max(0,tabs.IndexOf(active));
        data.Tabs=data.Restore?tabs.Select(t=>new Visit(Web(t.Url)==null?Start:t.Url,t.Title)).ToList():new List<Visit>();
        try{
            File.WriteAllText(StatePath+".new",Json.Serialize(data));
            if(File.Exists(StatePath))File.Replace(StatePath+".new",StatePath,StatePath+".prev");
            else File.Move(StatePath+".new",StatePath);
            return true;
        }catch(Exception ex){Title="ToastWeb • Could not save profile — "+ex.Message;if(Testing)throw;return false;}
    }
}
