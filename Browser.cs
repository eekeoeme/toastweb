using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

partial class Browser : Window {
    [STAThread] public static int Main(string[] args){
        Testing=args.Length==1&&args[0]=="--self-test";
        bool isolated=Testing||(args.Length==1&&args[0]=="--test-window");
        DataPath=isolated?Path.Combine(Root,"Test-"+Guid.NewGuid().ToString("N")):
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ToastWeb","User Data");
        using(var single=new Mutex(false,@"Local\ToastWeb."+ (isolated?Guid.NewGuid().ToString():"Desktop"))){
            try{
                try{if(!single.WaitOne(0)){MessageBox.Show("ToastWeb is already running. Switch to it with Alt+Tab.");return 0;}}catch(AbandonedMutexException){}
                Directory.CreateDirectory(DataPath);
                var app=new Application();
                if(Testing)File.WriteAllText(Path.Combine(Root,"check.log"),"ToastWeb Windows checks\r\n");
                var w=new Browser();
                app.DispatcherUnhandledException+=(s,e)=>{
                    if(Testing){Log("FAIL "+e.Exception);app.Shutdown(1);e.Handled=true;}
                    else if(w.RecoverError(e.Exception))e.Handled=true;
                };
                return app.Run(w);
            }catch(Exception e){
                if(Testing)Log("FAIL "+e);else MessageBox.Show(e.Message,"ToastWeb could not start");
                return 1;
            }
        }
    }
    Grid shell,deck;
    TextBox address;
    StackPanel strip;
    CoreWebView2Environment env;
    List<PageTab> tabs=new List<PageTab>();
    Stack<string> closedTabs=new Stack<string>();
    PageTab active;
    bool full,leaving;
    WindowState previous;
    DispatcherTimer saveTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(650)};
    T UI<T>(string n) where T:FrameworkElement {return (T)shell.FindName(n);}
    Button B(string n){return UI<Button>(n);}
    Brush Paint(string key){return (Brush)shell.Resources[key];}
    void Bind(string name,Action f){B(name).Click+=(s,e)=>f();}
    void Dirty(){saveTimer.Stop();saveTimer.Start();}
    public Browser(){
        Title="ToastWeb";Width=Math.Min(1260,SystemParameters.WorkArea.Width*.94);
        Height=Math.Min(850,SystemParameters.WorkArea.Height*.94);
        MinWidth=710;MinHeight=440;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        if(Testing){WindowStartupLocation=WindowStartupLocation.Manual;Left=-20000;Top=-20000;ShowInTaskbar=false;ShowActivated=false;}
        data=ReadProfile();
        CheckStartup();
        shell=(Grid)XamlReader.Parse(Read("Shell.xaml"));Content=shell;
        address=UI<TextBox>("Address");deck=UI<Grid>("Deck");strip=UI<StackPanel>("Strip");
        LoadWindowIcons();
        Bind("ReviewStore",OpenStoreRelease);
        SetupDesktop();SetupPreferences();
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=42,ResizeBorderThickness=new Thickness(6),
            GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(44),UseAeroCaptionButtons=false});
        foreach(var k in new[]{"Brand","Minimise","Maximise","Quit","Plus","Viewport"})
            WindowChrome.SetIsHitTestVisibleInChrome(UI<FrameworkElement>(k),true);
        StateChanged+=(s,e)=>{
            shell.Margin=WindowState==WindowState.Maximized&&!full?new Thickness(SystemParameters.WindowResizeBorderThickness.Left+4):new Thickness(0);
            B("Maximise").Content=WindowState==WindowState.Maximized?"\uE923":"\uE922";
        };
        UI<DockPanel>("Rail").SizeChanged+=(s,e)=>Fit();
        UI<ScrollViewer>("Viewport").PreviewMouseWheel+=(s,e)=>{
            var v=(ScrollViewer)s;v.ScrollToHorizontalOffset(v.HorizontalOffset-e.Delta);e.Handled=true;
        };
        Bind("Minimise",()=>WindowState=WindowState.Minimized);
        Bind("Maximise",()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized);
        Bind("Quit",Close);
        Bind("Brand",()=>MenuAt(B("Brand")));Bind("More",()=>MenuAt(B("More")));
        Bind("Plus",()=>New(Start));Bind("Home",()=>Go(Start));
        Bind("ForceDark",()=>{
            ToggleDarkPages();
            if(panel=="Settings"&&section=="Appearance")ShowSection();
        });
        Bind("Back",()=>Travel(-1));Bind("Next",()=>Travel(1));Bind("Reload",Refresh);
        Bind("Star",Bookmark);Bind("Guard",()=>Panel("ToasterShield"));Bind("Site",()=>Panel("ToasterShield"));
        Bind("GetFiles",()=>Panel("Downloads"));Bind("Addons",()=>Panel("Extensions"));Bind("HidePanel",HidePanel);
        address.GotKeyboardFocus+=(s,e)=>{UI<Border>("Pill").BorderBrush=Paint("Accent");address.SelectAll();};
        address.PreviewMouseLeftButtonDown+=(s,e)=>{if(!address.IsKeyboardFocusWithin){address.Focus();e.Handled=true;}};
        address.LostKeyboardFocus+=(s,e)=>{UI<Border>("Pill").BorderBrush=Paint("Line");ShowUrl();};
        address.KeyDown+=(s,e)=>{
            if(e.Key==Key.Enter){string url=Resolve(address.Text);if(url!=null)Go(url);else MessageBox.Show("Use an HTTP or HTTPS address.");e.Handled=true;}
        };
        PreviewKeyDown+=Keys;
        MouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.XButton1)Travel(-1);if(e.ChangedButton==MouseButton.XButton2)Travel(1);};
        saveTimer.Tick+=(s,e)=>{saveTimer.Stop();Save();};
        Closing+=(s,e)=>{
            if(!Testing&&jobs.Any(j=>j.State==CoreWebView2DownloadState.InProgress)&&
               MessageBox.Show("Downloads are running. Close ToastWeb anyway?","ToastWeb",MessageBoxButton.YesNo)!=MessageBoxResult.Yes){e.Cancel=true;return;}
            leaving=true;CancelPackageReview();StopMusic();LockVault();ClosePopup();idle.Stop();saveTimer.Stop();Save();
            foreach(var t in tabs)t.Dispose();
            CleanExit();
        };
        Theme();
        Loaded+=async delegate{
            try{
                var filterLoad=LoadShield();
                env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(DataPath,"Chromium"),
                    new CoreWebView2EnvironmentOptions{AreBrowserExtensionsEnabled=true});
                await filterLoad;
                if(leaving)return;
                Restore();
                if(!Testing)RefreshListWhenDue();
                if(data.MusicEnabled)StartMusic();
                if(unclean)Panel("Recovery");
                if(Testing)await Checks();
            }catch(Exception ex){
                if(Testing){Log("FAIL "+ex);Application.Current.Shutdown(1);}
                else {MessageBox.Show("Check that Microsoft Edge WebView2 Evergreen is installed and up to date.\n\n"+ex.Message,"ToastWeb");Close();}
            }
        };
    }
    void Restore(){
        if(data.Restore)foreach(var item in data.Tabs)if(Web(item.Url)!=null)Add(item.Url,item.Title);
        if(tabs.Count==0)Add(Start,"Home");
        Select(tabs[Math.Min(Math.Max(data.Selected,0),tabs.Count-1)]);
    }
    void Theme(){
        ApplyLook();
        bool light=data.Light;
        Background=Paint("Page");UI<Border>("Pill").BorderBrush=Paint("Line");
        foreach(var t in tabs){
            if(t.Core!=null){t.Core.Profile.PreferredColorScheme=light?CoreWebView2PreferredColorScheme.Light:CoreWebView2PreferredColorScheme.Dark;
                if(t.Url==Start&&!t.Busy)ApplyTheme(t);}
        }
        UpdateUI();Dirty();
    }
    PageTab Add(string url,string label){
        var t=new PageTab{Url=url,Title=label};
        t.Chip=new Border{CornerRadius=new CornerRadius(24),Margin=new Thickness(2,0,2,0),Height=38,Padding=new Thickness(15,0,7,0)};
        var row=new DockPanel();t.Chip.Child=row;
        t.Caption=new TextBlock{VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,FontSize=13};
        t.Symbol=new TextBlock{FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),FontSize=14,Margin=new Thickness(0,0,9,0),VerticalAlignment=VerticalAlignment.Center};
        var x=new Button{Content="\uE8BB",ToolTip="Close tab  (Ctrl+W)",FontSize=10,MinHeight=24,MinWidth=24,Padding=new Thickness(5)};
        x.Click+=(s,e)=>Remove(t);
        DockPanel.SetDock(x,Dock.Right);row.Children.Add(x);row.Children.Add(t.Symbol);row.Children.Add(t.Caption);
        t.Chip.MouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.Middle)Remove(t);else if(e.ChangedButton==MouseButton.Left)Select(t);};
        t.Chip.MouseEnter+=(s,e)=>{if(t!=active)t.Chip.Background=Paint("Bar");};
        t.Chip.MouseLeave+=(s,e)=>{if(t!=active)t.Chip.Background=Brushes.Transparent;};
        strip.Children.Add(t.Chip);tabs.Add(t);Fit();Draw(t);AnimateChip(t.Chip,true);return t;
    }
    void Fit(){
        double room=Math.Max(100,UI<DockPanel>("Rail").ActualWidth-40);
        UI<ScrollViewer>("Viewport").MaxWidth=room;
        foreach(var t in tabs)t.Chip.Width=Math.Max(116,Math.Min(234,Math.Floor(room/tabs.Count)-4));
    }
    void Draw(PageTab t){
        t.Caption.Text=t.Url==Start?"Home":String.IsNullOrWhiteSpace(t.Title)?Host(t.Url):t.Title;
        t.Chip.ToolTip=t.Caption.Text+"\n"+t.Url;
        t.Symbol.Text=t.Busy?"\uE895":t.Url==Start?"\uE80F":"\uE774";
        t.Chip.Background=t==active?Paint("Selected"):Brushes.Transparent;
        t.Symbol.Foreground=t==active?Paint("Accent"):Paint("Muted");
        t.Caption.Foreground=t==active?Paint("Ink"):Paint("Muted");
    }
    void New(string url){
        if(env==null||Web(url)==null)return;
        Select(Add(url,Host(url)));
        if(url==Start){address.Focus();address.SelectAll();}
    }
    void Remove(PageTab t){
        if(t.Closed)return;
        if(tabs.Count==1){Close();return;}
        int i=tabs.IndexOf(t);
        if(t.Url!=Start)closedTabs.Push(t.Url);
        tabs.Remove(t);AnimateChip(t.Chip,false);
        if(t.View!=null)deck.Children.Remove(t.View);
        t.Dispose();Fit();
        if(active==t){active=null;Select(tabs[Math.Min(i,tabs.Count-1)]);}
        Dirty();
    }
    void Memory(PageTab t,bool low){
        if(low)t.Hidden=DateTime.UtcNow;
        if(t.Core==null)return;
        try{
            if((!low||!data.Saver)&&t.Core.IsSuspended)t.Core.Resume();
            t.Core.MemoryUsageTargetLevel=low&&data.Saver?CoreWebView2MemoryUsageTargetLevel.Low:CoreWebView2MemoryUsageTargetLevel.Normal;
        }catch(InvalidOperationException){}
    }
    void Select(PageTab t){
        HidePanel();
        if(active!=t&&full)Fullscreen(false);
        if(active!=null&&active!=t&&active.View!=null){
            active.View.Visibility=Visibility.Collapsed;Memory(active,true);
        }
        active=t;
        if(t.View==null){if(t.Failed)Panel("Tab recovery");else Init(t);}
        else {t.View.Visibility=Visibility.Visible;Memory(t,false);if(t.Core!=null)t.View.ZoomFactor=data.Zoom/100.0;t.View.Focus();if(t.Url==Start&&!t.Busy)ApplyTheme(t);if(t.UpdateShield)SyncCosmetics(t);}
        SyncDarkPage(t);
        MaybeStoreNotice(t);
        ShowUrl();UpdateUI();Dirty();
        Dispatcher.BeginInvoke(new Action(()=>t.Chip.BringIntoView()),DispatcherPriority.Loaded);
    }
    async void Init(PageTab t){
        var v=t.View=new WebView2{DefaultBackgroundColor=data.Light?System.Drawing.Color.White:System.Drawing.Color.FromArgb(23,24,26)};
        deck.Children.Add(v);
        try{
            await v.EnsureCoreWebView2Async(env);
            if(t.Closed||t.View!=v)return;
            var c=t.Core=v.CoreWebView2;
            t.DarkApplied=t.DarkPending=t.DarkUnavailable=false;
            c.Settings.AreHostObjectsAllowed=false;c.Settings.IsWebMessageEnabled=false;
            v.ZoomFactor=data.Zoom/100.0; if(panel=="Settings")ShowSection();
            c.Profile.PreferredColorScheme=data.Light?CoreWebView2PreferredColorScheme.Light:CoreWebView2PreferredColorScheme.Dark;
            c.NavigationStarting+=(s,e)=>{
                if(Web(e.Uri)==null&&e.Uri!="about:blank"){e.Cancel=true;return;}
                if(!e.IsRedirected){t.Count=0;t.Popups=0;}
                if(!IsChromeStore(e.Uri))t.StoreNoticeShown=false;
                t.Navigation=e.NavigationId;t.Pending=e.Uri;t.Busy=true;t.Failed=false;
                MaybeStoreNotice(t);
                if(t==active){if(full&&Host(t.Url)!=Host(e.Uri))Fullscreen(false);UpdateUI();}
                Draw(t);
            };
            c.SourceChanged+=(s,e)=>{
                string old=t.Url;t.Url=c.Source;t.Pending=null;
                if(!IsChromeStore(t.Url))t.StoreNoticeShown=false;
                else MaybeStoreNotice(t);
                SyncDarkPage(t);
                if(old==t.Url&&address.IsKeyboardFocusWithin&&t==active){Dirty();return;}
                if(t==active){ShowUrl();UpdateUI();if(panel=="ToasterShield"&&Host(old)!=Host(t.Url))HidePanel();}
                Dirty();
            };
            c.DocumentTitleChanged+=(s,e)=>{t.Title=c.DocumentTitle;Draw(t);if(t==active)Title=t.Caption.Text+" — ToastWeb";};
            c.HistoryChanged+=(s,e)=>{if(t==active)UpdateUI();};
            c.NavigationCompleted+=async (s,e)=>{
                if(t.Closed||e.NavigationId!=t.Navigation)return;
                t.Busy=false;t.Pending=null;t.Failed=!e.IsSuccess;
                if(Testing&&!e.IsSuccess)Log("INFO  Navigation status "+e.WebErrorStatus+" / HTTP "+e.HttpStatusCode+" / "+c.Source);
                t.Url=c.Source;t.Title=c.DocumentTitle;
                MaybeStoreNotice(t);
                if(data.KeepHistory&&e.IsSuccess&&Web(t.Url)!=null&&t.Url!=Start){
                    if(data.History.Count==0||data.History[0].Url!=t.Url)data.History.Insert(0,new Visit(t.Url,t.Title));
                    if(data.History.Count>1500)data.History.RemoveRange(1500,data.History.Count-1500);
                }
                Draw(t);Dirty();
                if(t==active){if(!address.IsKeyboardFocusWithin)ShowUrl();UpdateUI();if(panel=="ToasterShield")UpdateCounts();}
                if(e.IsSuccess)SyncCosmetics(t);
                if(t.Url==Start&&e.IsSuccess){
                    try{await c.ExecuteScriptAsync(HomeScript.Replace("PROVIDER",data.Engine).Replace("LIGHTMODE",data.Light?"true":"false"));await StyleHome(t);}
                    catch(InvalidOperationException){}
                }
            };
            c.NewWindowRequested+=(s,e)=>{
                e.Handled=true;
                string dest=e.Uri;
                if(RejectPopup(t,dest,e.IsUserInitiated))return;
                if(e.IsUserInitiated&&Web(dest)!=null)Dispatcher.BeginInvoke(new Action(()=>{if(!leaving)New(dest);}));
            };
            c.WindowCloseRequested+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>Remove(t)));
            c.ContainsFullScreenElementChanged+=(s,e)=>{if(t==active)Dispatcher.BeginInvoke(new Action(()=>{if(t==active&&!t.Closed)Fullscreen(c.ContainsFullScreenElement);}));};
            c.DownloadStarting+=(s,e)=>Download(e);
            c.ProcessFailed+=(s,e)=>{
                var kind=e.ProcessFailedKind;
                if(kind==CoreWebView2ProcessFailedKind.RenderProcessExited||kind==CoreWebView2ProcessFailedKind.BrowserProcessExited)
                    Dispatcher.BeginInvoke(new Action(()=>{if(t.View==v)RecoverTab(t);}));
            };
            AttachShield(c,t);
            if(Testing&&Environment.GetEnvironmentVariable("TOASTWEB_OFFLINE_TEST")=="1"){
                c.AddWebResourceRequestedFilter(Start,CoreWebView2WebResourceContext.Document);
                c.WebResourceRequested+=(sender,request)=>{
                    if(request.Request.Uri==Start)
                        request.Response=env.CreateWebResourceResponse(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(Read("home-fixture.html"))),200,"Test fixture","Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
                };
            }
            if(!toolsLoaded||panel=="Extensions"){toolsLoaded=true;if(panel=="Extensions")Render();else RefreshExtensions(false);}
            SyncDarkPage(t);
            Memory(t,t!=active);c.Navigate(t.Url);
        }catch(Exception ex){
            if(t.Closed||t.View!=v)return;
            if(Testing){Log("FAIL "+ex);Application.Current.Shutdown(1);return;}
            if(t.Failures++==0){DelayRetry(t,v);}else FailurePage(t);
        }
    }
    async void DelayRetry(PageTab t,WebView2 view){
        await Task.Delay(500);if(t.View==view&&!t.Closed)RecoverTab(t);
    }
    static bool IsChromeStore(string address){
        var uri=Web(address);
        if(uri==null)return false;
        string host=Host(address);
        if(host=="chromewebstore.google.com")return true;
        return host=="chrome.google.com"&&(uri.AbsolutePath.Equals("/webstore",StringComparison.OrdinalIgnoreCase)||uri.AbsolutePath.StartsWith("/webstore/",StringComparison.OrdinalIgnoreCase));
    }
    int storeNoticeCount;
    void MaybeStoreNotice(PageTab t){
        if(t!=active||t.Closed||t.StoreNoticeShown||!IsChromeStore(t.Pending??t.Url))return;
        Dispatcher.BeginInvoke(new Action(()=>{
            if(leaving||t!=active||t.Closed||t.StoreNoticeShown||!IsChromeStore(t.Pending??t.Url))return;
            t.StoreNoticeShown=true;storeNoticeCount++;
            if(!Testing)MessageBox.Show(this,
                "Chrome Web Store extensions may not work in ToastWeb. Direct Add to Chrome installation is unavailable. On supported listings, choose Review developer build above the page. These builds come from the developer’s GitHub releases.",
                "Chrome Web Store compatibility",MessageBoxButton.OK,MessageBoxImage.Information);
        }),DispatcherPriority.Background);
    }
    void ShowUrl(){if(active!=null){address.Text=active.Url==Start?"Home":active.Url;address.CaretIndex=0;}}
    void GuardTip(){B("Guard").ToolTip="ToasterShield · "+active.Count+" requests blocked";UpdateCounts();}
    void UpdateUI(){
        if(active==null)return;
        foreach(var t in tabs)Draw(t);
        SyncStoreBar();
        var c=active.Core;
        Title=active.Caption.Text+" — ToastWeb";
        B("Back").IsEnabled=c!=null&&c.CanGoBack;B("Next").IsEnabled=c!=null&&c.CanGoForward;
        B("Reload").Content=active.Busy?"\uE711":"\uE72C";B("Reload").ToolTip=active.Busy?"Stop loading":"Refresh  (Ctrl+R)";
        bool saved=data.Saved.Any(i=>i.Url==active.Url);
        B("Star").Content=saved?"\uE735":"\uE734";B("Star").Foreground=saved?Paint("Accent"):Paint("Muted");
        DarkButton();
        B("Guard").Foreground=data.Shield&&!data.Exceptions.Contains(Host(active.Url))?Paint("Accent"):Paint("Muted");GuardTip();
        B("Site").Content=active.Url==Start?"\uE80F":active.Url.StartsWith("https://")&&!active.Failed?"\uE774":"\uE7BA";
        B("Site").ToolTip=active.Url;
        var bar=UI<Border>("Progress");
        if(active.Busy&&bar.Width==0){bar.Width=1;bar.BeginAnimation(WidthProperty,new DoubleAnimation(1,ActualWidth*.83,TimeSpan.FromSeconds(2.5)){DecelerationRatio=.95});}
        if(!active.Busy){bar.BeginAnimation(WidthProperty,null);bar.Width=0;}
    }
    void Go(string url){
        if(active==null||Web(url)==null)return;
        HidePanel();if(active.View!=null)active.View.Focus();
        if(active.Core==null){active.Url=url;ShowUrl();if(active.Failed)Retry(active);}else active.Core.Navigate(url);
    }
    void Refresh(){if(active==null)return;if(panel=="Settings"){ShowSection();return;}if(active.Core==null){if(active.Failed)Retry(active);return;}if(active.Busy){active.Core.Stop();active.Busy=false;active.Pending=null;UpdateUI();}else active.Core.Reload();}
    void Travel(int direction){
        if(active==null||active.Core==null)return;
        if(panel=="Settings"){HidePanel();return;}
        if(direction<0&&active.Core.CanGoBack)active.Core.GoBack();
        if(direction>0&&active.Core.CanGoForward)active.Core.GoForward();
    }
    void Fullscreen(bool enable){
        if(enable==full)return;
        full=enable;HidePanel();
        if(enable)previous=WindowState;
        WindowState=WindowState.Normal;
        WindowStyle=enable?WindowStyle.None:WindowStyle.SingleBorderWindow;
        ResizeMode=enable?ResizeMode.NoResize:ResizeMode.CanResize;
        UI<StackPanel>("Chrome").Visibility=enable?Visibility.Collapsed:Visibility.Visible;
        WindowState=enable?WindowState.Maximized:previous;
    }
    void Keys(object sender,KeyEventArgs e){
        if(active==null||e.Handled)return;
        if(panel=="Settings"&&Keyboard.FocusedElement is PasswordBox&&e.Key!=Key.Escape)return;
        var k=e.Key==Key.System?e.SystemKey:e.Key;
        var mod=Keyboard.Modifiers;
        Action a=null;
        if(mod==ModifierKeys.Control){
            switch(k){
                case Key.T:a=()=>New(Start);break;case Key.W:a=()=>Remove(active);break;
                case Key.L:a=()=>{Fullscreen(false);address.Focus();address.SelectAll();};break;
                case Key.R:a=Refresh;break;case Key.D:a=Bookmark;break;
                case Key.H:a=()=>Panel("History");break;case Key.J:a=()=>Panel("Downloads");break;
                case Key.B:a=()=>Panel("Bookmarks");break;case Key.Tab:a=()=>Cycle(1);break;
                case Key.OemComma:a=()=>{if(panel=="Settings")HidePanel();else Preferences("General");};break;
            }
            if(k>=Key.D1&&k<=Key.D9)a=()=>Select(tabs[k==Key.D9?tabs.Count-1:Math.Min(tabs.Count-1,k-Key.D1)]);
        }else if(mod==(ModifierKeys.Control|ModifierKeys.Shift)){
            if(k==Key.T&&closedTabs.Count>0)a=()=>New(closedTabs.Pop());
            if(k==Key.Tab)a=()=>Cycle(-1);
        }else if(mod==ModifierKeys.Alt){
            if(k==Key.Left)a=()=>Travel(-1);if(k==Key.Right)a=()=>Travel(1);
            if(k==Key.Home)a=()=>Go(Start);if(k==Key.F)a=()=>MenuAt(B("More"));
        }else if(mod==ModifierKeys.None){
            if(k==Key.F11)a=()=>Fullscreen(!full);
            if(k==Key.F5)a=Refresh;
            if(k==Key.Escape&&(full||panel!=null||address.IsKeyboardFocusWithin))
                a=()=>{Fullscreen(false);HidePanel();ShowUrl();if(active.View!=null)active.View.Focus();};
        }
        if(a!=null){e.Handled=true;Dispatcher.BeginInvoke(a);}
    }
    void Cycle(int step){Select(tabs[(tabs.IndexOf(active)+tabs.Count+step)%tabs.Count]);}
}
