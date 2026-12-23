using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

partial class Browser {
    [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int x1,int y1,int x2,int y2,int w,int h);
    [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr handle,IntPtr region,bool draw);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr window,IntPtr region);
    [DllImport("gdi32.dll")] static extern bool PtInRegion(IntPtr region,int x,int y);
    static void RoundWindow(Window w,int radius){
        var source=PresentationSource.FromVisual(w);
        if(source==null)return;
        double scale=source.CompositionTarget.TransformToDevice.M11;
        var handle=new WindowInteropHelper(w).Handle;
        if(w.WindowState!=WindowState.Normal){SetWindowRgn(handle,IntPtr.Zero,true);return;}
        int size=(int)(radius*2*scale);
        var region=CreateRoundRectRgn(0,0,(int)Math.Round(w.Width*scale)+1,(int)Math.Round(w.Height*scale)+1,size,size);
        if(region!=IntPtr.Zero&&SetWindowRgn(handle,region,true)==0)DeleteObject(region);
    }
    bool HasCorners(){
        var shape=CreateRoundRectRgn(0,0,2,2,1,1);
        try{
            if(GetWindowRgn(new WindowInteropHelper(this).Handle,shape)==0)return false;
            var x=Enumerable.Range(0,64).FirstOrDefault(i=>PtInRegion(shape,i,0));
            Log("INFO  First pixel on top edge at x="+x);
            return x>=14&&PtInRegion(shape,28,28);
        }
        finally{DeleteObject(shape);}
    }
    System.Windows.Media.Imaging.IconBitmapDecoder iconFrames;
    void LoadWindowIcons(){
        using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("toast.ico")){
            iconFrames=new System.Windows.Media.Imaging.IconBitmapDecoder(stream,
                System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
        }
        Icon=iconFrames.Frames.OrderByDescending(f=>f.PixelWidth).First();
        SetBrandScale(1);
        SourceInitialized+=(s,e)=>SetBrandScale(PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11);
        DpiChanged+=(s,e)=>SetBrandScale(e.NewDpi.DpiScaleX);
    }
    void SetBrandScale(double scale){
        var logo=UI<Image>("Logo");
        int pixels=(int)Math.Round(logo.Width*scale);
        logo.Source=iconFrames.Frames.OrderBy(f=>Math.Abs(f.PixelWidth-pixels)).ThenByDescending(f=>f.PixelWidth).First();
    }
    bool toolsLoaded,unclean;
    static string Marker{get{return Path.Combine(DataPath,"running");}}
    DateTime lastFault;
    int faultCount;
    void CheckStartup(){
        unclean=File.Exists(Marker);
        if(unclean&&data.Restore&&data.Tabs.Count>0){
            if(data.Tabs[0].Url!=Start)data.Tabs.Insert(0,new Visit(Start,"Home"));
            data.Selected=0;
        }
        File.WriteAllText(Marker,"ToastWeb");
    }
    void CleanExit(){try{File.Delete(Marker);}catch(IOException){}catch(UnauthorizedAccessException){}}
    bool RecoverError(Exception ex){
        if(leaving||ex is OutOfMemoryException||ex is AccessViolationException)return false;
        if(DateTime.UtcNow-lastFault>TimeSpan.FromSeconds(8))faultCount=0;
        lastFault=DateTime.UtcNow;if(++faultCount>3)return false;
        try{
            File.AppendAllText(Path.Combine(DataPath,"errors.log"),DateTime.UtcNow.ToString("s")+" "+ex.GetType().Name+" "+ex.HResult+"\r\n");
            if(panel!=null)HidePanel();
            Title="ToastWeb · An action stopped. Try again.";
        }catch(Exception){return false;}
        return true;
    }
    void ReleaseView(PageTab t){
        var old=t.View;t.Core=null;t.View=null;
        if(old!=null){
            deck.Children.Remove(old);
            try{old.Dispose();}catch(InvalidOperationException){}catch(COMException){}
        }
        t.Busy=false;t.Pending=null;
    }
    void FailurePage(PageTab t){
        if(t.Closed||leaving)return;
        ReleaseView(t);t.Failed=true;t.Title="Tab stopped · Retry";
        Draw(t);
        if(t==active){
            UpdateUI();
            if(panel!="Tab recovery")Panel("Tab recovery");
        }
    }
    void Retry(PageTab t){
        if(t.Closed||leaving)return;
        HidePanel();ReleaseView(t);
        t.Failed=false;t.Recovering=false;t.Failures=0;t.LastCrash=DateTime.MinValue;
        if(t==active)Init(t);
    }
    void RecoverTab(PageTab t){
        if(t.Closed||leaving||t.Recovering)return;
        if(DateTime.UtcNow-t.LastCrash<TimeSpan.FromSeconds(45)){FailurePage(t);return;}
        t.LastCrash=DateTime.UtcNow;t.Recovering=true;ReleaseView(t);
        t.Failed=false;toolsLoaded=false;t.Recovering=false;
        if(t==active)Init(t);
    }
    readonly DispatcherTimer idle=new DispatcherTimer{Interval=TimeSpan.FromSeconds(30)};
    async Task SleepTab(PageTab t){
        var core=t.Core;
        if(!data.Saver||t==active||t.Closed||t.Busy||core==null||t.Suspending||t.Failed||
            DateTime.UtcNow-t.Hidden<TimeSpan.FromMinutes(data.IdleMinutes))return;
        try{
            if(core.IsSuspended||core.IsDocumentPlayingAudio||core.ContainsFullScreenElement||jobs.Any(j=>j.State==CoreWebView2DownloadState.InProgress))return;
            t.Suspending=true;bool suspended=await core.TrySuspendAsync();
            if(suspended&&core==t.Core&&!t.Closed&&(active==t||!data.Saver))core.Resume();
        }catch(InvalidOperationException){}catch(COMException){}
        finally{t.Suspending=false;}
    }
    void SetupDesktop(){
        idle.Tick+=async (s,e)=>{foreach(var t in tabs.ToArray())await SleepTab(t);};idle.Start();
        var fly=UI<Popup>("Flyout");
        fly.Closed+=(s,e)=>{if(panel=="ToastWeb")panel=null;};
        LocationChanged+=(s,e)=>fly.IsOpen=false;
        SizeChanged+=(s,e)=>fly.IsOpen=false;
        Deactivated+=(s,e)=>fly.IsOpen=false;
        fly.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)HidePanel();};
    }
    void MenuAt(Button owner){
        var fly=UI<Popup>("Flyout");
        if(panel=="ToastWeb"){HidePanel();return;}
        fly.PlacementTarget=owner;
        fly.HorizontalOffset=owner==B("Brand")?0:owner.ActualWidth-304;
        fly.MaxHeight=Math.Max(230,ActualHeight-110);
        Panel("ToastWeb");
    }
    void AnimateChip(Border chip,bool opening){
        var transform=new ScaleTransform(1,1);chip.RenderTransformOrigin=new Point(.5,.5);chip.RenderTransform=transform;
        if(!opening)chip.IsHitTestVisible=false;
        if(!SystemParameters.ClientAreaAnimation||data.ReduceMotion){if(!opening)strip.Children.Remove(chip);return;}
        var duration=TimeSpan.FromMilliseconds(opening?165:125);
        var scale=new DoubleAnimation(opening?.84:1,opening?1:.78,duration){DecelerationRatio=.85};
        var fade=new DoubleAnimation(opening?0:1,opening?1:0,duration){DecelerationRatio=.75};
        if(!opening)fade.Completed+=(s,e)=>strip.Children.Remove(chip);
        transform.BeginAnimation(ScaleTransform.ScaleXProperty,scale);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty,scale);
        chip.BeginAnimation(OpacityProperty,fade);
    }
    void SetColour(string key,Color target){
        var old=shell.Resources[key] as SolidColorBrush;
        var fresh=new SolidColorBrush(target);
        if(old!=null&&SystemParameters.ClientAreaAnimation&&!data.ReduceMotion)
            fresh.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(old.Color,target,TimeSpan.FromMilliseconds(190)){FillBehavior=FillBehavior.Stop});
        shell.Resources[key]=fresh;
    }
    void DarkButton(){
        bool failed=active!=null&&active.DarkUnavailable;
        var moon=UI<System.Windows.Shapes.Path>("Moon");
        moon.Stroke=Paint(data.ForceDark&&!failed?"Accent":"Muted");
        moon.Fill=data.ForceDark&&!failed?moon.Stroke:Brushes.Transparent;
        string tip="Force Dark Mode for websites ("+(data.ForceDark?"on":"off")+")";
        if(failed)tip+="\nUnavailable in this tab. Check your WebView2 runtime.";
        else if(active!=null&&active.Url==Start)tip+="\nHome follows the browser theme.";
        var button=B("ForceDark");
        button.ToolTip=tip;
        System.Windows.Automation.AutomationProperties.SetName(button,tip);
    }
    void ToggleDarkPages(){
        data.ForceDark=!data.ForceDark;
        foreach(var tab in tabs){tab.DarkUnavailable=false;SyncDarkPage(tab);}
        DarkButton();Dirty();
    }
    bool NeedsDarkPage(PageTab t){
        return data.ForceDark&&t.Url!=Start&&Web(t.Url)!=null;
    }
    // A WebView keeps its override across navigation. Serialise rapid toggles
    // and let suspended tabs catch up on selection without waking them here.
    async void SyncDarkPage(PageTab t){
        var core=t.Core;
        if(core==null||t.Closed||t.DarkPending||t.DarkUnavailable||leaving)return;
        if(t.DarkApplied==NeedsDarkPage(t))return;
        t.DarkPending=true;
        try{
            while(t.Core==core&&!t.Closed&&!leaving&&!core.IsSuspended){
                bool enabled=NeedsDarkPage(t);
                if(enabled==t.DarkApplied)break;
                await core.CallDevToolsProtocolMethodAsync("Emulation.setAutoDarkModeOverride",
                    enabled?"{\"enabled\":true}":"{}");
                if(t.Core!=core||t.Closed||leaving)return;
                t.DarkApplied=enabled;
            }
        }catch(Exception ex){
            if(t.Core==core&&!t.Closed&&!leaving){
                t.DarkUnavailable=true;
                if(Testing)Log("INFO  Dark mode override failed: "+ex.Message);
            }
        }finally{
            if(t.Core==core){t.DarkPending=false;if(t==active&&!leaving)DarkButton();}
        }
    }
    async void ApplyTheme(PageTab t){
        try{
            if(t.Core!=null&&!t.Core.IsSuspended){
                await t.Core.ExecuteScriptAsync("if(location.href==='"+Start+"' && document.body.classList.contains('light')!=="+(data.Light?"true":"false")+")document.querySelector('#theme')?.click()");
                await StyleHome(t);
            }
        }catch(InvalidOperationException){}catch(COMException){}
    }
    TextBox InputBox(string tip){
        return new TextBox{FontSize=14,Padding=new Thickness(10,9,10,9),Background=Paint("Field"),Foreground=Paint("Ink"),CaretBrush=Paint("Accent"),BorderBrush=Paint("Line"),ToolTip=tip};
    }
}
