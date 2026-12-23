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
    async Task CheckShieldAndStore(CoreWebView2 c,PageTab first,string back){
        string ad="https://ads.doubleclick.net/toast-direct.html",store="https://chromewebstore.google.com/",listing="https://chromewebstore.google.com/detail/test";
        string legacy="https://chrome.google.com/webstore/category/extensions";
        Assert(IsChromeStore(store)&&IsChromeStore(legacy)&&!IsChromeStore("https://chromewebstore.google.com.example.org/")&&!IsChromeStore("https://chrome.google.com/other"),"Chrome Web Store exact host and legacy path detection");
        bool direct=false,allowed=false;
        EventHandler<CoreWebView2WebResourceRequestedEventArgs> fixture=(sender,e)=>{
            if(e.Request.Uri==ad){
                if(e.Response!=null){direct=e.Response.StatusCode==403;return;}
                allowed=true;
            }else if(e.Request.Uri!=store&&e.Request.Uri!=listing&&e.Request.Uri!=legacy)return;
            e.Response=env.CreateWebResourceResponse(new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<title>Local fixture</title><body>Local fixture</body>")),200,"Test fixture","Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
        };
        c.WebResourceRequested+=fixture;
        try{
            bool done=false;
            EventHandler<CoreWebView2NavigationCompletedEventArgs> finish=(sender,e)=>{done=true;};
            c.NavigationCompleted+=finish;
            Go(ad);await Until(()=>done,"Direct ad site navigation");c.NavigationCompleted-=finish;
            Assert(direct&&!allowed&&first.Count>=1&&first.Url==ad,"Direct advertising domain blocked before real request");
            Assert(await c.ExecuteScriptAsync("document.body.innerText.includes('Blocked by ToasterShield')")=="true","Blocked destination shows explanation");
            data.Exceptions.Add("ads.doubleclick.net");
            await NavigateTest(ad,Refresh);
            Assert(allowed&&first.Count==0,"Direct site exception permits navigation");
            data.Exceptions.Remove("ads.doubleclick.net");
            int count=storeNoticeCount;
            await NavigateTest(store,()=>Go(store));
            await Until(()=>storeNoticeCount==count+1,"Store notice");
            await NavigateTest(listing,()=>Go(listing));await Task.Delay(150);
            Assert(storeNoticeCount==count+1,"Store notice once per visit, not once per listing");
            await NavigateTest(back,()=>Go(back));
            await NavigateTest(legacy,()=>Go(legacy));
            await Until(()=>storeNoticeCount==count+2,"Legacy store notice");
            Assert(storeNoticeCount==count+2,"Store notice repeats on separate visit");
            await NavigateTest(back,()=>Go(back));
        }finally{data.Exceptions.Remove("ads.doubleclick.net");c.WebResourceRequested-=fixture;}
    }
    async Task CheckExtensions(CoreWebView2 c){
        var bad=Path.Combine(DataPath,"bad-extension");Directory.CreateDirectory(bad);
        var file=Path.Combine(bad,"manifest.json");
        Panel("Load unpacked");Review(bad);
        Assert(pending==null&&extensionMessage!=null,"Missing manifest error remains in loader");
        File.WriteAllText(file,"not JSON");Review(file);
        Assert(pending==null&&panel=="Load unpacked","Malformed manifest handled");
        var sample=Path.GetFullPath(Path.Combine(Root,"..","samples","hello"));
        if(Directory.Exists(sample)){
            BrowseFolder(sample);
            await Until(()=>Items.Children.OfType<Button>().Any(b=>((DockPanel)b.Content).Children.OfType<TextBlock>().Any(x=>x.Text=="Review manifest.json")),"Folder picker");
            var select=Items.Children.OfType<Button>().First(b=>((DockPanel)b.Content).Children.OfType<TextBlock>().Any(x=>x.Text=="Review manifest.json"));
            select.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(panel=="Review extension","Built-in folder picker to manifest selection");
            Assert(pending!=null&&panel=="Review extension"&&pending.Name=="Hello World extension","Google Chrome sample permission review");
            var info=pending;
            var ext=await AddExtension(info);HidePanel();RefreshExtensions(false);
            var tools=UI<StackPanel>("ExtensionTools");
            await Until(()=>tools.Children.Count==1,"Toolbar icon");
            var button=(Button)tools.Children[0];
            Assert(button.Content is Image,"Decoded Google sample toolbar PNG");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Until(()=>popupView!=null&&popupView.CoreWebView2!=null&&popupView.CoreWebView2.Source.EndsWith("hello.html"),"Toolbar popup");
            await Task.Delay(450);
            var core=popupView.CoreWebView2;
            Assert(await core.ExecuteScriptAsync("document.body.innerText.includes('Hello Extensions') && chrome.runtime.id==='"+ext.Id+"'")=="true","Real Google Hello World popup and chrome.runtime.id");
            ClosePopup();await ext.RemoveAsync();data.ExtensionFolders.Remove(ext.Id);RefreshExtensions(false);
            await Until(()=>tools.Children.Count==0,"Remove icon");
            Assert(pop==null,"Closed popup and removed toolbar action");
        }else Log("INFO  To run the Google sample, run build.ps1 -Test from source.");
        File.WriteAllText(file,"{\"name\":\"Legacy probe\",\"version\":\"1.0\",\"manifest_version\":2,\"content_scripts\":[{\"matches\":[\"https://toastweb.example/*\"],\"js\":[\"check.js\"]}]}");
        File.WriteAllText(Path.Combine(bad,"check.js"),"document.body.dataset.legacy='yes'");
        CoreWebView2BrowserExtension legacy=null;
        try{legacy=await AddExtension(Inspect(bad));}
        catch(Exception ex){Log("INFO  MV2 load declined by runtime "+ex.GetType().Name);}
        if(legacy!=null){
            await NavigateTest("https://toastweb.example/a.html",Refresh);await Task.Delay(300);
            Log("INFO  MV2 content script ran = "+await c.ExecuteScriptAsync("document.body.dataset.legacy==='yes'"));
            await legacy.RemoveAsync();data.ExtensionFolders.Remove(legacy.Id);
        }
        extensionMessage=null;HidePanel();
    }
    async Task CheckPageColour(bool dark,string label){
        var tab=active;
        await Until(()=>!tab.DarkPending,label);
        Assert(!tab.DarkUnavailable&&tab.DarkApplied==dark,label+" override");
        int brightness=-1;
        for(int attempt=0;attempt<6;attempt++){
            await Task.Delay(150);
            using(var stream=new MemoryStream()){
                await tab.Core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,stream);
                stream.Position=0;
                using(var frame=new System.Drawing.Bitmap(stream)){
                    var c=frame.GetPixel(frame.Width/2,frame.Height/2);
                    brightness=(c.R+c.G+c.B)/3;
                }
            }
            if(dark?brightness<90:brightness>220)break;
        }
        Log("INFO  "+label+" background brightness "+brightness+"/255");
        Assert(dark?brightness<90:brightness>220,label+" rendered pixels");
    }
    async Task CheckDarkPages(CoreWebView2 c){
        var button=B("ForceDark");
        Action click=()=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(!data.ForceDark&&button.IsVisible,"Force Dark Mode defaults off");
        await c.ExecuteScriptAsync("document.querySelector('input').value='unsaved'");
        await CheckPageColour(false,"Original white page");
        click();
        await CheckPageColour(true,"Moon button darkens a white page");
        Save();Assert(ReadProfile().ForceDark&&!data.Light,"Force Dark Mode preference survives save");
        Preferences("Appearance");
        UI<TextBox>("FindSetting").Text="force dark mode";
        Assert(UI<StackPanel>("SectionList").Children.Count==1,"Find Force Dark Mode in settings");
        var card=(StackPanel)((Border)UI<StackPanel>("SettingRows").Children[0]).Child;
        var toggle=card.Children.OfType<Button>().Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Force Dark Mode on");
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        HidePanel();
        await CheckPageColour(false,"Appearance switch restores original colours");
        Assert(await c.ExecuteScriptAsync("document.querySelector('input').value")=="\"unsaved\"","Toggling preserves form input");
        click();click();click();
        await CheckPageColour(true,"Rapid clicks respect the last choice");
    }
    async Task CheckLooksAndMusic(){
        var c=active.Core;
        Assert(UI<Image>("Logo").Source==Icon&&((System.Windows.Media.Imaging.BitmapSource)Icon).PixelWidth==512,"New supplied toast artwork is used by the browser");
        using(var extracted=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location))
            using(var bitmap=extracted.ToBitmap())
                Assert(bitmap.GetPixel(bitmap.Width/2,bitmap.Height/2).A>0,"Windows can extract the new application icon");
        Preferences("Appearance");
        var rows=UI<StackPanel>("SettingRows");
        var themeButtons=rows.Children.OfType<Border>().SelectMany(b=>((StackPanel)b.Child).Children.OfType<WrapPanel>()).SelectMany(w=>w.Children.OfType<Border>()).Select(b=>b.Child as Button).Where(b=>b!=null).ToList();
        Assert(themeButtons.Count==Looks.Length&&Looks.Length==13,"Thirteen theme thumbnails in Appearance");
        var night=themeButtons.Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Midnight Observatory");
        night.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(300);
        Assert(data.LookId=="night"&&!data.Light&&Paint("ChromeBackground") is System.Windows.Media.DrawingBrush,"Theme thumbnail selects night sky artwork");
        SnapSettings("appearance");
        HidePanel();
        await Task.Delay(300);
        Assert(await c.ExecuteScriptAsync("document.getElementById('toastweb-scenery')?.textContent.includes('data:image/jpeg')")=="true","Scenic wallpaper applied to ToastWeb");
        if(Environment.GetEnvironmentVariable("TOASTWEB_LAYOUT")=="1")using(var f=File.Create(Path.Combine(Root,"night-home.png")))await c.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
        foreach(var look in Looks){
            PickLook(look);await Task.Delay(100);
            Assert(data.Light==look.Light&&CurrentLook()==look&&Paint("PageBackground")!=null,"Select theme "+look.Name);
        }
        PickLook(FindLook("day"));await Task.Delay(350);
        if(Environment.GetEnvironmentVariable("TOASTWEB_LAYOUT")=="1")using(var f=File.Create(Path.Combine(Root,"day-home.png")))await c.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
        PickLook(FindLook("hall"));await Task.Delay(350);
        if(Environment.GetEnvironmentVariable("TOASTWEB_LAYOUT")=="1")using(var f=File.Create(Path.Combine(Root,"hall-home.png")))await c.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
        PickLook(FindLook("aurora"));Save();Assert(ReadProfile().LookId=="aurora"&&Paint("ChromeBackground") is System.Windows.Media.LinearGradientBrush,"Saved gradient theme");
        PickLook(FindLook("light"));await Task.Delay(250);
        Assert(await c.ExecuteScriptAsync("document.getElementById('toastweb-scenery')===null")=="true","Original theme removes custom wallpaper");
        Preferences("Background music");
        Assert(!data.MusicEnabled&&musicPlayer==null,"Music starts off");
        UI<TextBox>("FindSetting").Text="lofi";
        Assert(UI<StackPanel>("SectionList").Children.Count==1,"Find background music in settings");
        var card=(StackPanel)((Border)rows.Children[0]).Child;
        var toggle=card.Children.OfType<Button>().Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Play background music off");
        // Use the actual volume control to mute before automated playback.
        var volume=rows.Children.OfType<Border>().SelectMany(item=>((StackPanel)item.Child).Children.OfType<Slider>()).Single();
        volume.Value=0;
        Assert(data.MusicVolume==0,"Music volume slider sets the saved volume");
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Until(()=>musicOpened||!data.MusicEnabled,"Open background music",12);
        Assert(data.MusicEnabled&&musicOpened&&musicPlayer.NaturalDuration.HasTimeSpan,"Windows audio opens original track");
        await Until(()=>musicPlayer.Position.TotalSeconds>.2,"Music playback advances",12);
        Assert(musicPlayer.Volume==0,"Background music plays at selected volume");
        foreach(string track in MusicIds.Skip(1)){
            string name=MusicNames[Array.IndexOf(MusicIds,track)];
            var choice=rows.Children.OfType<Border>().SelectMany(item=>((StackPanel)item.Child).Children.OfType<Button>()).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==name);
            choice.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Until(()=>musicOpened||!data.MusicEnabled,"Switch music track",12);
            Assert(musicOpened&&playingTrack==track,"Play original track "+track);
        }
        musicPlayer.Position=musicPlayer.NaturalDuration.TimeSpan-TimeSpan.FromMilliseconds(500);
        await Task.Delay(1500);
        Assert(musicPlayer.Position.TotalSeconds<6,"Background track loops at end");
        Save();Assert(ReadProfile().MusicEnabled,"Opted-in background music enabled choice persists");
        ShowSection();SnapSettings("music");
        card=(StackPanel)((Border)rows.Children[0]).Child;
        card.Children.OfType<Button>().Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Play background music on").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Save();
        var stored=ReadProfile();
        Assert(musicPlayer==null&&!stored.MusicEnabled&&stored.MusicTrack=="afterhours"&&stored.MusicVolume==0,"Pause and persist music settings");
        HidePanel();
    }
    async Task Checks(){
        Log("Engine "+env.BrowserVersionString);
        if(Environment.GetEnvironmentVariable("TOASTWEB_OFFLINE_TEST")=="1")Log("INFO  Isolated local ToastWeb fixture; this run does not verify the live homepage. Enable TOASTWEB_ONLINE_TEST to additionally test filter refresh.");
        await Until(()=>active.Core!=null&&active.Core.Source==Start&&!active.Busy,"ToastWeb",35);
        await Task.Delay(450);
        var first=active;var c=first.Core;
        Assert(HasCorners(),"Rounded native window region");
        Assert(first.Chip.CornerRadius.TopLeft>=19&&UI<Border>("Pill").CornerRadius.TopLeft>=21,"Pill tab and address geometry");
        Assert(Extra.Count>200000&&Listed("telemetry.001-studio.com"),"HaGeZi list ("+Extra.Count+" domains)");
        string malformed=Path.Combine(DataPath,"invalid-list.txt");
        File.WriteAllText(malformed,"! Title: unrelated list\r\n||google.com^");
        bool rejected=false;
        try{ParseList(malformed);}catch(InvalidDataException){rejected=true;}
        Assert(rejected,"Reject invalid filter list");
        Assert(!Listed("toastnet-home.sturdy-cake-8631.chatgpt.site")&&!Listed("chromewebstore.google.com"),"Homepage and extension store not on blocked domain list");
        Assert(Resolve("67").EndsWith("?q=67")&&Resolve("192").EndsWith("?q=192")&&Resolve("1234567890").EndsWith("?q=1234567890")&&Resolve("192.168").EndsWith("?q=192.168")&&Resolve("999.2.3.4").EndsWith("?q=999.2.3.4"),"Numbers and invalid IPv4 go to search");
        Assert(Resolve("192.168.1.1")=="https://192.168.1.1/"&&Resolve("127.0.0.1:8080")=="http://127.0.0.1:8080/"&&Web(Resolve("[::1]:8000")).Equals(new Uri("http://[::1]:8000/")),"Complete IPv4 and bracketed IPv6 navigation");
        if(Environment.GetEnvironmentVariable("TOASTWEB_LAYOUT")=="1"){
            var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)shell.ActualWidth,(int)shell.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            bitmap.Render(shell);
            var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using(var f=File.Create(Path.Combine(Root,"shell.png")))encoder.Save(f);
            using(var f=File.Create(Path.Combine(Root,"home.png")))await c.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
        }
        Log("INFO  Home: failed="+first.Failed+", address="+address.Text+", heading="+await c.ExecuteScriptAsync("document.querySelector('h1')?.textContent"));
        Assert(!first.Failed&&address.Text=="Home"&&await c.ExecuteScriptAsync("document.querySelector('h1').textContent")=="\"ToastWeb\"","ToastWeb and Home label");
        Assert(await c.ExecuteScriptAsync("document.querySelectorAll('.symbol svg').length")=="5","Five transparent shortcut icons");
        Assert(Resolve("bread & butter")=="https://search.brave.com/search?q=bread%20%26%20butter"&&Resolve("example.org")=="https://example.org/","ToasterSearch and URL routing");
        Assert(Web("file:///C:/") == null && Web("javascript:alert(1)")==null && Web("https://user@example.com")==null,"Navigation scheme and credential checks");
        Assert(c.Settings.IsReputationCheckingRequired&&!c.Settings.AreHostObjectsAllowed&&!c.Settings.IsWebMessageEnabled,"Engine reputation checks enabled and native bridge off");
        Assert(Listed("ads.doubleclick.net")&&!Listed("notdoubleclick.net"),"Blocking host boundaries");
        string queryTarget=null;
        EventHandler<CoreWebView2NavigationStartingEventArgs> route=(s,e)=>{queryTarget=e.Uri;e.Cancel=true;};
        c.NavigationStarting+=route;
        await c.ExecuteScriptAsync("document.querySelector('#query').value='toast recipe';document.querySelector('#search').requestSubmit()");
        await Until(()=>queryTarget!=null&&!first.Busy,"ToastWeb form submission");
        c.NavigationStarting-=route;
        Assert(queryTarget==Resolve("toast recipe"),"ToastWeb form and address bar target the same Brave search");
        string pages=Path.Combine(DataPath,"fixtures"),ext=Path.Combine(DataPath,"extension");
        Directory.CreateDirectory(pages);Directory.CreateDirectory(ext);
        string a="https://toastweb.example/a.html",b="https://toastweb.example/b.html";
        File.WriteAllText(Path.Combine(pages,"a.html"),"<title>Toast A</title><body style='background:white;color:black'>First page<input></body>");
        File.WriteAllText(Path.Combine(pages,"b.html"),"<title>Toast B</title><body style='background:white;color:black'>Second page</body>");
        c.SetVirtualHostNameToFolderMapping("toastweb.example",pages,CoreWebView2HostResourceAccessKind.Deny);
        File.WriteAllText(Path.Combine(ext,"manifest.json"),"{\"name\":\"ToastWeb Test\",\"version\":\"1.0\",\"manifest_version\":3,\"content_scripts\":[{\"matches\":[\"https://toastweb.example/*\"],\"js\":[\"check.js\"]}]}");
        File.WriteAllText(Path.Combine(ext,"check.js"),"document.body.dataset.toast='injected'");
        var info=Inspect(ext);
        Assert(info.Version==3&&info.Summary.Contains("toastweb.example"),"Manifest host scope shown in review");
        var addon=await AddExtension(info);
        await NavigateTest(a,()=>Go(a));
        await Task.Delay(500);
        Assert(addon.IsEnabled&&await c.ExecuteScriptAsync("document.body.dataset.toast")=="\"injected\"","Chrome Manifest V3 extension ran its content script");
        await addon.EnableAsync(false);Assert(!addon.IsEnabled,"Disable extension");
        await addon.EnableAsync(true);Assert(addon.IsEnabled,"Re-enable extension");
        await addon.RemoveAsync();data.ExtensionFolders.Remove(addon.Id);
        Assert(!(await c.Profile.GetBrowserExtensionsAsync()).Any(x=>x.Id==addon.Id),"Extension removal");
        await CheckExtensions(c);
        await CheckDarkPages(c);
        Bookmark();Assert(data.Saved.Any(v=>v.Url==a),"Bookmark");
        await NavigateTest(b,()=>Go(b));await NavigateTest(a,()=>Travel(-1));await NavigateTest(b,()=>Travel(1));await NavigateTest(b,Refresh);
        Assert(data.History.Any(v=>v.Url==a)&&data.History.Any(v=>v.Url==b),"History and back, forward, reload");
        await CheckPageColour(true,"Force Dark Mode after navigation and reload");
        await c.ExecuteScriptAsync("document.body.insertAdjacentHTML('beforeend','<div class=ad-interstitial>Ad</div><dialog open>Normal</dialog>')");
        Assert(await c.ExecuteScriptAsync("getComputedStyle(document.querySelector('.ad-interstitial')).display==='none' && getComputedStyle(document.querySelector('dialog')).display!=='none'")=="true","Cosmetic filter hides an interstitial and keeps a normal dialog");
        Assert(RejectPopup(first,"https://ads.doubleclick.net/ad",true)&&!RejectPopup(first,"https://example.org/help",true)&&first.Count==0&&first.Popups==1,"Advertising popup policy and independent counter");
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
        data.Exceptions.Add("toastweb.example");SyncCosmetics(first);
        await Task.Delay(150);
        Assert(await c.ExecuteScriptAsync("getComputedStyle(document.querySelector('.ad-interstitial')).display!=='none'")=="true","Per-site cosmetic exception");
        await c.ExecuteScriptAsync(img);
        await Until(()=>passed,"Allowed request");
        Assert(first.Count==1,"Per-site exception");
        await CheckShieldAndStore(c,first,b);
        Assert(data.Exceptions.Contains("toastweb.example"),"Existing site exception preserved");

        await c.ExecuteScriptAsync("(()=>{let a=document.createElement('a');a.download='download.txt';a.href=URL.createObjectURL(new Blob(['ToastWeb test']));a.click()})()");
        await Until(()=>jobs.Count>0&&jobs[0].State!=CoreWebView2DownloadState.InProgress,"Download");
        Assert(jobs.Count==1,"Chromium download event");
        Assert(jobs[0].State==CoreWebView2DownloadState.Completed&&File.ReadAllText(DownloadTestPath)=="ToastWeb test","Download and file contents");
        File.Delete(DownloadTestPath);
        foreach(var p in new[]{"ToastWeb","Settings","History","Bookmarks","ToasterShield","Downloads","Extensions"}){
            Panel(p);await Task.Delay(100);Assert(Items.Children.Count>0,p+" panel");
        }
        HidePanel();
        if(Environment.GetEnvironmentVariable("TOASTWEB_ONLINE_TEST")=="1"){
            var priorList=Extra;
            try{await UpdateList();Assert(Extra.Count>100000&&File.Exists(LocalList),"HTTPS filter update and validation");}
            catch(System.Net.Http.HttpRequestException ex){
                Exception cause=ex;while(cause.InnerException!=null)cause=cause.InnerException;
                var socket=cause as System.Net.Sockets.SocketException;
                if(socket==null||socket.SocketErrorCode!=System.Net.Sockets.SocketError.AccessDenied)throw;
                Log("INFO  Live list refresh not verified: socket access denied in test environment.");
                Assert(Object.ReferenceEquals(priorList,Extra),"Network-denied update keeps previous filter rules");
            }
        }
        data.Light=true;Theme();await Task.Delay(280);Assert(Paint("Bar").ToString()=="#FFFAFAFB","Light theme");
        await CheckPageColour(true,"Dark website with light toolbar");
        Fullscreen(true);await Task.Delay(150);Assert(full&&UI<StackPanel>("Chrome").Visibility==Visibility.Collapsed,"Fullscreen");Fullscreen(false);
        New(Start);
        await Until(()=>active.Core!=null&&active.Core.Source==Start&&!active.Busy,"New tab",35);
        Assert(tabs.Count==2&&first.Core.MemoryUsageTargetLevel==CoreWebView2MemoryUsageTargetLevel.Low,"New tab and background memory saver");
        Assert(!active.DarkApplied&&data.ForceDark,"ToastWeb keeps its own theme");
        first.Hidden=DateTime.UtcNow.AddMinutes(-6);await SleepTab(first);
        Assert(first.Core.IsSuspended,"Idle WebView2 tab suspension");
        B("ForceDark").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(first.Core.IsSuspended&&!data.ForceDark,"Moon button leaves sleeping tabs asleep");
        var second=active;Select(first);await Task.Delay(100);Assert(!first.Core.IsSuspended,"Resume on tab selection");
        await CheckPageColour(false,"Resumed tab uses current colour choice");
        Select(second);
        Save();var stored=ReadProfile();
        Assert(stored.Tabs.Count==2&&stored.Selected==1&&stored.Saved.Count==1&&stored.Light&&stored.Exceptions.Count==1,"Session and settings saved to disk");
        Remove(active);Assert(active==first&&tabs.Count==1,"Close and switch tabs");
        foreach(var t in tabs){deck.Children.Remove(t.View);t.Dispose();}
        active=null;tabs.Clear();strip.Children.Clear();data=stored;Restore();
        Assert(tabs.Count==2&&active==tabs[1]&&tabs[0].Url==b&&tabs[0].View==null,"Restored selected tab with lazy background tab");
        await Until(()=>active.Core!=null&&active.Core.Source==Start&&!active.Busy,"Restored live homepage",35);
        Save();Save();File.WriteAllText(StatePath,"{invalid");
        var recovered=ReadProfile();Assert(recovered.Tabs.Count==2&&recovered.Light,"Recover corrupt session JSON from previous atomic save");
        data=recovered;CheckStartup();Assert(unclean&&data.Tabs[0].Url==Start,"Unclean restart opens Home before background pages");
        var broken=active;var prior=broken.View;
        RecoverTab(broken);
        await Until(()=>broken.View!=prior&&broken.Core!=null&&broken.Core.Source==Start&&!broken.Busy,"Renderer replacement",35);
        Assert(!broken.Failed,"Recreated renderer and reloaded homepage");
        RecoverTab(broken);Assert(broken.Failed&&panel=="Tab recovery","Repeated renderer failures stop retry loop");
        Retry(broken);await Until(()=>broken.Core!=null&&broken.Core.Source==Start&&!broken.Busy,"Retry page",35);
        await CheckImports();
        await CheckLooksAndMusic();
        Log("PASS  Finished Windows browser checks");
        Close();
    }
}
