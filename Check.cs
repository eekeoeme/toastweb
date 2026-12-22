using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

partial class Browser {
    static readonly string DownloadTestPath=Path.Combine(Path.GetTempPath(),"ToastWeb-check-"+Guid.NewGuid().ToString("N")+".txt");
    static void Log(string message){File.AppendAllText(Path.Combine(Root,"check.log"),message+Environment.NewLine);}
    void Assert(bool test,string name){
        if(!test)throw new Exception(name+" failed");
        Log("PASS  "+name);
    }
    async Task Until(Func<bool> ready,string name,int seconds=15){
        DateTime end=DateTime.Now.AddSeconds(seconds);
        while(!ready()){
            if(DateTime.Now>end)throw new TimeoutException(name+" at "+active.Url+" / "+active.Title);
            await Task.Delay(90);
        }
    }
    async Task NavigateTest(string url,Action action){
        bool done=false,success=false;
        var c=active.Core;
        EventHandler<CoreWebView2NavigationCompletedEventArgs> complete=(s,e)=>{if(e.NavigationId==active.Navigation){success=e.IsSuccess;done=true;}};
        c.NavigationCompleted+=complete;
        action();
        await Until(()=>done,"Navigate "+url);
        c.NavigationCompleted-=complete;
        Assert(success&&active.Url==url,"Navigation to "+url);
    }
    async Task Checks(){
        Log("Engine "+env.BrowserVersionString);
        await Until(()=>active.Core!=null&&active.Core.Source==Start&&!active.Busy,"ToastNet",35);
        await Task.Delay(450);
        var first=active;var c=first.Core;
        if(Environment.GetEnvironmentVariable("TOASTWEB_LAYOUT")=="1"){
            var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)shell.ActualWidth,(int)shell.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            bitmap.Render(shell);
            var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using(var f=File.Create(Path.Combine(Root,"shell.png")))encoder.Save(f);
            using(var f=File.Create(Path.Combine(Root,"home.png")))await c.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
        }
        Assert(!first.Failed&&address.Text=="Home"&&await c.ExecuteScriptAsync("document.querySelector('h1').textContent")=="\"ToastNet\"","Live ToastNet and Home label");
        Assert(await c.ExecuteScriptAsync("document.querySelectorAll('.symbol svg').length")=="5","Five transparent shortcut icons");
        Assert(Resolve("bread & butter")=="https://search.brave.com/search?q=bread%20%26%20butter"&&Resolve("example.org")=="https://example.org/","ToasterSearch and URL routing");
        Assert(Web("file:///C:/") == null && Web("javascript:alert(1)")==null && Web("https://user@example.com")==null,"Navigation scheme and credential checks");
        Assert(c.Settings.IsReputationCheckingRequired&&!c.Settings.AreHostObjectsAllowed&&!c.Settings.IsWebMessageEnabled,"Engine reputation checks enabled and native bridge off");
        Assert(Listed("ads.doubleclick.net")&&!Listed("notdoubleclick.net"),"Blocking host boundaries");
        string queryTarget=null;
        EventHandler<CoreWebView2NavigationStartingEventArgs> route=(s,e)=>{queryTarget=e.Uri;e.Cancel=true;};
        c.NavigationStarting+=route;
        await c.ExecuteScriptAsync("document.querySelector('#query').value='toast recipe';document.querySelector('#search').requestSubmit()");
        await Until(()=>queryTarget!=null&&!first.Busy,"ToastNet form submission");
        c.NavigationStarting-=route;
        Assert(queryTarget==Resolve("toast recipe"),"ToastNet form and address bar target the same Brave search");
        string pages=Path.Combine(DataPath,"fixtures"),ext=Path.Combine(DataPath,"extension");
        Directory.CreateDirectory(pages);Directory.CreateDirectory(ext);
        string a="https://toastweb.example/a.html",b="https://toastweb.example/b.html";
        File.WriteAllText(Path.Combine(pages,"a.html"),"<title>Toast A</title><body>First page</body>");
        File.WriteAllText(Path.Combine(pages,"b.html"),"<title>Toast B</title><body>Second page</body>");
        c.SetVirtualHostNameToFolderMapping("toastweb.example",pages,CoreWebView2HostResourceAccessKind.Deny);
        File.WriteAllText(Path.Combine(ext,"manifest.json"),"{\"name\":\"ToastWeb Test\",\"version\":\"1.0\",\"manifest_version\":3,\"content_scripts\":[{\"matches\":[\"https://toastweb.example/*\"],\"js\":[\"check.js\"]}]}");
        File.WriteAllText(Path.Combine(ext,"check.js"),"document.body.dataset.toast='injected'");
        var addon=await c.Profile.AddBrowserExtensionAsync(ext);
        await NavigateTest(a,()=>Go(a));
        await Task.Delay(500);
        Assert(addon.IsEnabled&&await c.ExecuteScriptAsync("document.body.dataset.toast")=="\"injected\"","Chrome Manifest V3 extension ran its content script");
        await addon.EnableAsync(false);await addon.RemoveAsync();
        Assert(!(await c.Profile.GetBrowserExtensionsAsync()).Any(x=>x.Id==addon.Id),"Extension removal");
        Bookmark();Assert(data.Saved.Any(v=>v.Url==a),"Bookmark");
        await NavigateTest(b,()=>Go(b));await NavigateTest(a,()=>Travel(-1));await NavigateTest(b,()=>Travel(1));await NavigateTest(b,Refresh);
        Assert(data.History.Any(v=>v.Url==a)&&data.History.Any(v=>v.Url==b),"History and back, forward, reload");
        bool passed=false;
        c.WebResourceRequested+=(s,e)=>{
            if(e.Request.Uri=="https://ads.doubleclick.net/toast-check.png"&&e.Response==null){
                passed=true;e.Response=env.CreateWebResourceResponse(null,204,"Test","Cache-Control: no-store");
            }
        };
        string img="(new Image()).src='https://ads.doubleclick.net/toast-check.png'";
        await c.ExecuteScriptAsync(img);
        await Until(()=>first.Count>0,"Blocked request");
        Assert(!passed,"Blocked third-party request");
        data.Exceptions.Add("toastweb.example");
        await c.ExecuteScriptAsync(img);
        await Until(()=>passed,"Allowed request");
        Assert(first.Count==1,"Per-site exception");
        await c.ExecuteScriptAsync("(()=>{let a=document.createElement('a');a.download='download.txt';a.href=URL.createObjectURL(new Blob(['ToastWeb test']));a.click()})()");
        await Until(()=>jobs.Count>0&&jobs[0].State!=CoreWebView2DownloadState.InProgress,"Download");
        Assert(jobs.Count==1,"Chromium download event");
        Assert(jobs[0].State==CoreWebView2DownloadState.Completed&&File.ReadAllText(DownloadTestPath)=="ToastWeb test","Download and file contents");
        File.Delete(DownloadTestPath);
        foreach(var p in new[]{"ToastWeb","Settings","History","Bookmarks","ToasterShield","Downloads","Extensions"}){
            Panel(p);await Task.Delay(100);Assert(Items.Children.Count>0,p+" panel");
        }
        HidePanel();data.Light=true;Theme();Assert(Paint("Bar").ToString()=="#FFFAFAFB","Light theme");
        Fullscreen(true);await Task.Delay(150);Assert(full&&UI<StackPanel>("Chrome").Visibility==Visibility.Collapsed,"Fullscreen");Fullscreen(false);
        New(Start);
        await Until(()=>active.Core!=null&&active.Core.Source==Start&&!active.Busy,"New tab",35);
        Assert(tabs.Count==2&&first.Core.MemoryUsageTargetLevel==CoreWebView2MemoryUsageTargetLevel.Low,"New tab and background memory saver");
        Save();var stored=ReadProfile();
        Assert(stored.Tabs.Count==2&&stored.Selected==1&&stored.Saved.Count==1&&stored.Light&&stored.Exceptions.Count==1,"Session and settings saved to disk");
        Remove(active);Assert(active==first&&tabs.Count==1,"Close and switch tabs");
        foreach(var t in tabs){deck.Children.Remove(t.View);t.Dispose();}
        active=null;tabs.Clear();strip.Children.Clear();data=stored;Restore();
        Assert(tabs.Count==2&&active==tabs[1]&&tabs[0].Url==b&&tabs[0].View==null,"Restored selected tab with lazy background tab");
        await Until(()=>active.Core!=null&&active.Core.Source==Start&&!active.Busy,"Restored live homepage",35);
        Log("PASS  Finished Windows browser checks");
        Close();
    }
}
