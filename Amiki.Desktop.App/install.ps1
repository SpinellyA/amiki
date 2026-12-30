# Installs Amy, Amiki's helper on your PC, for you only (no admin rights), updates her, or removes her.
#
#   Install:             install.ps1 -Amiki https://your-amiki-address
#   Start with Windows:  add -AtSignIn
#   Update:              install.ps1 -Update      (keeps your choices; "Update Amy" in Amiki does this too)
#   Remove:              install.ps1 -Remove      (your secret folder and its files are left alone)

param(
    [string]$Amiki,
    [switch]$AtSignIn,
    [switch]$Update,
    [switch]$ShowWindow,
    [switch]$Remove
)

$ErrorActionPreference = 'Stop'
$programFolder = Join-Path $env:LOCALAPPDATA 'Programs\AmikiDesktop'
$settingsFolder = Join-Path $env:LOCALAPPDATA 'AmikiDesktop'
$program = Join-Path $programFolder 'Amy.exe'
$startMenu = Join-Path ([Environment]::GetFolderPath('Programs')) 'Amy.lnk'
$signIn = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'   # Amy's own "Start with Windows" switch uses this too
$log = Join-Path $settingsFolder 'update.log'

function Stop-Helper {
    Get-Process 'Amy' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $program } | ForEach-Object {
        Stop-Process -Id $_.Id -Force
        $_.WaitForExit()
    }
}

function New-Shortcut([string]$path) {
    $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($path)
    $shortcut.TargetPath = $program
    $shortcut.WorkingDirectory = $programFolder
    $shortcut.Save()
}

# Builds beside the current Amy and swaps at the end, so a failed build changes nothing.
function Install-Program([string]$address) {
    $new = "$programFolder.new"
    $old = "$programFolder.old"
    foreach ($leftover in $new, $old) { if (Test-Path $leftover) { Remove-Item $leftover -Recurse -Force } }
    New-Item -ItemType Directory -Force $settingsFolder | Out-Null

    dotnet publish (Join-Path $PSScriptRoot 'Amiki.Desktop.App.csproj') -c Release -o $new --nologo -v quiet | Out-File $log -Encoding utf8
    if ($LASTEXITCODE -ne 0) { throw "Building Amy failed, so nothing was changed. Details are in $log" }
    # The source folder is remembered so she can be updated from Amiki.
    @{ Amiki = $address; Source = $PSScriptRoot } | ConvertTo-Json | Set-Content (Join-Path $new 'desktop.json') -Encoding UTF8

    Stop-Helper
    if (Test-Path $programFolder) { Move-Item $programFolder $old }
    try { Move-Item $new $programFolder }
    catch {
        if (Test-Path $old) {
            Move-Item $old $programFolder
            Start-Process $program '--background'
        }
        throw
    }
    if (Test-Path $old) { Remove-Item $old -Recurse -Force -ErrorAction SilentlyContinue }
}

if ($Remove) {
    Stop-Helper
    # The spare keys stay: without them, encrypted files could be lost for good.
    $settings = if (Test-Path $settingsFolder) { Get-ChildItem $settingsFolder -Force | Where-Object { $_.Name -ne 'keys' } | ForEach-Object { $_.FullName } }
    Remove-ItemProperty $signIn 'Amy' -ErrorAction SilentlyContinue
    foreach ($item in @($startMenu, $programFolder) + @($settings)) {
        if ($item -and (Test-Path $item)) { Remove-Item $item -Recurse -Force }
    }
    Write-Host 'Amy is removed. Your secret folder and its files are untouched. If they are encrypted, they stay encrypted.'
    return
}

if ($Update) {
    try {
        $current = Join-Path $programFolder 'desktop.json'
        if (-not (Test-Path $current)) { throw 'Amy is not installed yet. Use install.ps1 -Amiki https://your-amiki-address' }
        Install-Program (Get-Content $current -Raw -Encoding UTF8 | ConvertFrom-Json).Amiki
        if ($ShowWindow) { Start-Process $program } else { Start-Process $program '--background' }
        Write-Host 'Amy is updated and running again.'
        exit 0
    }
    catch {
        if (Test-Path $settingsFolder) { "$_" | Out-File $log -Append -Encoding utf8 }
        Write-Host "$_"
        exit 1
    }
}

$address = $null
if (-not [Uri]::TryCreate($Amiki, [UriKind]::Absolute, [ref]$address) -or ($address.Scheme -ne 'https' -and $address.Host -ne 'localhost')) {
    throw 'Say where your Amiki is, starting with https://, like: install.ps1 -Amiki https://amiki.example.com'
}

Install-Program $address.GetLeftPart([UriPartial]::Authority)
New-Shortcut $startMenu
if ($AtSignIn) { Set-ItemProperty $signIn 'Amy' "`"$program`" --background" }

Start-Process $program
Write-Host 'Amy is installed and running. Click Open Amiki in her window to connect your browser.'
