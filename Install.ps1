# Windows PowerShell 5.1 or PowerShell 7 on Windows x64
[CmdletBinding()]
param(
    [string]$ProfileDir = (Join-Path $env:APPDATA 'foobar2000-v2'),
    [string]$MusicDir = [Environment]::GetFolderPath('MyMusic'),
    [switch]$StageOnly,
    [switch]$NoStartup
)
$ErrorActionPreference = 'Stop'
$ProfileDir = [IO.Path]::GetFullPath($ProfileDir).TrimEnd('\')
if (!(Test-Path -LiteralPath $MusicDir -PathType Container)) { throw 'Select a music folder with -MusicDir.' }
$music = (Get-Item -LiteralPath $MusicDir).FullName.TrimEnd('\')
$target = Join-Path $ProfileDir 'ibar'
$watch = Join-Path $target 'LibraryWatch'
$exe = Join-Path $watch 'LibraryWatch.exe'
$theme = Join-Path $ProfileDir 'theme.fth'
$component = Join-Path $ProfileDir 'user-components-x64\foo_uie_webview\foo_uie_webview.dll'
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path -LiteralPath $compiler)) { throw 'The .NET Framework 4.x C# compiler is required.' }
if (Test-Path -LiteralPath $target) { throw 'An ibar folder already exists. Move it aside before installing.' }
if (!$StageOnly) {
    if (Get-Process -Name foobar2000 -ErrorAction SilentlyContinue) { throw 'Exit foobar2000 before installing.' }
    if (!(Test-Path -LiteralPath $component)) { throw 'Install the WebView component in the x64 profile first.' }
    if (!$NoStartup) {
        $link = Join-Path ([Environment]::GetFolderPath('Startup')) 'ibar Library.lnk'
        if (Test-Path -LiteralPath $link) { throw 'An ibar Startup link exists. Move it aside or use -NoStartup.' }
    }
} elseif (!$PSBoundParameters.ContainsKey('ProfileDir') -or (Test-Path -LiteralPath $ProfileDir)) {
    throw 'For staging, use -ProfileDir with a new, unused directory.'
}

function Convert-Hex([string]$hex) {
    if ($hex.Length % 2) { throw 'Invalid layout data.' }
    $buffer = [byte[]]::new($hex.Length / 2)
    for ($i=0; $i -lt $buffer.Length; $i++) {
        $buffer[$i] = [Convert]::ToByte($hex.Substring(2*$i,2),16)
    }
    return ,$buffer
}
function Write-Field([IO.BinaryWriter]$writer, [string]$value) {
    $bytes = [Text.Encoding]::UTF8.GetBytes($value)
    $writer.Write([int]$bytes.Length)
    $writer.Write($bytes)
}
function New-Layout($layout) {
    $out = [IO.BinaryWriter]::new([IO.MemoryStream]::new())
    # Standard foobar2000 FTH block checksums.
    $checksum = [Security.Cryptography.MD5]::Create()
    try {
        $out.Write((Convert-Hex $layout.header))
        $out.Write([int]$layout.parts.Count)
        foreach ($part in $layout.parts) {
            if ($part.panel) {
                $panel = [IO.BinaryWriter]::new([IO.MemoryStream]::new())
                $panel.Write((Convert-Hex $part.panel))
                Write-Field $panel (Join-Path $target 'player.html')
                Write-Field $panel $part.caption
                Write-Field $panel (Join-Path $ProfileDir 'foo_uie_webview')
                $panel.Write((Convert-Hex $part.timing))
                Write-Field $panel ('foo_uie_webview-' + [guid]::NewGuid().ToString().Remove(23,1))
                $panel.Write((Convert-Hex $part.options))
                $body = $panel.BaseStream.ToArray()
                $panel.Dispose()
                $container = [IO.BinaryWriter]::new([IO.MemoryStream]::new())
                $container.Write((Convert-Hex $part.container))
                $container.Write([int]$body.Length)
                $container.Write($body)
                $container.Write((Convert-Hex $part.suffix))
                $payload = $container.BaseStream.ToArray()
                $container.Dispose()
            } else { $payload = Convert-Hex $part.data }
            $out.Write((Convert-Hex $part.id))
            $out.Write([int]$payload.Length)
            $out.Write($checksum.ComputeHash($payload))
            $out.Write($payload)
        }
        return ,$out.BaseStream.ToArray()
    } finally { $out.Dispose(); $checksum.Dispose() }
}

$settings = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'settings.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$layout = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'layout.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$bytes = New-Layout $layout
[void][IO.Directory]::CreateDirectory($watch)
foreach ($file in 'player.html','player-controls.js','microsoft-fluent-3.3.0.js','Fluent-LICENSE.txt','noart.svg') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $target
}
$lyrics = Join-Path $ProfileDir 'lyrics'
[void][IO.Directory]::CreateDirectory($lyrics)
$db = [ordered]@{
    root=$music; dir="$target\"; lyricdir="$lyrics\"
    albums=@(); releases=@{}; embedded=@{}; preferences=$settings
}
[IO.File]::WriteAllText("$target\data.js", 'const db='+($db | ConvertTo-Json -Compress -Depth 10)+';')
[IO.File]::WriteAllText("$watch\music-root.txt", "$music\")
[IO.File]::WriteAllBytes("$target\ibar.fth", $bytes)
& $compiler /nologo /target:winexe /optimize+ /r:System.Web.Extensions.dll /r:System.Drawing.dll "/out:$exe" "$PSScriptRoot\LibraryWatch.cs"
if ($LASTEXITCODE -ne 0) { throw 'LibraryWatch compilation failed.' }
$process = Start-Process -FilePath $exe -ArgumentList '--once' -WorkingDirectory $watch -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath "$watch\library-live.json")) { throw 'Could not index the selected music folder.' }
if ($StageOnly) { Write-Output "Staged ibar in $target"; return }
if (Get-Process -Name foobar2000 -ErrorAction SilentlyContinue) { throw 'foobar2000 was opened during setup. Original layout unchanged.' }
if (Test-Path -LiteralPath $theme) {
    $backup = "$target\previous.fth"
    [IO.File]::Replace("$target\ibar.fth",$theme,$backup)
    Copy-Item -LiteralPath $theme -Destination "$target\ibar.fth"
    Write-Output "Original layout saved to $backup"
} else { Copy-Item -LiteralPath "$target\ibar.fth" -Destination $theme }
if (!$NoStartup) {
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($link)
    $shortcut.TargetPath = $exe
    $shortcut.WorkingDirectory = $watch
    $shortcut.Save()
    Start-Process -FilePath $exe -WorkingDirectory $watch -WindowStyle Hidden
}
Write-Output "Installed ibar. Add $music\ to foobar2000's Media Library."
