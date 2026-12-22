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
[assembly: AssemblyVersion("0.1.0.0")]

public class Visit {
    public string Url, Title, Date;
    public Visit(){}
    public Visit(string url,string title){Url=url;Title=title;Date=DateTime.Now.ToString("dd MMM  HH:mm");}
}
public class ProfileData {
    public List<Visit> Saved=new List<Visit>(),History=new List<Visit>(),Tabs=new List<Visit>();
    public List<string> Exceptions=new List<string>();
    public bool Light=false,Restore=true,Shield=true,Saver=true;
    public string Engine="brave";
    public int Selected;
}
class PageTab {
    public string Url,Title,Pending;
    public bool Busy,Closed,Failed;
    public WebView2 View;
    public CoreWebView2 Core;
    public Border Chip;
    public TextBlock Caption,Symbol;
    public int Count;
    public ulong Navigation;
    public void Dispose(){
        Closed=true;
        if(View!=null) View.Dispose();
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
            if(Rules.Contains(host))return true;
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
        if(!Regex.IsMatch(s,@"\s")){
            bool local=Regex.IsMatch(s,@"^(localhost|127\.0\.0\.1|\[::1\])([:/]|$)",RegexOptions.IgnoreCase);
            var candidate=Web((local?"http://":"https://")+s);
            if(candidate!=null&&(local||candidate.Host.Contains(".")||candidate.Host.Contains(":")))return candidate.AbsoluteUri;
        }
        if(Regex.IsMatch(s,@"^[a-zA-Z][a-zA-Z0-9.+-]*://")||s.Length>16000)return null;
        var engine=data.Engine=="google"?"https://www.google.com/search?safe=active&q=":
            data.Engine=="bing"?"https://www.bing.com/search?adlt=strict&q=":"https://search.brave.com/search?q=";
        return engine+Uri.EscapeDataString(s);
    }
    ProfileData ReadProfile(){
        if(!File.Exists(StatePath)) return new ProfileData();
        try{
            var p=Json.Deserialize<ProfileData>(File.ReadAllText(StatePath));
            if(p==null||p.Tabs==null||p.Saved==null||p.Exceptions==null||p.History==null)throw new InvalidDataException();
            if(p.Engine!="google"&&p.Engine!="bing")p.Engine="brave";
            return p;
        }catch{
            File.Move(StatePath,StatePath+"."+DateTime.UtcNow.Ticks+".bak");
            return new ProfileData();
        }
    }
    void Save(){
        if(data==null||tabs.Count==0)return;
        data.Selected=Math.Max(0,tabs.IndexOf(active));
        data.Tabs=data.Restore?tabs.Select(t=>new Visit(Web(t.Url)==null?Start:t.Url,t.Title)).ToList():new List<Visit>();
        try{
            File.WriteAllText(StatePath+".new",Json.Serialize(data));
            if(File.Exists(StatePath))File.Replace(StatePath+".new",StatePath,null);
            else File.Move(StatePath+".new",StatePath);
        }catch(Exception ex){Title="ToastWeb • Could not save profile — "+ex.Message;if(Testing)throw;}
    }
}
