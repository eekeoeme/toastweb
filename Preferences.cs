using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;

partial class Browser {
    StackPanel group;
    string section="General";
    int sectionToken;
    static readonly string[][] Sections={
        new[]{"General","\uE713","startup restore tabs home default browser"},
        new[]{"Import data","\uE8B5","previous browser migration bookmarks favourites history passwords CSV HTML JSON"},
        new[]{"Appearance","\uE790","light force dark mode websites theme colours gradients scenery night sky day sky backrooms zoom buttons motion toolbar"},
        new[]{"Search","\uE721","brave google bing toastersearch engine"},
        new[]{"Passwords","\uE8D7","logins accounts sign ins password manager autofill vault"},
        new[]{"Privacy","\uE72E","history tracking cookies cache clear data toastershield adblock"},
        new[]{"Site permissions","\uEA18","camera microphone location notifications reset"},
        new[]{"Performance","\uE945","memory sleep idle tabs saver"},
        new[]{"Background music","\uE8D6","instrumental lofi tracks ambient loop sound play pause volume"},
        new[]{"Downloads","\uE896","files downloads folder"},
        new[]{"Extensions","\uEA86","add ons manifest chrome web store unpacked developer build"},
        new[]{"About","\uE946","version shortcuts updates"}
    };
    void SetupPreferences(){
        Bind("CloseSettings",HidePanel);
        lockTimer.Tick+=(s,e)=>{if(panel=="Settings"&&section=="Passwords")ShowSection();else LockVault();};
        UI<TextBox>("FindSetting").TextChanged+=(s,e)=>{if(panel=="Settings")CategoryButtons();};
        Deactivated+=(s,e)=>{if(panel=="Settings"&&(section=="Passwords"||section=="Import data")){if(section=="Passwords"&&unlocked!=null)ShowSection();else {LockVault();ClearSecretInputs();}}};
        ApplyAppearance();
    }
    void ApplyAppearance(){
        B("Home").Visibility=data.ShowHome?Visibility.Visible:Visibility.Collapsed;
        B("GetFiles").Visibility=data.ShowDownloads?Visibility.Visible:Visibility.Collapsed;
    }
    void Preferences(string name){
        section=name;
        if(panel=="Settings"){ShowSection();return;}
        Panel("Settings");
    }
    void BeginSettings(){
        ClosePopup();deck.Visibility=Visibility.Collapsed;
        UI<Grid>("Preferences").Visibility=Visibility.Visible;
        UI<TextBox>("FindSetting").Text="";ShowSection();
        UI<TextBox>("FindSetting").Focus();
    }
    void EndSettings(){
        sectionToken++;LockVault();ClearSecretInputs();passwordInputs.Clear();ResetImport();
        UI<Grid>("Preferences").Visibility=Visibility.Collapsed;
        UI<StackPanel>("SettingRows").Children.Clear();
        group=null;deck.Visibility=Visibility.Visible;
    }
    void CategoryButtons(){
        var list=UI<StackPanel>("SectionList");list.Children.Clear();
        string q=UI<TextBox>("FindSetting").Text.Trim();
        UI<TextBlock>("FindHint").Visibility=q.Length==0?Visibility.Visible:Visibility.Collapsed;
        foreach(var part in Sections){
            if(!q.Split(' ').All(term=>(part[0]+" "+part[2]).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0))continue;
            bool current=section==part[0];
            var row=new DockPanel();
            row.Children.Add(new TextBlock{Text=part[1],FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),FontSize=15,Width=27,VerticalAlignment=VerticalAlignment.Center,Foreground=Paint(current?"Accent":"Muted")});
            row.Children.Add(new TextBlock{Text=part[0],FontSize=13,FontWeight=current?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis});
            var button=new Button{Content=row,FontFamily=new FontFamily("Segoe UI"),Padding=new Thickness(12,11,8,11),Margin=new Thickness(0,1,0,1),Background=current?Paint("Selected"):Brushes.Transparent,HorizontalContentAlignment=HorizontalAlignment.Stretch};
            System.Windows.Automation.AutomationProperties.SetName(button,part[0]);
            button.Click+=(s,e)=>{if(part[0]!=section)Preferences(part[0]);};list.Children.Add(button);
        }
        if(list.Children.Count==0)list.Children.Add(new TextBlock{Text="No matching settings",Foreground=Paint("Muted"),Margin=new Thickness(12)});
    }
    void Card(string title){
        group=new StackPanel();
        var border=new Border{Child=group,CornerRadius=new CornerRadius(22),Background=Paint("Bar"),BorderBrush=Paint("Line"),BorderThickness=new Thickness(1),Padding=new Thickness(15,10,15,14),Margin=new Thickness(0,0,0,12)};
        UI<StackPanel>("SettingRows").Children.Add(border);
        if(!String.IsNullOrEmpty(title))Note(title,true);
    }
    Button Primary(string text,Action action){
        var b=new Button{Content=text,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(6,10,4,4),FontFamily=new FontFamily("Segoe UI"),Padding=new Thickness(18,10,18,10),FontWeight=FontWeights.SemiBold,FontSize=14,Background=Paint("Accent"),Foreground=Paint("Field")};
        b.Click+=(s,e)=>action();Items.Children.Add(b);return b;
    }
    void Choices(string[] names,int selected,Action<int> set){
        var options=new WrapPanel{Margin=new Thickness(3,5,0,5)};
        for(int i=0;i<names.Length;i++){
            int n=i;var b=new Button{Content=names[n],FontFamily=new FontFamily("Segoe UI"),FontSize=13,Padding=new Thickness(16,9,16,9),Margin=new Thickness(3),Background=Paint(n==selected?"Accent":"Field"),Foreground=Paint(n==selected?"Field":"Ink")};
            b.Click+=(s,e)=>{if(n!=selected){set(n);Dirty();ShowSection();}};
            options.Children.Add(b);
        }
        Items.Children.Add(options);
    }
    void ShowSection(){
        if(panel!="Settings")return;
        int token=++sectionToken;
        LockVault();ClearSecretInputs();passwordInputs.Clear();
        if(section!="Import data")ResetImport();
        else exportPath=null;
        group=null;UI<StackPanel>("SettingRows").Children.Clear();
        UI<TextBlock>("SectionName").Text=section;
        UI<ScrollViewer>("SettingScroll").ScrollToTop();
        CategoryButtons();
        var p=active!=null&&active.Core!=null?active.Core.Profile:null;
        switch(section){
        case "General":
            Card("Make ToastWeb yours");
            Note("Bring over bookmarks, browsing history or saved logins from a browser export.");
            Primary("Import from previous browser",()=>Preferences("Import data"));
            Card("When ToastWeb opens");
            Choices(new[]{"ToastWeb Home","Previous session"},data.Restore?1:0,i=>data.Restore=i==1);
            Note("New tabs open ToastWeb. Restored tabs load when you select them.");
            Card("Quick access");Row("Bookmarks","Ctrl+B",()=>Panel("Bookmarks"));Row("History","Ctrl+H",()=>Panel("History"));Row("Manage saved logins","›",()=>Preferences("Passwords"));
            break;
        case "Import data":ImportPage();break;
        case "Passwords":
            Card("WebView2 sign-ins");
            if(p!=null){
                Switch("Offer to save new passwords",p.IsPasswordAutosaveEnabled,()=>p.IsPasswordAutosaveEnabled=!p.IsPasswordAutosaveEnabled);
                Switch("Form autofill",p.IsGeneralAutofillEnabled,()=>p.IsGeneralAutofillEnabled=!p.IsGeneralAutofillEnabled);
                Note("Turning off save prompts leaves existing WebView2 logins intact. Autofill for forms is separate.");
            }else Note("Waiting for Chromium…");
            Row("Clear WebView2 saved passwords","",()=>ClearKind(CoreWebView2BrowsingDataKinds.PasswordAutosave,"saved WebView2 passwords"));
            Card("Imported logins");VaultPage();break;
        case "Appearance":
            Card("Website appearance");
            Switch("Force Dark Mode",data.ForceDark,ToggleDarkPages);
            Note("Darken websites in every tab. ToastWeb and the browser keep your chosen theme.");
            LookCards();
            Card("Toolbar");Switch("Home button",data.ShowHome,()=>{data.ShowHome=!data.ShowHome;ApplyAppearance();});
            Switch("Downloads button",data.ShowDownloads,()=>{data.ShowDownloads=!data.ShowDownloads;ApplyAppearance();});
            Switch("Reduce tab and theme motion",data.ReduceMotion,()=>data.ReduceMotion=!data.ReduceMotion);
            Card("Page zoom");
            int[] zooms={75,90,100,110,125,150,175,200};
            Choices(zooms.Select(i=>i+"%").ToArray(),Array.IndexOf(zooms,data.Zoom),i=>{
                data.Zoom=zooms[i];foreach(var t in tabs)if(t.Core!=null&&!t.Core.IsSuspended)t.View.ZoomFactor=data.Zoom/100.0;
            });
            break;
        case "Background music":MusicSettings();break;
        case "Search":
            Card("ToasterSearch provider");
            var ids=new[]{"brave","google","bing"};
            Choices(new[]{"Brave","Google","Bing"},Array.IndexOf(ids,data.Engine),i=>{
                data.Engine=ids[i];foreach(var t in tabs)if(t.Core!=null&&t.Url==Start&&!t.Core.IsSuspended)SyncEngine(t);
            });
            Note("Used for searches in the address bar and new ToastWeb pages. The selector on Home can override it for that page.");break;
        case "Privacy":
            Card("ToasterShield");Switch("Block ads and trackers",data.Shield,()=>{data.Shield=!data.Shield;ReloadSite();});
            FilterControls();Row("Current site and exceptions","›",()=>Panel("ToasterShield"));
            Card("Tracking prevention");
            if(p!=null){
                var levels=new[]{CoreWebView2TrackingPreventionLevel.Balanced,CoreWebView2TrackingPreventionLevel.Strict};
                Choices(new[]{"Balanced","Strict"},Array.IndexOf(levels,p.PreferredTrackingPreventionLevel),i=>p.PreferredTrackingPreventionLevel=levels[i]);
            }
            Note("Strict tracking prevention may affect embedded content and sign-ins.");
            Card("Browsing data");Switch("Keep ToastWeb history",data.KeepHistory,()=>data.KeepHistory=!data.KeepHistory);
            Note("This controls the ToastWeb history list. Session restoration and website storage are separate.");
            Row("Clear history","",ClearHistory);Row("Clear cached files","",()=>ClearKind(CoreWebView2BrowsingDataKinds.DiskCache,"cached files"));
            Row("Clear cookies and site storage","",()=>ClearKind(CoreWebView2BrowsingDataKinds.AllSite,"cookies and site storage, including your sign-ins"));
            Row("Clear history, cache and site data","",ClearData);break;
        case "Site permissions":
            Card("Saved decisions");Note("Reset a saved decision to let the site ask again.");
            if(p!=null)Permissions(p,token);else Note("Waiting for Chromium…");break;
        case "Performance":
            Card("Background tabs");Switch("Memory saver",data.Saver,()=>{data.Saver=!data.Saver;foreach(var t in tabs)Memory(t,t!=active);});
            Note("Hidden tabs use a lower memory target. Idle tabs can sleep while preserving the page. Audio and active downloads keep them awake.");
            if(data.Saver){
                Card("Sleep after inactivity");int[] minutes={1,5,10,15,30,60};
                Choices(minutes.Select(m=>m+" min").ToArray(),Array.IndexOf(minutes,data.IdleMinutes),i=>data.IdleMinutes=minutes[i]);
            }
            break;
        case "Downloads":
            Card("Download behaviour");Switch("Open panel when a download starts",data.OpenDownloads,()=>data.OpenDownloads=!data.OpenDownloads);
            Row("Show downloads","Ctrl+J",()=>Panel("Downloads"));Row("Open download folder","↗",OpenDownloadFolder);
            Card("Default folder");
            try{
                var field=InputBox("Local folder");field.Text=p==null?"":p.DefaultDownloadFolderPath;
                Items.Children.Add(field);var feedback=new TextBlock{Margin=new Thickness(8),Foreground=Paint("Muted"),TextWrapping=TextWrapping.Wrap};
                Primary("Use this folder",()=>{
                    try{
                        string name=LocalFile(field.Text);
                        if(!Directory.Exists(name)||p==null)throw new IOException();
                        p.DefaultDownloadFolderPath=name;feedback.Text="Download folder updated.";
                    }catch(Exception){feedback.Text="Choose an existing, writable local folder. The runtime may restrict this setting.";}
                });Items.Children.Add(feedback);
            }catch(Exception){Note("This Windows session manages the download location.");}
            break;
        case "Extensions":
            Card("Chromium extensions");Note("Manage installed extensions, review permissions or load an unpacked folder.");
            Primary("Manage extensions",()=>Panel("Extensions"));
            Primary("Browse Chrome Web Store",()=>New(StoreHome));
            Note("Some listings offer a separate developer build. Direct Add to Chrome installation is unavailable.");break;
        default:
            Card("ToastWeb 1.3.2 · Windows x64");Note("Chromium via WebView2 "+env.BrowserVersionString);
            Note("The Evergreen runtime is updated independently. ToastWeb application updates are manual.");
            Card("Keyboard shortcuts");Note("Ctrl+L   Address bar\nCtrl+T   New tab\nCtrl+Shift+T   Reopen tab\nCtrl+D   Bookmark\nCtrl+B   Bookmarks\nCtrl+H   History\nCtrl+J   Downloads\nCtrl+,   Settings\nF11   Full screen\nEsc   Return to browsing");
            break;
        }
    }
    async void SyncEngine(PageTab t){
        try{await t.Core.ExecuteScriptAsync("if(location.href==='"+Start+"' && document.querySelector('#engine'))document.querySelector('#engine').value='"+data.Engine+"'");}
        catch(InvalidOperationException){}catch(System.Runtime.InteropServices.COMException){}
    }
    async void Permissions(CoreWebView2Profile p,int token){
        try{
            var list=await p.GetNonDefaultPermissionSettingsAsync();
            if(token!=sectionToken||leaving)return;
            if(!list.Any())Note("No saved permission changes for this profile.");
            foreach(var setting in list){
                Note(setting.PermissionOrigin,true);
                Row(setting.PermissionKind+" · "+setting.PermissionState,"Reset",async ()=>{
                    try{await p.SetPermissionStateAsync(setting.PermissionKind,setting.PermissionOrigin,CoreWebView2PermissionState.Default);if(token==sectionToken)ShowSection();}
                    catch(Exception){if(token==sectionToken)Note("Could not reset this decision.");}
                });
            }
        }catch(Exception){if(token==sectionToken)Note("Saved site decisions are unavailable.");}
    }
    async void ClearKind(CoreWebView2BrowsingDataKinds kind,string name){
        if(active.Core==null||MessageBox.Show(this,"Clear "+name+" for ToastWeb?","Confirm removal",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        try{await active.Core.Profile.ClearBrowsingDataAsync(kind);MessageBox.Show(this,"Cleared "+name+".","ToastWeb");}
        catch(Exception){MessageBox.Show(this,"Could not clear the selected data.","ToastWeb");}
    }
    void OpenDownloadFolder(){
        try{
            string path=active.Core.Profile.DefaultDownloadFolderPath;
            if(!Directory.Exists(path))throw new IOException();
            Process.Start("explorer.exe","\""+path+"\"");
        }catch(Exception){Process.Start("explorer.exe","shell:Downloads");}
    }
}
