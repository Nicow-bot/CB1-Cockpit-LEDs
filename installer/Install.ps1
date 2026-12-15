# CB1 Cockpit LEDs - installer / uninstaller for SimHub.
# Copies CB1Leds.dll into the SimHub folder (or removes it with -Uninstall).
# Run it through Install.cmd / Uninstall.cmd: it asks for administrator rights itself.
param([switch]$Uninstall, [switch]$Elevated)

Add-Type -AssemblyName System.Windows.Forms
$lang = (Get-Culture).TwoLetterISOLanguageName
function Get-Text([string]$fr, [string]$en, [string]$es) { if ($lang -eq 'fr') { $fr } elseif ($lang -eq 'es') { $es } else { $en } }
function Show-Box([string]$text, [string]$icon = 'Information', [string]$buttons = 'OK') {
    [System.Windows.Forms.MessageBox]::Show($text, 'CB1 Cockpit LEDs', $buttons, $icon)
}

# Droits administrateur : le dossier de SimHub est souvent dans Program Files
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) {
    if ($Elevated) {
        Show-Box (Get-Text "Les droits administrateur ont été refusés : l'installation est annulée." "Administrator rights were refused: installation cancelled." "Se denegaron los permisos de administrador: instalación cancelada.") 'Error' | Out-Null
        exit 1
    }
    $argList = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-Elevated')
    if ($Uninstall) { $argList += '-Uninstall' }
    try { Start-Process powershell -Verb RunAs -ArgumentList $argList | Out-Null } catch {
        Show-Box (Get-Text "Les droits administrateur ont été refusés : l'installation est annulée." "Administrator rights were refused: installation cancelled." "Se denegaron los permisos de administrador: instalación cancelada.") 'Error' | Out-Null
    }
    exit
}

# Dossier de SimHub : registre, puis SimHub ouvert, puis emplacement par défaut, puis on demande
function Find-SimHub {
    $c = @()
    try { $c += (Get-ItemProperty 'HKCU:\Software\SimHub' -ErrorAction Stop).InstallDirectory } catch { }
    foreach ($k in 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*') {
        Get-ItemProperty $k -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -like 'SimHub version*' } | ForEach-Object { $c += $_.InstallLocation }
    }
    Get-Process SimHubWPF -ErrorAction SilentlyContinue | ForEach-Object { try { $c += (Split-Path -Parent $_.Path) } catch { } }
    $c += "${env:ProgramFiles(x86)}\SimHub"
    foreach ($d in $c) { if ($d -and (Test-Path (Join-Path $d 'SimHubWPF.exe'))) { return (Resolve-Path $d).Path } }
    $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
    $dlg.Description = Get-Text "SimHub n'a pas été trouvé. Choisis son dossier (celui qui contient SimHubWPF.exe)." "SimHub was not found. Choose its folder (the one containing SimHubWPF.exe)." "No se encontró SimHub. Elige su carpeta (la que contiene SimHubWPF.exe)."
    while ($dlg.ShowDialog() -eq 'OK') {
        if (Test-Path (Join-Path $dlg.SelectedPath 'SimHubWPF.exe')) { return $dlg.SelectedPath }
        Show-Box (Get-Text "Ce dossier ne contient pas SimHubWPF.exe." "This folder does not contain SimHubWPF.exe." "Esta carpeta no contiene SimHubWPF.exe.") 'Warning' | Out-Null
    }
    return $null
}

try {
    $sh = Find-SimHub
    if (-not $sh) { exit 1 }

    # SimHub doit être fermé, sinon le fichier est verrouillé
    while (Get-Process SimHubWPF -ErrorAction SilentlyContinue) {
        $r = Show-Box (Get-Text "SimHub est ouvert. Ferme-le complètement (y compris dans la zone de notification), puis clique sur OK." "SimHub is running. Close it completely (including from the system tray), then click OK." "SimHub está abierto. Ciérralo por completo (también en la bandeja del sistema) y pulsa Aceptar.") 'Warning' 'OKCancel'
        if ($r -ne 'OK') { exit 1 }
    }

    $target = Join-Path $sh 'CB1Leds.dll'
    if ($Uninstall) {
        if (Test-Path $target) { Remove-Item $target -Force }
        # "PXN CB1" SimHub device definition written by the plugin
        $def = Join-Path $sh 'DevicesDefinitions\User\PXN CB1'
        if (Test-Path (Join-Path $def 'device.json')) { Remove-Item $def -Recurse -Force }
        Show-Box (Get-Text "CB1 Cockpit LEDs a été désinstallé.`nTes réglages restent dans PluginsData\Common (fichier Cb1LedsPlugin.GeneralSettings.json) si tu le réinstalles un jour." "CB1 Cockpit LEDs has been uninstalled.`nYour settings stay in PluginsData\Common (Cb1LedsPlugin.GeneralSettings.json) in case you reinstall it." "CB1 Cockpit LEDs se ha desinstalado.`nTus ajustes se quedan en PluginsData\Common (Cb1LedsPlugin.GeneralSettings.json) por si lo reinstalas.") | Out-Null
        exit 0
    }

    $src = Join-Path (Split-Path -Parent $PSScriptRoot) 'CB1Leds.dll'
    if (-not (Test-Path $src)) { $src = Join-Path $PSScriptRoot 'CB1Leds.dll' }
    if (-not (Test-Path $src)) { throw (Get-Text "CB1Leds.dll est introuvable : décompresse tout le zip avant de lancer l'installation." "CB1Leds.dll not found: extract the whole zip before running the installer." "No se encuentra CB1Leds.dll: descomprime todo el zip antes de instalar.") }
    Unblock-File -Path $src -ErrorAction SilentlyContinue   # fichier téléchargé : Windows le marque comme venant d'Internet
    Copy-Item $src $target -Force
    Unblock-File -Path $target -ErrorAction SilentlyContinue
    if ((Get-FileHash $src).Hash -ne (Get-FileHash $target).Hash) { throw (Get-Text "La copie n'est pas identique." "The copy is not identical." "La copia no es idéntica.") }

    Show-Box (Get-Text "CB1 Cockpit LEDs est installé dans :`n$sh`n`nOuvre SimHub et accepte le nouveau plugin s'il te le demande. La page « CB1 Cockpit LEDs » se trouve dans le menu de gauche (ou dans « Plugins supplémentaires »)." "CB1 Cockpit LEDs is installed in:`n$sh`n`nStart SimHub and accept the new plugin if asked. The 'CB1 Cockpit LEDs' page is in the left menu (or under 'Additional plugins')." "CB1 Cockpit LEDs está instalado en:`n$sh`n`nAbre SimHub y acepta el nuevo plugin si te lo pide. La página «CB1 Cockpit LEDs» está en el menú de la izquierda (o en «Plugins adicionales»).") | Out-Null
} catch {
    Show-Box ((Get-Text "Erreur : " "Error: " "Error: ") + $_.Exception.Message) 'Error' | Out-Null
    exit 1
}
