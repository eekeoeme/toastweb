param([switch]$Test,[switch]$AppOnly)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$framework = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$csc = "$framework\csc.exe"
if (!(Test-Path $csc)) { throw 'Enable .NET Framework 4.8 on 64-bit Windows first.' }
New-Item -ItemType Directory -Force cache,bin,release | Out-Null
function Expand-Dependency($name,$pkg,$version,$digest) {
    $zip = "cache\$name.zip"
    if (!(Test-Path $zip) -or (Get-FileHash $zip).Hash -ne $digest) {
        Invoke-WebRequest -UseBasicParsing "https://api.nuget.org/v3-flatcontainer/$pkg/$version/$pkg.$version.nupkg" -OutFile $zip
    }
    if ((Get-FileHash $zip).Hash -ne $digest) {throw "Invalid package hash for $pkg"}
    New-Item -ItemType Directory -Force "cache\$name" | Out-Null
    tar.exe -xf $zip -C "cache\$name"
    if($LASTEXITCODE) { throw "Cannot extract $name" }
}
Expand-Dependency sdk microsoft.web.webview2 1.0.4402.50 CE932A5FC2E49A050839434EEC3D31F8FF0B7CB8E2FFCC79CB541B256F4B1F2B
Expand-Dependency html htmlagilitypack 1.12.4 E7CA218EFB515C5C1F638E879F2F4658BDABE8AC19CE42561C55F02168E46875
Copy-Item cache\html\lib\Net45\HtmlAgilityPack.dll,HtmlAgilityPack-LICENSE.txt bin
Copy-Item cache\sdk\lib\net462\Microsoft.Web.WebView2.Core.dll,cache\sdk\lib\net462\Microsoft.Web.WebView2.Wpf.dll,cache\sdk\build\native\x64\WebView2Loader.dll,cache\sdk\LICENSE.txt,cache\sdk\NOTICE.txt,ThirdParty.txt,HaGeZi.txt,HaGeZi-LICENSE.txt bin
Copy-Item icons\LICENSE.md bin\SimpleIcons.txt
Copy-Item music\*.wav bin
$refs = @('/nologo','/platform:x64','/optimize+','/codepage:65001',"/lib:$framework\WPF",'/r:PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.Xaml.dll,System.Drawing.dll')
& $csc @refs /out:cache\MakeIcon.exe MakeIcon.cs
if($LASTEXITCODE){throw 'Icon compilation failed'}
& .\cache\MakeIcon.exe
if($LASTEXITCODE){throw 'Icon creation failed'}
$resources = Get-ChildItem icons\*.svg,cache\toast.ico,art\*.jpg,samples\home-fixture.html,Shell.xaml,Home.js,Shield.js,domains.txt | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
& $csc @refs @resources /target:winexe /win32icon:cache\toast.ico /win32manifest:app.manifest /out:bin\ToastWeb.exe /r:bin\Microsoft.Web.WebView2.Core.dll,bin\Microsoft.Web.WebView2.Wpf.dll,Microsoft.VisualBasic.dll,System.Security.dll,bin\HtmlAgilityPack.dll,System.IO.Compression.dll,System.Net.Http.dll,System.Web.Extensions.dll,System.Windows.Forms.dll Browser.cs Model.cs Panels.cs Check.cs Extensions.cs Shield.cs Desktop.cs Preferences.cs Import.cs Vault.cs ImportChecks.cs Looks.cs Music.cs Store.cs StoreChecks.cs
if($LASTEXITCODE){throw 'Compilation failed'}
if($Test){
    # Only the test host owns its exit code. Chromium background processes can outlive it.
    $run = Start-Process -FilePath "$PSScriptRoot\bin\ToastWeb.exe" -ArgumentList '--self-test' -PassThru -WindowStyle Hidden
    $run.WaitForExit()
    Get-Content bin\check.log
    if ($run.ExitCode -ne 0 -or (Get-Content bin\check.log -Tail 1) -ne 'PASS  Finished Windows browser checks') {throw 'Browser tests failed'}
}
if($AppOnly){return}
Expand-Dependency wix wixsharp.wix.bin 3.14.1 E1864FCA96756322EAA1D8AC64BB9EC2CA83ADCD25B2DA08126CAB8AD9C681F2
& .\cache\wix\tools\bin\candle.exe -nologo -arch x64 -out cache\Installer.wixobj Installer.wxs
if($LASTEXITCODE){throw 'Installer compilation failed'}
$previousTemp = $env:WIX_TEMP
try {
    $env:WIX_TEMP = "$PSScriptRoot\cache"
    & .\cache\wix\tools\bin\light.exe -nologo -sval -spdb -sacl -out release\ToastWeb-1.3.2.msi cache\Installer.wixobj
} finally {
    $env:WIX_TEMP = $previousTemp
}
if($LASTEXITCODE){throw 'Installer linking failed'}
Compress-Archive -Path bin\ToastWeb.exe,bin\*.dll,bin\*.txt,bin\*.wav -DestinationPath release\ToastWeb-1.3.2-Windows-x64.zip -Force
Write-Host "Built ToastWeb in $PSScriptRoot\release"
