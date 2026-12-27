# Build under a fresh temporary directory. No changes to the active profile.
$ErrorActionPreference = 'Stop'
$dir = Join-Path ([IO.Path]::GetTempPath()) ('ibar test ' + [guid]::NewGuid())
$music = Join-Path $dir 'Test music'
$stage = Join-Path $dir ('Profile ' + [char]0x00e9)
[void][IO.Directory]::CreateDirectory($music)
& "$PSScriptRoot\Install.ps1" -MusicDir $music -ProfileDir $stage -StageOnly
$target = Join-Path $stage 'ibar'
$watch = Join-Path $target 'LibraryWatch'
if (Test-Path -LiteralPath "$stage\theme.fth") { throw 'Staging must not activate a theme.' }
foreach ($file in 'player.html','noart.svg','player-controls.js','microsoft-fluent-3.3.0.js','data.js','ibar.fth') {
    if (!(Test-Path -LiteralPath "$target\$file")) { throw "Missing $file" }
}
$js = [IO.File]::ReadAllText("$target\data.js")
$db = $js.Substring(9,$js.Length-10) | ConvertFrom-Json
if ($db.root -ne $music -or $db.dir -ne "$target\" -or $db.albums.Count) { throw 'Invalid local paths or catalog.' }
$index = [IO.File]::ReadAllText("$watch\library-live.json") | ConvertFrom-Json
if ($index.added.Count) { throw 'Expected an empty index.' }
# Simulate a one-second STREAMINFO header for the metadata reader. No recorded audio.
$disc = Join-Path $music 'Example\Disc 2'
[void][IO.Directory]::CreateDirectory($disc)
$sample = [byte[]]::new(43)
([byte[]](102,76,97,67,128,0,0,34)).CopyTo($sample,0)
([byte[]](10,196,66,240,0,0,172,68)).CopyTo($sample,18)
[IO.File]::WriteAllBytes("$disc\01.flac",$sample)
$job = Start-Process -FilePath "$watch\LibraryWatch.exe" -WindowStyle Hidden -Wait -PassThru -ArgumentList '--once'
$index = [IO.File]::ReadAllText("$watch\library-live.json") | ConvertFrom-Json
if ($job.ExitCode -or $index.added.Count -ne 1 -or $index.added[0].file -ne 'Example\Disc 2\01.flac' -or $index.added[0].dur -ne 1) { throw 'Scanner test failed.' }
$reader = [IO.BinaryReader]::new([IO.File]::OpenRead("$target\ibar.fth"))
$md5 = [Security.Cryptography.MD5]::Create()
try {
    [void]$reader.ReadBytes(16)
    $count = $reader.ReadInt32()
    if ($count -ne 5) { throw 'Incorrect FTH section count.' }
    for ($i=0; $i -lt $count; $i++) {
        [void]$reader.ReadBytes(16)
        $length = $reader.ReadInt32()
        $sum = [BitConverter]::ToString($reader.ReadBytes(16))
        $blob = $reader.ReadBytes($length)
        if ($sum -ne [BitConverter]::ToString($md5.ComputeHash($blob))) { throw 'FTH checksum mismatch.' }
        if ($i -eq 2) {
            $end = 24 + [BitConverter]::ToInt32($blob,20)
            $n = [BitConverter]::ToInt32($blob,44)
            if ($end+51 -ne $length -or [Text.Encoding]::UTF8.GetString($blob,48,$n) -ne "$target\player.html") { throw 'WebView layout mismatch.' }
        }
    }
    if ($reader.BaseStream.Position -ne $reader.BaseStream.Length) { throw 'Unexpected FTH data.' }
} finally { $reader.Dispose(); $md5.Dispose() }
Write-Output "PASS - portable paths, assets, library scan and native layout. Disposable test folder is $dir"
