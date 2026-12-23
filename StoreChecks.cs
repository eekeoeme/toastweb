using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;

partial class Browser {
    void CheckAppIcons(){
        Assert(iconFrames.Frames.Count==20&&iconFrames.Frames.All(f=>f.PixelWidth==f.PixelHeight),"Twenty square Windows icon sizes");
        foreach(var size in new[]{16,20,24,32,40,48,64,96,128,256}){
            var frame=iconFrames.Frames.Single(f=>f.PixelWidth==size);
            var pixels=new byte[size*size*4];
            new FormatConvertedBitmap(frame,System.Windows.Media.PixelFormats.Bgra32,null,0).CopyPixels(pixels,size*4,0);
            Assert(pixels[3]==0&&pixels[(size*size/2+size/2)*4+3]>240&&
                Enumerable.Range(0,size*size).Any(i=>pixels[4*i+3]>0&&pixels[4*i+3]<255),"Transparent and antialiased "+size+" px icon");
        }
        foreach(double scale in new[]{1.0,1.25,1.5,1.75,2.0,2.5,3.0}){
            SetBrandScale(scale);
            Assert(((BitmapSource)UI<Image>("Logo").Source).PixelWidth==(int)(scale*32),"Toolbar uses exact pixels at "+scale*100+"% scale");
        }
        SetBrandScale(PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11);
    }
    async Task CheckPackages(CoreWebView2 c,string back){
        var item=Releases[0];
        Assert(ListingRelease("https://chrome.google.com/webstore/detail/name/"+item.Id+"?hl=en")==item&&
            ListingRelease(StoreHome+"detail/"+item.Id)==item,"Recognise legacy and modern Store listings");
        Assert(ListingRelease("https://chromewebstore.google.com.example.org/detail/name/"+item.Id)==null&&
            ListingRelease("http://chromewebstore.google.com/detail/name/"+item.Id)==null&&
            ListingRelease("https://chromewebstore.google.com:8000/detail/name/"+item.Id)==null&&
            ListingRelease(StoreHome+"search?q="+item.Id)==null&&
            ListingRelease(StoreHome+"detail/name/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")==null,"Reject lookalike hosts, query strings and unsupported listings");
        foreach(string path in new[]{"../escape","c:/file","/absolute","a\\file","file:stream","sub/NUL.txt"}){
            bool denied=false;try{SafeZipPath(PackageRoot,path);}catch(InvalidDataException){denied=true;}
            Assert(denied,"Reject unsafe archive path "+path);
        }
        bool corrupt=false;try{CheckRelease(item,new byte[256]);}catch(InvalidDataException){corrupt=true;}
        Assert(corrupt,"Reject unmatched package before unzipping");
        string packageDir=Environment.GetEnvironmentVariable("TOASTWEB_TEST_RELEASES");
        EventHandler<CoreWebView2WebResourceRequestedEventArgs> fixture=(sender,e)=>{
            if(ListingRelease(e.Request.Uri)!=null)e.Response=env.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes("<title>Listing fixture</title><body>Test listing</body>")),200,"Test fixture","Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
        };
        var testTab=active;
        EventHandler<CoreWebView2NavigationStartingEventArgs> welcome=(sender,e)=>{
            if(Web(e.Uri)!=null&&e.Uri!=back&&ListingRelease(e.Uri)==null){
                Log("INFO  Isolated test cancelled extension welcome navigation to "+Host(e.Uri));e.Cancel=true;
            }
        };
        c.NavigationStarting+=welcome;
        c.WebResourceRequested+=fixture;
        try{
            foreach(var release in Releases){
                await NavigateTest(release.Listing,()=>Go(release.Listing));
                Assert(UI<Border>("StoreBar").IsVisible&&UI<TextBlock>("StoreName").Text.Contains(release.Name),"Native listing action for "+release.Name);
                B("ReviewStore").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert(panel=="Developer build"&&selectedRelease==release&&!HasRelease(release),"Correct developer build with no automatic install");
                if(!String.IsNullOrEmpty(packageDir)){
                    string path=Path.Combine(packageDir,release.FileName);
                    if(release==Releases[0]){
                        await Task.Delay(250);SnapSettings("developer-build");
                        if(Environment.GetEnvironmentVariable("TOASTWEB_TEST_DOWNLOADS")=="1"){
                            var download=Items.Children.OfType<Button>().Single(b=>(b.Content as string)=="Download and review");
                            download.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            await Until(()=>packageRequest==null,"Live developer release request",90);
                            if(pending!=null){
                                Assert(pending.Developer==release&&pending.Package!=null,"Live publisher download reached permission review");
                                HidePanel();ShowRelease(release);
                            }else{
                                Assert(panel=="Developer build"&&extensionMessage!=null&&!HasRelease(release),"Failed developer download keeps local ZIP option available");
                                Log("INFO  Live GitHub package download not verified in this environment.");
                            }
                        }
                    }
                    RequestPackage(release,path);
                    await Until(()=>packageRequest==null,"Package verification",20);
                    if(pending==null)throw new Exception(release.Name+" could not be reviewed: "+extensionMessage);
                    Assert(panel=="Review extension"&&pending.Version==3&&pending.Developer==release&&pending.Summary.Contains("permissions")&&
                        !HasRelease(release),release.Name+" "+release.Version+" digest and permissions review");
                    if(release==Releases[0]){
                        Assert(pending.Access.Contains("all websites")&&pending.Access.Contains("scripting"),"Readable all-sites warning and requested APIs");
                        await Task.Delay(280);SnapSettings("permissions-review");
                        HidePanel();Assert(pending==null&&!HasRelease(release),"Cancel discards verified package before install");
                        ShowRelease(release);RequestPackage(release,path);
                        await Until(()=>packageRequest==null,"Second review");
                    }
                    var confirm=Items.Children.OfType<Button>().Single(b=>(b.Content as string)=="Install extension");
                    confirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    await Until(()=>!changing,"Install developer release",35);
                    if(!HasRelease(release))throw new Exception("Install "+release.Name+" failed: "+extensionMessage);
                    var pair=data.ExtensionFolders.Single(kv=>OriginOf(kv.Value)==release);
                    var ext=(await c.Profile.GetBrowserExtensionsAsync()).Single(x=>x.Id==pair.Key);
                    Assert(ext.IsEnabled&&known[ext.Id].ReleaseVersion==release.Version&&ReadProfile().ExtensionFolders[ext.Id]==pair.Value,
                        release.Name+" installed and enabled in WebView2, path persisted");
                    await Until(()=>UI<StackPanel>("ExtensionTools").Children.Count==1,"Real extension toolbar action");
                    var tool=(Button)UI<StackPanel>("ExtensionTools").Children[0];
                    Assert(tool.Content is Image,release.Name+" toolbar PNG");
                    HidePanel();
                    await Task.Delay(1100);
                    if(active!=testTab)Select(testTab);
                    foreach(var other in tabs.Where(t=>t!=testTab).ToArray())Remove(other);
                    await NavigateTest(back,()=>Go(back));
                    await Task.Delay(550);
                    if(release.Name=="Dark Reader"){
                        string applied="false";
                        for(int attempt=0;attempt<24&&applied!="true";attempt++){
                            applied=await c.ExecuteScriptAsync("!!document.querySelector('.darkreader')");
                            if(applied!="true")await Task.Delay(120);
                        }
                        Assert(applied=="true","Dark Reader injected its stylesheet into a test webpage");
                    }
                    tool.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    await Until(()=>popupView!=null&&popupView.CoreWebView2!=null&&popupView.CoreWebView2.Source.StartsWith("chrome-extension://"+ext.Id+"/"),"Open "+release.Name+" popup");
                    await Task.Delay(700);
                    var popup=popupView.CoreWebView2;
                    Assert(await popup.ExecuteScriptAsync("chrome.runtime.id==='"+ext.Id+"' && document.readyState!=='loading' && !!document.body")=="true",
                        release.Name+" popup reached its extension origin with matching runtime ID");
                    Log("INFO  "+release.Name+" popup text length "+await popup.ExecuteScriptAsync("document.body.innerText.length"));
                    if(release.Name=="uBlock Origin Lite"){
                        await popup.ExecuteScriptAsync("chrome.declarativeNetRequest.getEnabledRulesets().then(xs=>document.body.dataset.toastRules=xs.length).catch(()=>{})");
                        await Task.Delay(450);
                        string rules=await popup.ExecuteScriptAsync("Number(document.body.dataset.toastRules || 0)");
                        int enabled;
                        Assert(Int32.TryParse(rules,out enabled)&&enabled>0,"uBlock Origin Lite enabled "+rules+" declarative rulesets");
                    }
                    if(Environment.GetEnvironmentVariable("TOASTWEB_LAYOUT")=="1"){
                        using(var capture=File.Create(Path.Combine(Root,release.Id+".png")))
                            await popup.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,capture);
                    }
                    if(release.Name=="uBlock Origin Lite"){
                        await OpenPopup(ext,known[ext.Id],known[ext.Id].Options);
                        await Until(()=>popupView!=null&&popupView.CoreWebView2.Source.EndsWith("dashboard.html"),"uBlock Origin Lite settings");
                        await Task.Delay(650);
                        Assert(await popupView.CoreWebView2.ExecuteScriptAsync("!!document.body && chrome.runtime.id==='"+ext.Id+"'")=="true","uBlock Origin Lite settings loaded from its extension origin");
                    }
                    ClosePopup();
                    await ext.EnableAsync(false);Assert(!ext.IsEnabled,release.Name+" disable");
                    await ext.EnableAsync(true);Assert(ext.IsEnabled,release.Name+" re-enable");
                    await RemoveExtension(ext);RefreshExtensions(false);
                    await Until(()=>UI<StackPanel>("ExtensionTools").Children.Count==0,"Clean toolbar");
                    Assert(!Directory.Exists(pair.Value)&&!(await c.Profile.GetBrowserExtensionsAsync()).Any(x=>x.Id==pair.Key),release.Name+" removed with managed files");
                }else HidePanel();
                await NavigateTest(back,()=>Go(back));
                Assert(!UI<Border>("StoreBar").IsVisible,"Hide listing action away from Store");
            }
            if(String.IsNullOrEmpty(packageDir))Log("INFO  Developer ZIP integration tests skipped. Supply TOASTWEB_TEST_RELEASES to run them.");
        }finally{c.WebResourceRequested-=fixture;c.NavigationStarting-=welcome;}
        extensionMessage=null;HidePanel();
    }
}
