using System;
using System.IO;
using System.Net.Http;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

partial class Browser {
    const string Feed="https://raw.githubusercontent.com/hagezi/dns-blocklists/main/adblock/light.txt";
    static HashSet<string> Extra=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static readonly string CssCode=Read("Shield.js");
    static readonly string[] AdPaths={"/pagead/ads","/gampad/ads","/ads/interstitial","/ads/popunder","/adserver/ad","/adserver/serve","/popunder.js","/ad-interstitial.js","/ads/banner.js","/ads/vignette.js"};
    static string LocalList{get{return Path.Combine(DataPath,"light.txt");}}
    TextBlock counts;
    bool updating;
    string feedStatus;
    static HashSet<string> ParseList(string path){
        var fi=new FileInfo(path);
        if(!fi.Exists||fi.Length>9000000)throw new InvalidDataException("Missing or oversized domain list.");
        var set=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool title=false;
        foreach(var line in File.ReadLines(path)){
            if(line.StartsWith("! Title: HaGeZi's Multi LIGHT"))title=true;
            if(!line.StartsWith("||")||!line.EndsWith("^")||line.Length>256)continue;
            var host=line.Substring(2,line.Length-3);
            if(!host.Contains(".")||host.StartsWith(".")||host.EndsWith(".")||host.Any(x=>!(x>='a'&&x<='z'||x>='0'&&x<='9'||x=='-'||x=='.')))continue;
            set.Add(host);
        }
        if(!title||set.Count<10000||set.Count>350000||set.Contains("github.com")||set.Contains("google.com")||set.Contains(Host(Start)))
            throw new InvalidDataException("Unexpected domain list content.");
        return set;
    }
    async Task LoadShield(){
        var list=await Task.Run(()=>{
            foreach(var file in new[]{LocalList,Path.Combine(Root,"HaGeZi.txt")}){
                try{return ParseList(file);}catch(Exception){}
            }
            return null;
        });
        if(list==null)feedStatus="Using built-in rules only. Refresh to restore HaGeZi LIGHT.";
        else Extra=list;
    }
    async Task UpdateList(){
        using(var handler=new HttpClientHandler{SslProtocols=System.Security.Authentication.SslProtocols.Tls12,AllowAutoRedirect=false,UseCookies=false})
        using(var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(22),MaxResponseContentBufferSize=9000000}){
            var bytes=await client.GetByteArrayAsync(Feed);
            string tmp=LocalList+".tmp";
            var next=await Task.Run(()=>{
                File.WriteAllBytes(tmp,bytes);var parsed=ParseList(tmp);
                if(File.Exists(LocalList))File.Replace(tmp,LocalList,null);else File.Move(tmp,LocalList);
                return parsed;
            });
            Extra=next;
        }
    }
    async void UpdateNow(){
        if(updating)return;updating=true;feedStatus="Updating list…";Render();
        try{await UpdateList();feedStatus="Updated. Reload this page to recheck its resources.";}
        catch(Exception){feedStatus="Update failed. The previous rules are still active.";}
        finally{updating=false;if(!leaving&&(panel=="Settings"||panel=="ToasterShield"))Render();}
    }
    void FilterControls(){
        Note("HaGeZi LIGHT · "+Extra.Count.ToString("N0")+" domains");
        if(feedStatus!=null)Note(feedStatus);
        Row("Refresh filter list","",UpdateNow).IsEnabled=!updating;
    }
    bool Protected(string host){return data.Shield&&host!=""&&!data.Exceptions.Contains(host);}
    static bool MatchAd(Uri uri){
        if(Listed(uri.IdnHost))return true;
        var path=uri.AbsolutePath;
        foreach(string item in AdPaths)
            if(path.Equals(item,StringComparison.OrdinalIgnoreCase)||path.StartsWith(item+"/",StringComparison.OrdinalIgnoreCase))return true;
        return false;
    }
    void AttachShield(CoreWebView2 c,PageTab t){
        c.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All,CoreWebView2WebResourceRequestSourceKinds.Document);
        c.WebResourceRequested+=(s,e)=>{
            if(!data.Shield||t.Closed||c!=t.Core)return;
            string request=e.Request.Uri;
            if(e.ResourceContext==CoreWebView2WebResourceContext.Document&&(request==t.Pending||request==t.Url))return;
            var u=Web(request);
            if(u==null||!MatchAd(u))return;
            string site=Host(t.Pending??t.Url);
            if(!Protected(site)||u.IdnHost==site&&Listed(site))return;
            e.Response=env.CreateWebResourceResponse(null,403,"Blocked by ToasterShield","Cache-Control: no-store");
            t.Count++;if(t==active)GuardTip();
        };
    }
    bool RejectPopup(PageTab t,string dest,bool user){
        Uri url=Web(dest);
        if(!Protected(Host(t.Url)))return false;
        if(user&&(url==null||!MatchAd(url)))return false;
        t.Popups++;if(t==active)UpdateCounts();
        return true;
    }
    void UpdateCounts(){
        if(panel=="ToasterShield"&&counts!=null&&active!=null)
            counts.Text=active.Count+" requests blocked  ·  "+active.Popups+" pop-ups stopped";
    }
    async void SyncCosmetics(PageTab t){
        if(t.Closed||t.Core==null)return;
        try{
            if(t.Core.IsSuspended){t.UpdateShield=true;return;}
            t.UpdateShield=false;
            string host=Host(t.Url);
            if(host==""||t.Url==Start)return;
            await t.Core.ExecuteScriptAsync(CssCode.Replace("HOST",Json.Serialize(host)).Replace("ENABLED",Protected(host)?"true":"false"));
        }catch(InvalidOperationException){}catch(System.Runtime.InteropServices.COMException){}
    }
}
