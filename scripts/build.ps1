#Requires -Version 5.1
$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot\.."
try {
    $version = '1.0.2151.40'
    $sha = '64091274371A98A7B815DCCD31363632F8ECBB08977B9F9119542932733E87E7'
    $uri = "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg"
    $sdk = '.cache\sdk'
    $out = 'dist\Jade39'
    New-Item -ItemType Directory -Force .cache,$out | Out-Null
    if (!(Test-Path .cache\webview.zip)) {
        Invoke-WebRequest -UseBasicParsing $uri -OutFile .cache\webview.zip
    }
    if ((Get-FileHash .cache\webview.zip).Hash -ne $sha) {
        throw 'WebView2 SDK checksum mismatch. Remove .cache\webview.zip and retry.'
    }
    Expand-Archive .cache\webview.zip $sdk -Force
    Copy-Item "$sdk\lib\net45\Microsoft.Web.WebView2.Core.dll","$sdk\lib\net45\Microsoft.Web.WebView2.WinForms.dll","$sdk\runtimes\win-x64\native\WebView2Loader.dll" $out -Force
    Copy-Item LICENSE $out
    Copy-Item "$sdk\LICENSE.txt" "$out\WebView2-LICENSE.txt"
    Copy-Item "$sdk\NOTICE.txt" "$out\WebView2-NOTICE.txt"
    $fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    $meta = "$env:WINDIR\System32\WinMetadata"
    $refs = 'System.Runtime','System.Runtime.InteropServices.WindowsRuntime','System.Numerics.Vectors','System.Runtime.WindowsRuntime','System.Numerics','System.Web.Extensions' |
        ForEach-Object { "/r:$_.dll" }
    $packed = [IO.Path]::GetTempFileName()
    try {
        $file = [IO.File]::Create($packed)
        try {
            $gzip = [IO.Compression.GZipStream]::new($file,[IO.Compression.CompressionMode]::Compress)
            try {
                $html = [IO.File]::ReadAllBytes((Resolve-Path 'src\ui.html').Path)
                $gzip.Write($html,0,$html.Length)
            } finally { $gzip.Dispose() }
        } finally { $file.Dispose() }
        & "$fw\csc.exe" /nologo /optimize+ /target:winexe /platform:x64 /codepage:65001 @refs `
            "/r:$meta\Windows.UI.winmd" "/r:$meta\Windows.Foundation.winmd" `
            "/r:$out\Microsoft.Web.WebView2.Core.dll" "/r:$out\Microsoft.Web.WebView2.WinForms.dll" `
            /win32icon:assets\icons\Jade39.ico "/resource:$packed,ui.gz" "/out:$out\Jade39.exe" src\Jade.cs
        if ($LASTEXITCODE) { throw 'Compilation failed' }
    } finally { [IO.File]::Delete($packed) }
    $files = 'Jade39.exe','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll','LICENSE','WebView2-LICENSE.txt','WebView2-NOTICE.txt' |
        ForEach-Object { Join-Path $out $_ }
    Compress-Archive -LiteralPath $files -DestinationPath dist\Jade39-v1.1.0-win-x64.zip -Force
    Get-FileHash dist\Jade39-v1.1.0-win-x64.zip
} finally { Pop-Location }
