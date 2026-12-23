using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

partial class Browser {
    // This curated list binds a Store ID to one exact developer release.
    // No page script, listing slug or query string supplies the download URL.
    const string StoreHome="https://chromewebstore.google.com/";
    sealed class Release {
        public readonly string Id,Name,Version,Repo,Asset,Hash,Slug;
        public Release(string id,string name,string version,string repo,string asset,string hash,string slug){
            Id=id;Name=name;Version=version;Repo=repo;Asset=asset;Hash=hash;Slug=slug;
        }
        public string Download{get{return "https://github.com/"+Repo+"/releases/download/"+Asset;}}
        public string Listing{get{return StoreHome+"detail/"+Slug+"/"+Id;}}
        public string FileName{get{return Path.GetFileName(Asset);}}
    }
    static readonly Release[] Releases={
        new Release("eimadpbcbfnmbkopoojfekhnkhdbieeh","Dark Reader","4.9.138","darkreader/darkreader",
            "v4.9.138/darkreader-chrome-mv3.zip","78670b6509aa75776e21d85d9587cb8e9c77450df98dc17d46f05e4c2ed1ab19","dark-reader"),
        new Release("ddkjiahejlhfcafbddmgiahcphecmpfh","uBlock Origin Lite","2026.1223.54","uBlockOrigin/uBOL-home",
            "2026.1223.54/uBOLite_2026.1223.54.chromium.zip","23786d6edc047dbb0705bfa23b1abaea564e0569baa8868599f858c35450ebb5","ublock-origin-lite"),
        new Release("mnjggcdmjocbbbhaepdhchncahnbgone","SponsorBlock","6.1.7","ajayyy/SponsorBlock",
            "6.1.7/ChromeExtension.zip","7c8e3dc8b5e560b480ae8efdf28f4f1101fce0cc32434562a336a89e4962eda3","sponsorblock-for-youtube"),
        new Release("clngdbkpkpeebahjckkjfobafhncgmne","Stylus","2.4.20","openstyles/stylus",
            "v2.4.20/stylus-chrome-mv3-v2.4.20-id.zip","0af2c8fbaef8bf5ed20340bb169eb48ae709de6ef16b11292a7c5abc31d3adac","stylus")
    };
    static Release ListingRelease(string url){
        Uri u=Web(url);
        if(u==null||u.Scheme!="https"||!u.IsDefaultPort)return null;
        string host=Host(url);
        if(host!="chromewebstore.google.com"&&host!="chrome.google.com")return null;
        string prefix=host=="chrome.google.com"?"/webstore/detail/":"/detail/";
        if(!u.AbsolutePath.StartsWith(prefix,StringComparison.Ordinal))return null;
        var parts=u.AbsolutePath.Substring(prefix.Length).TrimEnd('/').Split('/');
        if(parts.Length!=1&&parts.Length!=2)return null;
        string id=parts[parts.Length-1];
        return Releases.FirstOrDefault(r=>r.Id==id);
    }
    static string PackageRoot{get{return Path.Combine(DataPath,"Packages");}}
    static bool IsPackageFolder(string path){
        if(String.IsNullOrWhiteSpace(path))return false;
        try{
            return String.Equals(Path.GetDirectoryName(Path.GetFullPath(path)),PackageRoot,StringComparison.OrdinalIgnoreCase)
                &&Regex.IsMatch(Path.GetFileName(path),@"^[a-p]{32}-[0-9a-f]{32}$");
        }catch(Exception){return false;}
    }
    static Release OriginOf(string folder){
        return IsPackageFolder(folder)?Releases.FirstOrDefault(x=>Path.GetFileName(folder).StartsWith(x.Id+"-",StringComparison.Ordinal)):null;
    }
    bool HasRelease(Release release){
        return data.ExtensionFolders.Values.Any(path=>OriginOf(path)==release&&Directory.Exists(path));
    }
    void SyncStoreBar(){
        var bar=UI<Border>("StoreBar");
        var release=active!=null&&!active.Busy&&!active.Failed?ListingRelease(active.Url):null;
        bar.Visibility=release==null?Visibility.Collapsed:Visibility.Visible;
        if(release==null)return;
        UI<TextBlock>("StoreName").Text=release.Name+"  ·  GitHub release from "+release.Repo;
        B("ReviewStore").Content=HasRelease(release)?"Manage extension":"Review developer build";
    }
    void OpenStoreRelease(){
        if(active==null||active.Busy||active.Failed)return;
        var release=ListingRelease(active.Url);
        if(release!=null)ShowRelease(release);
    }
    Release selectedRelease;
    CancellationTokenSource packageRequest;
    void ShowRelease(Release release){
        if(HasRelease(release)){if(panel!="Extensions")Panel("Extensions");return;}
        CancelPackageReview();pending=null;selectedRelease=release;extensionMessage=null;
        if(panel=="Developer build")Render();else Panel("Developer build");
    }
    void PackageRows(){
        var item=selectedRelease;
        if(item==null)return;
        Note(item.Name+"  ·  "+item.Version,true);
        Note("From "+item.Repo+" on GitHub. This build is distributed by the developer, outside the Chrome Web Store. Updates are manual.");
        Note("Some pop-up controls cannot detect the active tab in WebView2. Reload open sites after installing.");
        if(extensionMessage!=null)Note(extensionMessage,true);
        if(packageRequest!=null){
            Note("Downloading and checking the release…");
            Row("Cancel","",()=>Panel("Extensions"));return;
        }
        Primary("Download and review",()=>RequestPackage(item,null)).IsEnabled=!changing;
        Row("View on GitHub","↗",()=>New(item.Download.Substring(0,item.Download.LastIndexOf('/')).Replace("/releases/download/","/releases/tag/")));
        Row("View Store listing","↗",()=>New(item.Listing));
        Rule();Note("Already have this release? Select its ZIP file to verify it locally.");
        Row("Choose developer ZIP","",()=>{
            var picker=new Microsoft.Win32.OpenFileDialog{Title="Select "+item.FileName,Filter="Extension ZIP|*.zip",CheckFileExists=true,Multiselect=false};
            if(picker.ShowDialog(this)==true&&panel=="Developer build"&&selectedRelease==item)RequestPackage(item,picker.FileName);
        });
        Row("Back to extensions","",()=>Panel("Extensions"));
    }
    void CancelPackageReview(){
        if(packageRequest!=null){packageRequest.Cancel();packageRequest=null;}
        if(pending!=null&&pending.Package!=null)pending=null;
    }
    const int PackageLimit=16*1024*1024;
    static async Task<byte[]> FetchRelease(Release item,CancellationToken token){
        using(var handler=new HttpClientHandler{SslProtocols=System.Security.Authentication.SslProtocols.Tls12,AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false})
        using(var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(75),MaxResponseContentBufferSize=PackageLimit}){
            var url=new Uri(item.Download);
            for(int hop=0;hop<=3;hop++){
                using(var response=await client.GetAsync(url,HttpCompletionOption.ResponseContentRead,token)){
                    int status=(int)response.StatusCode;
                    if(status==200)return await response.Content.ReadAsByteArrayAsync();
                    if((status!=301&&status!=302&&status!=303&&status!=307&&status!=308)||response.Headers.Location==null)break;
                    var next=new Uri(url,response.Headers.Location);
                    if(next.Scheme!="https"||!next.IsDefaultPort||next.UserInfo!=""||
                        (next.IdnHost!="release-assets.githubusercontent.com"&&next.IdnHost!="objects.githubusercontent.com"))break;
                    url=next;
                }
            }
        }
        throw new IOException("GitHub could not provide this release.");
    }
    static byte[] ReadRelease(string path){
        if(String.IsNullOrWhiteSpace(path)||!Regex.IsMatch(path,@"^[a-zA-Z]:[\\/]")||!path.EndsWith(".zip",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Select a local ZIP file.");
        using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            if(f.Length<32||f.Length>PackageLimit)throw new InvalidDataException("The ZIP is empty or larger than 16 MB.");
            using(var reader=new BinaryReader(f))return reader.ReadBytes((int)f.Length);
        }
    }
    static void CheckRelease(Release item,byte[] bytes){
        if(bytes.Length<32||bytes.Length>PackageLimit)throw new InvalidDataException("Unexpected package size.");
        using(var sha=SHA256.Create()){
            string digest=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
            if(!digest.Equals(item.Hash,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("This ZIP does not match the selected developer release. Nothing was installed.");
        }
    }
    static string SafeZipPath(string root,string entry){
        if(entry.Contains("\\")||entry.Contains(":")||entry.StartsWith("/")||entry.Length>210)throw new InvalidDataException("Invalid ZIP path.");
        var path=entry.EndsWith("/")?entry.Substring(0,entry.Length-1):entry;
        foreach(var part in path.Split('/')){
            if(part.Length==0||part.EndsWith(".")||part.EndsWith(" ")||part.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
                Regex.IsMatch(part,@"^(?:CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(?:\.|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
                throw new InvalidDataException("Invalid ZIP file name.");
        }
        var full=Path.GetFullPath(Path.Combine(root,path));
        if(!full.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Invalid ZIP path.");
        return full;
    }
    static ExtensionInfo ReadPackage(Release item,byte[] bytes){
        CheckRelease(item,bytes);
        using(var zip=new ZipArchive(new MemoryStream(bytes,false),ZipArchiveMode.Read)){
            if(zip.Entries.Count>3500)throw new InvalidDataException("Too many files.");
            var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long remaining=80L*1024*1024;
            foreach(var entry in zip.Entries){
                if(!paths.Add(SafeZipPath(PackageRoot,entry.FullName))||entry.Length>16*1024*1024||
                    (remaining-=entry.Length)<0||((entry.ExternalAttributes>>16)&0xf000)==0xa000)
                    throw new InvalidDataException("Archive contains duplicate, linked or oversized files.");
            }
            var manifest=zip.GetEntry("manifest.json");
            if(manifest==null||manifest.Length>1024*1024)throw new InvalidDataException("No valid extension manifest.");
            using(var reader=new StreamReader(manifest.Open(),new UTF8Encoding(false,true))){
                var info=InspectManifest(null,reader.ReadToEnd());
                if(info.Version!=3||info.ReleaseVersion!=item.Version)throw new InvalidDataException("Unexpected manifest version.");
                info.Name=item.Name;info.Developer=item;info.Package=bytes;
                return info;
            }
        }
    }
    async void RequestPackage(Release item,string file){
        if(changing||packageRequest!=null||panel!="Developer build"||item!=selectedRelease)return;
        using(var request=new CancellationTokenSource()){
            packageRequest=request;extensionMessage=null;Render();
            try{
                byte[] bytes=file==null?await FetchRelease(item,request.Token):await Task.Run(()=>ReadRelease(file),request.Token);
                var info=await Task.Run(()=>ReadPackage(item,bytes),request.Token);
                if(leaving||packageRequest!=request||request.IsCancellationRequested||panel!="Developer build"||selectedRelease!=item)return;
                packageRequest=null;pending=info;Panel("Review extension");
            }catch(Exception ex){
                if(leaving||packageRequest!=request||request.IsCancellationRequested)return;
                if(Testing)Log("INFO  Developer request error: "+ex.GetBaseException().GetType().Name);
                extensionMessage=ex is InvalidDataException?ex.Message:"Could not retrieve this package. Retry or select the matching ZIP from its GitHub release.";
            }finally{if(packageRequest==request){packageRequest=null;if(!leaving&&panel=="Developer build")Render();}}
        }
    }
    static void RemovePackageFiles(string folder){
        if(!IsPackageFolder(folder)||!Directory.Exists(folder))return;
        try{
            if((File.GetAttributes(PackageRoot)&FileAttributes.ReparsePoint)!=0)return;
            // Only our own generated folder. Refuse to cross any junction or link.
            if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)return;
            RemovePackageTree(folder);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static void RemovePackageTree(string folder){
        foreach(string file in Directory.EnumerateFiles(folder))File.Delete(file);
        foreach(string dir in Directory.EnumerateDirectories(folder)){
            if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new IOException("Unexpected directory link.");
            RemovePackageTree(dir);
        }
        Directory.Delete(folder,false);
    }
    static ExtensionInfo UnpackReviewed(ExtensionInfo review,string folder){
        CheckRelease(review.Developer,review.Package);
        Directory.CreateDirectory(PackageRoot);
        if(!IsPackageFolder(folder)||Directory.Exists(folder)||(File.GetAttributes(PackageRoot)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Cannot create an extension folder.");
        Directory.CreateDirectory(folder);
        using(var zip=new ZipArchive(new MemoryStream(review.Package,false),ZipArchiveMode.Read)){
            byte[] buffer=new byte[65536];
            foreach(var entry in zip.Entries){
                string path=SafeZipPath(folder,entry.FullName);
                if(entry.FullName.EndsWith("/")){Directory.CreateDirectory(path);continue;}
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using(var source=entry.Open())
                using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    int read;long left=entry.Length;
                    while((read=source.Read(buffer,0,buffer.Length))>0){
                        if((left-=read)<0)throw new InvalidDataException("Oversized ZIP entry.");
                        output.Write(buffer,0,read);
                    }
                    if(left!=0)throw new InvalidDataException("Truncated ZIP entry.");
                }
            }
        }
        var extracted=Inspect(folder);
        if(extracted.Source!=review.Source)throw new InvalidDataException("The manifest has changed.");
        return extracted;
    }
    async Task<CoreWebView2BrowserExtension> InstallPackage(ExtensionInfo review){
        if(HasRelease(review.Developer))throw new IOException("This developer build is already installed.");
        string folder=Path.Combine(PackageRoot,review.Developer.Id+"-"+Guid.NewGuid().ToString("N"));
        try{
            var extracted=await Task.Run(()=>UnpackReviewed(review,folder));
            if(leaving)throw new OperationCanceledException();
            var installed=await AddExtension(extracted);
            SyncStoreBar();return installed;
        }catch{if(!data.ExtensionFolders.ContainsValue(folder))RemovePackageFiles(folder);throw;}
    }
}
