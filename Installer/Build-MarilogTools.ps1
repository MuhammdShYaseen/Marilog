<#
  Builds the OCR tools that every Marilog installer puts in C:\Marilog\Tools (see OcrTools.cs):
    python\     embeddable Python + OCRmyPDF   (downloaded)
    tesseract\  Tesseract, languages eng + ara + osd only   (copied from this PC)
    gs\         Ghostscript   (copied from this PC)
  Output: C:\MarilogBuild\Tools and C:\MarilogBuild\MarilogTools.zip
  Run:    powershell -ExecutionPolicy Bypass -File Installer\Build-MarilogTools.ps1
#>
param(
    [string]$PythonVersion = "3.14.11",
    [string]$Out = "C:\MarilogBuild"
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"   # downloads are very slow with the progress bar

function Run([string]$exe, [string[]]$arguments) {
    & $exe @arguments
    if ($LASTEXITCODE -ne 0) { throw "Failed ($LASTEXITCODE): $exe $arguments" }
}

$tools = Join-Path $Out "Tools"
if (Test-Path $tools) { Remove-Item $tools -Recurse -Force }
New-Item -ItemType Directory -Path $tools -Force | Out-Null

# ── 1. Python + OCRmyPDF ──
Write-Host "1/4 Python $PythonVersion + OCRmyPDF" -ForegroundColor Cyan
$python = Join-Path $tools "python"
$pyZip = Join-Path $Out "python-embed.zip"
Invoke-WebRequest "https://www.python.org/ftp/python/$PythonVersion/python-$PythonVersion-embed-amd64.zip" -OutFile $pyZip
Expand-Archive $pyZip -DestinationPath $python

# The embeddable Python ignores installed packages until "import site" is switched on in its ._pth file.
$pth = Get-ChildItem $python -Filter "python*._pth" | Select-Object -First 1
(Get-Content $pth.FullName) -replace '^#\s*import site', 'import site' | Set-Content $pth.FullName -Encoding ASCII

$getPip = Join-Path $Out "get-pip.py"
Invoke-WebRequest "https://bootstrap.pypa.io/get-pip.py" -OutFile $getPip
$py = Join-Path $python "python.exe"
Run $py @($getPip, "--no-warn-script-location")
Run $py @("-m", "pip", "install", "--no-warn-script-location", "ocrmypdf>=17", "pypdfium2")

# ── 2. Tesseract: the program, then only the languages Marilog uses ──
Write-Host "2/4 Tesseract" -ForegroundColor Cyan
$tessSource = "C:\Program Files\Tesseract-OCR"
if (-not (Test-Path "$tessSource\tesseract.exe")) { throw "Tesseract not found in $tessSource" }
$tess = Join-Path $tools "tesseract"
New-Item -ItemType Directory -Path $tess | Out-Null
Get-ChildItem $tessSource | Where-Object { $_.Name -ne "tessdata" } | Copy-Item -Destination $tess -Recurse

$tessdata = Join-Path $tess "tessdata"
New-Item -ItemType Directory -Path $tessdata | Out-Null
# configs, pdf.ttf...: everything but the language files
Get-ChildItem "$tessSource\tessdata" |
    Where-Object { $_.Extension -ne ".traineddata" -and $_.Name -ne "script" } |
    Copy-Item -Destination $tessdata -Recurse
foreach ($lang in "eng", "ara", "osd") {   # osd: page orientation, used by --rotate-pages
    $file = "$tessSource\tessdata\$lang.traineddata"
    if (Test-Path $file) { Copy-Item $file $tessdata }
    else { Invoke-WebRequest "https://github.com/tesseract-ocr/tessdata/raw/main/$lang.traineddata" -OutFile "$tessdata\$lang.traineddata" }
}

# ── 3. Ghostscript: the newest version installed on this PC ──
Write-Host "3/4 Ghostscript" -ForegroundColor Cyan
$gsSource = Get-ChildItem "C:\Program Files\gs" -Directory -Filter "gs*" -ErrorAction SilentlyContinue |
    Sort-Object { [version]$_.Name.Substring(2) } -Descending | Select-Object -First 1
if (-not $gsSource) { throw "Ghostscript not found in C:\Program Files\gs" }
Copy-Item $gsSource.FullName (Join-Path $tools "gs") -Recurse

# ── 4. Check with the same settings Marilog uses (OcrTools.cs), then zip ──
Write-Host "4/4 Check + zip" -ForegroundColor Cyan
$env:PATH = "$tess;$tools\gs\bin;$env:PATH"
$env:TESSDATA_PREFIX = $tessdata
Run $py @("-m", "ocrmypdf", "--version")
Run "$tess\tesseract.exe" @("--list-langs")
Run "$tools\gs\bin\gswin64c.exe" @("--version")

Remove-Item $pyZip, $getPip
$zip = Join-Path $Out "MarilogTools.zip"
if (Test-Path $zip) { Remove-Item $zip }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($tools, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Write-Host ("Done: {0} ({1:N0} MB)" -f $zip, ((Get-Item $zip).Length / 1MB)) -ForegroundColor Green