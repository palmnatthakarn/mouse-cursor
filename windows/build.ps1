# สร้าง TinyCursor-Setup.exe และไฟล์ zip สำหรับแจก ด้วยตัวคอมไพล์ที่มากับ Windows ไม่ต้องติดตั้งอะไรเพิ่ม
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot; $root = Split-Path $here; $fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $tmp = Join-Path ([IO.Path]::GetTempPath()) 'TinyCursorBuild'
New-Item -ItemType Directory -Force $tmp | Out-Null
$common = '/nologo', '/codepage:65001', '/optimize', '/platform:anycpu', "/lib:$fw\WPF", '/r:PresentationCore.dll', '/r:WindowsBase.dll', '/r:PresentationFramework.dll', '/r:System.Xaml.dll', '/r:System.Web.Extensions.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll'
$art = "$here\Canvas.cs", "$here\Look.cs", "$here\Pet.cs"
& "$fw\csc.exe" $common /nowarn:0649 "/out:$tmp\dev.exe" $art "$here\Dev.cs"; if ($LASTEXITCODE) { throw 'dev build failed' }
& "$tmp\dev.exe" icon "$tmp\app.ico"
$res = "/res:$root\index.html,index.html", "/res:$root\cat-cursor.js,cat-cursor.js", "/res:$tmp\app.ico,icon"
$pdf = Get-ChildItem $root -Filter '*.pdf' | Select-Object -First 1; if ($pdf) { Copy-Item $pdf.FullName "$tmp\manual.pdf"; $res += "/res:$tmp\manual.pdf,manual.pdf" }
& "$fw\csc.exe" $common /target:winexe "/win32icon:$tmp\app.ico" "/win32manifest:$here\app.manifest" $res "/out:$root\TinyCursor-Setup.exe" $art "$here\Win.cs" "$here\Overlay.cs" "$here\Voice.cs" "$here\Config.cs" "$here\Program.cs" "$here\Setup.cs"; if ($LASTEXITCODE) { throw 'build failed' }
Get-Item "$root\TinyCursor-Setup.exe" | Select-Object Name, Length
# ไฟล์แจก: ตัวติดตั้งกับคู่มือ
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$out = "$root\download"; New-Item -ItemType Directory -Force $out | Out-Null; $zip = "$out\TinyCursor-1.0.0.zip"; if (Test-Path $zip) { Remove-Item $zip }
$z = [IO.Compression.ZipFile]::Open($zip, 'Create', [Text.Encoding]::UTF8)
try { foreach ($f in @("$root\TinyCursor-Setup.exe") + @($pdf | ForEach-Object FullName)) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $f, (Split-Path $f -Leaf)) } } finally { $z.Dispose() }
Get-FileHash $zip | Select-Object Hash, Path | Format-List
