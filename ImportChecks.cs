using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Security.Cryptography;

partial class Browser {
    void SnapSettings(string name){
        if(Environment.GetEnvironmentVariable("TOASTWEB_LAYOUT")!="1")return;
        shell.UpdateLayout();
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)shell.ActualWidth,(int)shell.ActualHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render(shell);
        var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var f=File.Create(Path.Combine(Root,name+".png")))encoder.Save(f);
    }
    async Task CheckImports(){
        Preferences("General");await Task.Delay(250);
        Assert(UI<Grid>("Preferences").IsVisible&&deck.Visibility==Visibility.Collapsed,"Full settings view");
        SnapSettings("settings");
        UI<TextBox>("FindSetting").Text="zoom";
        Assert(UI<StackPanel>("SectionList").Children.Count==1,"Search settings by keyword");
        UI<TextBox>("FindSetting").Text="";
        foreach(var name in Sections.Select(part=>part[0])){
            Preferences(name);await Task.Delay(60);
            Assert(UI<StackPanel>("SettingRows").Children.Count>0,"Settings section "+name);
        }
        Preferences("General");
        var general=UI<StackPanel>("SettingRows");
        var startImport=((StackPanel)((Border)general.Children[0]).Child).Children.OfType<Button>().First(b=>b.Content as string=="Import from previous browser");
        startImport.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(section=="Import data","Import button opens browser selection");
        Assert(installed!=null&&installed.Distinct().Count()==installed.Count,"Installed browser list and manual fallback");
        Log("INFO  Browser registrations detected = "+installed.Count);
        SnapSettings("sources");
        ChooseSource("Mozilla Firefox");SnapSettings("import");
        string html=Path.Combine(DataPath,"sample.html"),json=Path.Combine(DataPath,"sample.json"),csv=Path.Combine(DataPath,"example.csv");
        File.WriteAllText(html,"<!DOCTYPE NETSCAPE-Bookmark-file-1><DL><DT><A HREF=\"https://example.org/tea?q=1&amp;s=2\">Tea &amp; toast</A><DT><A HREF=\"https://example.org/tea?q=1&amp;s=2\">Duplicate</A><DT><A HREF=\"javascript:void(0)\">Script</A><DT><A HREF=\"file:///C:/\">Local</A></DL>");
        BrowseExports(DataPath);
        Func<Button> chooseHtml=()=>Items.Children.OfType<Button>().FirstOrDefault(b=>b.Content is DockPanel&&((DockPanel)b.Content).Children.OfType<TextBlock>().Any(l=>l.Text=="sample.html"));
        await Until(()=>chooseHtml()!=null,"Local export picker");
        chooseHtml().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(exportPath.Text==html,"Select a local export in the in-app file chooser");
        PreparePreview(exportPath);
        await Until(()=>preview!=null,"Preview HTML");
        Assert(preview.Entries.Count==1&&preview.Duplicate==1&&preview.Skipped==2&&preview.Entries[0].Title=="Tea & toast","HTML links, entity decoding, duplicate and unsafe URL filtering");
        var prior=data.Saved.Count;CommitPreview();
        Assert(ReadProfile().Saved.Count==prior+1&&ReadExport(html,0,data.Saved.ToArray()).Entries.Count==0,"Persisted bookmark merge and repeat import");
        File.WriteAllText(json,"{\"Browser History\":[{\"url\":\"https://example.org/history\",\"title\":\"Page\"},{\"url\":\"about:config\"}]}");
        kind=1;preview=ReadExport(json,1,data.History.ToArray());CommitPreview();
        Assert(ReadProfile().History.Any(x=>x.Url=="https://example.org/history"),"History JSON merge and persistence");
        Assert(!File.Exists(VaultFile),"No vault created by bookmark or history import");
        bool rejected=false;
        try{LocalFile(@"\\server\share\file.csv");}catch(InvalidDataException){rejected=true;}
        Assert(rejected,"Remote UNC import paths declined");
        kind=2;importNotice=null;ShowSection();SnapSettings("vault-import");
        string phrase=Guid.NewGuid().ToString("N");
        string demo="FAKE-"+Guid.NewGuid().ToString("N");
        File.WriteAllText(csv,"name,url,username,password,note\r\nsample,https://example.org/somewhere,example-user,\""+demo+",!\",test\r\n");
        try{
            exportPath.Text=csv;
            foreach(var entry in passwordInputs)entry.Password=phrase;
            var submit=Items.Children.OfType<Button>().First(button=>button.Content as string=="Import saved logins");
            submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Until(()=>!busyVault,"Import complete",55);
            Assert(importNotice!=null&&importNotice.StartsWith("Added 1 ")&&File.Exists(VaultFile),"Create vault from a synthetic CSV");
            Assert(!File.ReadAllText(VaultFile).Contains(demo)&&!File.ReadAllText(StatePath).Contains(demo),"No test password in plaintext profile or vault file");
            var rows=await Task.Run(()=>ReadLogins(phrase));
            Assert(rows.Count==1&&rows[0].Secret==demo+",!"&&rows[0].Site=="https://example.org","Vault unlock, origin-only storage and quoted CSV fields");
            bool wrong=false;
            try{await Task.Run(()=>ReadLogins(phrase+"?"));}catch(CryptographicException){wrong=true;}
            Assert(wrong,"Incorrect passphrase rejected");
            File.WriteAllText(csv,"\"url\",\"username\",\"password\",\"httpRealm\"\r\n\"https://example.org\",\"example-user\",\"skipped\",\"\"\r\n\"https://demo.example\",\"tester\",\"dummy\",\"\"\r\n");
            Assert(await Task.Run(()=>MergeLogins(csv,phrase,false))==1,"Firefox-style CSV and non-overwriting merge");
            Preferences("Passwords");
            passwordInputs.Single().Password=phrase;
            var unlock=Items.Children.OfType<Button>().First(button=>button.Content as string=="Unlock vault");
            unlock.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Until(()=>unlocked!=null,"Unlock through settings",40);
            Assert(unlocked.Count==2&&lockTimer.IsEnabled,"Vault timer and account list");
            Preferences("Appearance");Assert(unlocked==null&&!lockTimer.IsEnabled,"Vault locks when leaving passwords");
        }finally{File.Delete(csv);}
        data.Zoom=110;data.IdleMinutes=10;data.ShowDownloads=false;ApplyAppearance();Save();
        var prefs=ReadProfile();Assert(prefs.Zoom==110&&prefs.IdleMinutes==10&&!prefs.ShowDownloads&&B("GetFiles").Visibility==Visibility.Collapsed,"Persisted toolbar, zoom and idle preferences");
        HidePanel();Assert(deck.Visibility==Visibility.Visible,"Return from settings to the active page");
    }
}
