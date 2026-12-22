using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Threading.Tasks;
using Microsoft.VisualBasic.FileIO;

partial class Browser {
    // Only a user-selected export enters this vault. It is independent of
    // WebView2 autofill, the browser JSON profile and other browsers' stores.
    sealed class Login {
        public string Site,User,Secret;
    }
    static string VaultFile{get{return Path.Combine(DataPath,"imported-logins.bin");}}
    static List<Login> ParseLogins(string path){
        var rows=new List<Login>();
        using(var csv=new TextFieldParser(Picked(path,new[]{".csv"},4*1024*1024),Encoding.UTF8,true)){
            csv.TextFieldType=FieldType.Delimited;
            csv.SetDelimiters(",");csv.HasFieldsEnclosedInQuotes=true;csv.TrimWhiteSpace=false;
            string[] heads=csv.ReadFields();
            if(heads==null)throw new InvalidDataException();
            heads=heads.Select(h=>h.Trim().ToLowerInvariant()).ToArray();
            int site=Array.IndexOf(heads,"url"),user=Array.IndexOf(heads,"username"),secret=Array.IndexOf(heads,"password");
            if(site<0||user<0||secret<0||heads.Distinct().Count()!=heads.Length)throw new InvalidDataException();
            while(!csv.EndOfData){
                var line=csv.ReadFields();
                if(line==null||line.Length!=heads.Length)throw new InvalidDataException();
                Uri u=Web(line[site]);
                if(u==null||line[secret].Length==0)continue;
                if(line[secret].Length>8192||line[user].Length>2048||rows.Count>=5000)throw new InvalidDataException();
                // Discard paths, query strings, notes and all other CSV columns.
                rows.Add(new Login{Site=u.GetLeftPart(UriPartial.Authority),User=line[user],Secret=line[secret]});
            }
        }
        if(rows.Count==0)throw new InvalidDataException();
        return rows;
    }
    static byte[] VaultEntropy(string phrase,byte[] salt){
        using(var kdf=new Rfc2898DeriveBytes(phrase,salt,600000,HashAlgorithmName.SHA256))
            return kdf.GetBytes(32);
    }
    static byte[] ReadSalt(bool creating){
        byte[] salt=new byte[24];
        if(creating){using(var rng=RandomNumberGenerator.Create())rng.GetBytes(salt);}
        else using(var f=File.OpenRead(VaultFile)){
            if(f.Length<=24||f.Length>12*1024*1024||f.Read(salt,0,salt.Length)!=24)throw new InvalidDataException();
        }
        return salt;
    }
    static List<Login> OpenLogins(byte[] entropy){
        var result=new List<Login>();
        byte[] encrypted=File.ReadAllBytes(VaultFile).Skip(24).ToArray();
        var bytes=ProtectedData.Unprotect(encrypted,entropy,DataProtectionScope.CurrentUser);
        try{
            using(var br=new BinaryReader(new MemoryStream(bytes,false),Encoding.UTF8)){
                if(br.ReadString()!="ToastWeb 1")throw new InvalidDataException();
                int count=br.ReadInt32();
                if(count<0||count>5000)throw new InvalidDataException();
                for(int i=0;i<count;i++)result.Add(new Login{Site=br.ReadString(),User=br.ReadString(),Secret=br.ReadString()});
            }
        }finally{Array.Clear(bytes,0,bytes.Length);}
        return result;
    }
    static void StoreLogins(List<Login> entries,byte[] salt,byte[] entropy){
        byte[] cipher;
        using(var stream=new MemoryStream()){
            try{
                using(var bw=new BinaryWriter(stream,Encoding.UTF8,true)){
                    bw.Write("ToastWeb 1");bw.Write(entries.Count);
                    foreach(var row in entries){bw.Write(row.Site);bw.Write(row.User);bw.Write(row.Secret);}
                }
                var bytes=stream.ToArray();
                try{cipher=ProtectedData.Protect(bytes,entropy,DataProtectionScope.CurrentUser);}
                finally{Array.Clear(bytes,0,bytes.Length);}
            }finally{Array.Clear(stream.GetBuffer(),0,(int)stream.Length);}
        }
        if(cipher.Length>11*1024*1024)throw new InvalidDataException();
        string tmp=VaultFile+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var f=File.Open(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                f.Write(salt,0,salt.Length);f.Write(cipher,0,cipher.Length);f.Flush(true);
            }
            if(File.Exists(VaultFile))File.Replace(tmp,VaultFile,null);else File.Move(tmp,VaultFile);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    static int MergeLogins(string path,string phrase,bool create){
        if(phrase.Length<12||create==File.Exists(VaultFile))throw new InvalidDataException();
        var salt=ReadSalt(create);var key=VaultEntropy(phrase,salt);
        try{
            var existing=create?new List<Login>():OpenLogins(key);
            var before=existing.Count;
            var seen=new HashSet<string>(existing.Select(x=>x.Site+"\n"+x.User),StringComparer.Ordinal);
            foreach(var row in ParseLogins(path))if(seen.Add(row.Site+"\n"+row.User))existing.Add(row);
            if(existing.Count>5000)throw new InvalidDataException();
            if(existing.Count>before)StoreLogins(existing,salt,key);
            return existing.Count-before;
        }finally{Array.Clear(key,0,key.Length);}
    }
    static List<Login> ReadLogins(string phrase){
        var key=VaultEntropy(phrase,ReadSalt(false));
        try{return OpenLogins(key);}finally{Array.Clear(key,0,key.Length);}
    }
    readonly DispatcherTimer lockTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(60)};
    readonly List<PasswordBox> passwordInputs=new List<PasswordBox>();
    List<Login> unlocked;
    bool busyVault;
    int lockToken;
    StackPanel accounts;
    TextBlock revealed;
    PasswordBox PassBox(string label){
        Note(label);
        var box=new PasswordBox{MaxLength=512,Padding=new Thickness(9,8,9,8),FontSize=15,Background=Paint("Field"),BorderThickness=new Thickness(0),CaretBrush=Paint("Accent"),Foreground=Paint("Ink")};
        System.Windows.Automation.AutomationProperties.SetName(box,label);
        passwordInputs.Add(box);
        Items.Children.Add(new Border{Child=box,Margin=new Thickness(6,0,6,4),CornerRadius=new CornerRadius(16),Padding=new Thickness(5),Background=Paint("Field"),BorderBrush=Paint("Line"),BorderThickness=new Thickness(1)});
        return box;
    }
    void ClearSecretInputs(){foreach(var box in passwordInputs)box.Clear();}
    void LockVault(){
        lockTimer.Stop();lockToken++;
        if(revealed!=null)revealed.Text="";revealed=null;
        if(accounts!=null)accounts.Children.Clear();accounts=null;
        if(unlocked!=null){foreach(var x in unlocked){x.Secret=null;x.User=null;x.Site=null;}unlocked.Clear();unlocked=null;}
    }
    void VaultImport(TextBox path){
        bool create=!File.Exists(VaultFile);
        Card(create?"Create a local vault":"Unlock to merge");
        Note("Imported logins are protected by Windows and a separate vault passphrase. They are for manual use. No cookies, active sessions or passkeys are copied.");
        if(create)Note("Choose a new passphrase of at least 12 characters. There is no recovery if you lose it or this Windows account.");
        var pass=PassBox("Vault passphrase");
        var confirm=create?PassBox("Confirm new passphrase"):null;
        var info=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Paint("Muted"),Margin=new Thickness(7)};
        var submit=Primary("Import saved logins",()=>{});
        Items.Children.Add(info);
        submit.Click+=async (s,e)=>{
            if(busyVault){info.Text="A vault operation is in progress.";return;}
            string phrase=pass.Password;string csv=path.Text;
            if(phrase.Length<12||create&&confirm.Password!=phrase){info.Text="Check the passphrase length and confirmation.";return;}
            if(String.IsNullOrWhiteSpace(csv)){info.Text="Choose a local password CSV first.";return;}
            ClearSecretInputs();
            int token=sectionToken;busyVault=true;submit.IsEnabled=false;info.Text="Securing imported logins…";
            try{
                int added=await Task.Run(()=>MergeLogins(csv,phrase,create));
                if(token!=sectionToken||leaving)return;
                importNotice="Added "+added+" new logins. Existing site and username pairs were kept. Check your vault before removing the original CSV.";
                ShowSection();
            }catch(Exception){info.Text="Import failed. Check your vault passphrase and local CSV format. Only web logins are accepted, up to 4 MB and 5,000 entries.";}
            finally{phrase=null;busyVault=false;submit.IsEnabled=true;}
        };
    }
    void VaultPage(){
        Note("Imported logins stay separate from WebView2 autofill. Unlock to view one at a time. The vault locks after one minute, when switching sections or when the window loses focus.");
        if(File.Exists(VaultFile)){
            var pass=PassBox("Vault passphrase");
            var status=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Paint("Muted"),Margin=new Thickness(7)};
            var open=Primary("Unlock vault",()=>{});
            Items.Children.Add(status);
            var holder=new StackPanel();Items.Children.Add(holder);
            open.Click+=async (s,e)=>{
                if(unlocked!=null){ShowSection();return;}
                if(busyVault||pass.Password.Length==0)return;
                int token=lockToken;string phrase=pass.Password;pass.Clear();busyVault=true;open.IsEnabled=false;
                status.Text="Unlocking…";
                try{
                    var rows=await Task.Run(()=>ReadLogins(phrase));
                    if(token!=lockToken||leaving)return;
                    unlocked=rows;accounts=holder;open.Content="Lock now";status.Text=rows.Count+" saved logins. Filter by site or username below. Select one to reveal its password. Showing up to 50 matches.";
                    var search=InputBox("Filter by website or username");
                    holder.Children.Add(search);var matches=new StackPanel();holder.Children.Add(matches);
                    Action filter=()=>{
                        if(unlocked==null)return;
                        matches.Children.Clear();
                        foreach(var row in unlocked.Where(r=>(r.Site+" "+r.User).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0).Take(50)){
                            var title=new TextBlock{Text=row.Site+"\n"+row.User,TextTrimming=TextTrimming.CharacterEllipsis,Foreground=Paint("Ink"),FontSize=13};
                            var button=new Button{Content=title,HorizontalContentAlignment=HorizontalAlignment.Left,FontFamily=new FontFamily("Segoe UI"),ToolTip="Show or hide this password"};
                            var value=new TextBlock{TextWrapping=TextWrapping.Wrap,FontFamily=new FontFamily("Consolas"),Foreground=Paint("Accent"),Margin=new Thickness(8,0,8,4)};
                            button.Click+=(sender,args)=>{
                                if(unlocked==null)return;
                                bool hide=revealed==value&&value.Text!="";
                                if(revealed!=null)revealed.Text="";
                                revealed=value;if(!hide)value.Text=row.Secret;
                            };
                            matches.Children.Add(button);matches.Children.Add(value);
                        }
                    };
                    search.TextChanged+=(sender,args)=>filter();filter();
                    lockTimer.Start();
                }catch(Exception){status.Text="Could not unlock this vault. Check your passphrase and Windows account.";}
                finally{busyVault=false;phrase=null;open.IsEnabled=true;}
            };
            Row("Remove imported vault","",()=>{
                if(busyVault||MessageBox.Show(this,"Remove every imported login from this ToastWeb vault? This cannot be undone. Your original browser will not change.","Remove vault",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                try{LockVault();File.Delete(VaultFile);ShowSection();}catch(IOException){status.Text="Could not remove vault.";}
            });
        }
        Row("Import from previous browser","›",()=>{kind=2;Preferences("Import data");});
    }
}
