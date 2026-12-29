param([version]$Version = '3.10.9.11', [switch]$VerifyOnly)
$ErrorActionPreference = 'Stop'
try {
    $arch = if (($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') -or ($env:PROCESSOR_ARCHITEW6432 -eq 'ARM64')) { 'x86' } elseif ([Environment]::Is64BitOperatingSystem) { 'x64' } else { 'x86' }
    $thumb = '15033EC71C0DFE43EEA266A92E43442DD6AD7DA7'
    $cert = Join-Path $PSScriptRoot 'BiliUWP.cer'
    $app = Join-Path $PSScriptRoot "BiliUWP-$arch.appx"
    $files = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot "Dependencies\$arch") -File -Filter '*.appx')
    if ($files.Count -ne 5 -or !(Test-Path -LiteralPath $app)) { throw '缺少应用或依赖。' }
    $installed = @(Get-AppxPackage -PackageTypeFilter Framework | Where-Object { $_.Architecture -eq $arch })
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $missing = @()
    foreach ($f in $files) {
        $zip = [IO.Compression.ZipFile]::OpenRead($f.FullName)
        try {
            $reader = New-Object IO.StreamReader($zip.GetEntry('AppxManifest.xml').Open())
            try { $id = ([xml]$reader.ReadToEnd()).Package.Identity } finally { $reader.Dispose() }
        } finally { $zip.Dispose() }
        if ($id.ProcessorArchitecture -ne $arch -or $id.Publisher -ne 'CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US') { throw "依赖身份不匹配 $($f.Name)" }
        if (!($installed | Where-Object { $_.Name -eq $id.Name -and [version]$_.Version -ge [version]$id.Version })) { $missing += $f.FullName }
    }
    $old = Get-AppxPackage -Name 'BiliUWP.NativeRepair'
    foreach ($f in $files) {
        if ((Get-AuthenticodeSignature -LiteralPath $f.FullName).Status -ne 'Valid') { throw "依赖签名无效 $($f.Name)" }
    }
    $before = Get-AuthenticodeSignature -LiteralPath $app
    if ($before.SignerCertificate.Thumbprint -ne $thumb -or $before.Status -notin 'Valid','NotTrusted','UnknownError') { throw '应用签名不匹配。' }
    if ($VerifyOnly) { Write-Output "OK $Version $arch"; exit 0 }
    if ($old -and [version]$old.Version -gt $Version) { throw '已安装更高版本。为保护应用数据，安装程序不会降级或卸载。' }
    if ($old -and [version]$old.Version -eq $Version -and $old.Status -eq 'Ok') { exit 0 }
    if (!(Test-Path "Cert:\LocalMachine\TrustedPeople\$thumb")) {
        Write-Host "非官方修复版签名证书 $thumb"
        if ((Read-Host '是否将此证书添加至本机受信任人？输入 Y 继续') -ne 'Y') { exit 1 }
        $stream = [IO.File]::OpenRead($cert)
        try {
            if ((Get-FileHash -Algorithm SHA256 -InputStream $stream).Hash -ne 'C6C19B82F7B9E22EF303D40596511486D7C08CB34F4CFA304C4C9D9DCD66E58F') { throw '证书校验失败。' }
            $tool = Join-Path ([Environment]::SystemDirectory) 'certutil.exe'
            $p = Start-Process -FilePath $tool -ArgumentList @('-addstore','TrustedPeople',('"'+$cert+'"')) -Verb RunAs -WorkingDirectory ([Environment]::SystemDirectory) -WindowStyle Hidden -Wait -PassThru
            if ($p.ExitCode -ne 0) { throw '证书未导入，已取消安装。' }
        } finally { $stream.Dispose() }
    }
    $sig = Get-AuthenticodeSignature -LiteralPath $app
    if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Thumbprint -ne $thumb) { throw "签名验证失败 $($sig.Status)" }
    $options = @{Path=$app}
    if ($missing.Count) { $options.DependencyPath=$missing }
    Add-AppxPackage @options
    $current = Get-AppxPackage -Name 'BiliUWP.NativeRepair'
    if (!$current -or $current.Status -ne 'Ok' -or [version]$current.Version -ne $Version) { throw '未检测到目标版本，请检查应用注册状态。' }
    Write-Host '安装成功。'
    exit 0
} catch {
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'error.txt'), $_.Exception.Message)
    Write-Warning $_.Exception.Message
    exit 1
}
