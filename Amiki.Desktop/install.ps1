# Installs the Amiki desktop helper for you only (no admin rights), or removes it.
#
#   Install or update:   install.ps1 -Amiki https://your-amiki-address
#   Start with Windows:  add -AtSignIn
#   Remove:              install.ps1 -Remove      (your secret folder and its files are left alone)

param(
    [string]$Amiki,
    [switch]$AtSignIn,
    [switch]$Remove
)

$ErrorActionPreference = 'Stop'
$programFolder = Join-Path $env:LOCALAPPDATA 'Programs\AmikiDesktop'
$settingsFolder = Join-Path $env:LOCALAPPDATA 'AmikiDesktop'
$program = Join-Path $programFolder 'Amiki.Desktop.exe'
$startMenu = Join-Path ([Environment]::GetFolderPath('Programs')) 'Amiki Desktop.lnk'
$startup = Join-Path ([Environment]::GetFolderPath('Startup')) 'Amiki Desktop.lnk'

function Stop-Helper {
    Get-Process 'Amiki.Desktop' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $program } | ForEach-Object {
        Stop-Process -Id $_.Id -Force
        $_.WaitForExit()
    }
}

function New-Shortcut([string]$path, [string]$arguments) {
    $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($path)
    $shortcut.TargetPath = $program
    $shortcut.Arguments = $arguments
    $shortcut.WorkingDirectory = $programFolder
    $shortcut.Save()
}

if ($Remove) {
    Stop-Helper
    foreach ($item in $startMenu, $startup, $programFolder, $settingsFolder) {
        if (Test-Path $item) { Remove-Item $item -Recurse -Force }
    }
    Write-Host 'Amiki Desktop is removed. Your secret folder and its files are untouched.'
    return
}

$address = $null
if (-not [Uri]::TryCreate($Amiki, [UriKind]::Absolute, [ref]$address) -or ($address.Scheme -ne 'https' -and $address.Host -ne 'localhost')) {
    throw 'Say where your Amiki is, starting with https://, like: install.ps1 -Amiki https://amiki.example.com'
}

Stop-Helper
dotnet publish (Join-Path $PSScriptRoot 'Amiki.Desktop.csproj') -c Release -o $programFolder --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Building the helper failed, so nothing was started.' }
@{ Amiki = $address.GetLeftPart([UriPartial]::Authority) } | ConvertTo-Json | Set-Content (Join-Path $programFolder 'desktop.json') -Encoding ASCII

New-Shortcut $startMenu ''
if ($AtSignIn) { New-Shortcut $startup '--background' }
elseif (Test-Path $startup) { Remove-Item $startup }

Start-Process $program
Write-Host 'Amiki Desktop is installed and running. Amiki should open in your browser, connected.'
