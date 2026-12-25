# Puts together what the Windows installer carries from 1.8.0 on: the new
# interface (EcclesiaCast.Desktop.Windows, Avalonia) as EcclesiaCast.App.exe and
# the one before (EcclesiaCast.App, WPF) as EcclesiaCast.Anterior.exe, in ONE
# folder, so .NET, VLC, WebView2, Whisper and our own libraries go only once.
#
#   .\installer\armar-dos-interfaces.ps1 -Version 1.8.0
#   iscc /DInterfaces=ambas /DAppVersion=1.8.0 installer\EcclesiaCast.iss
#
# The new one takes the name the program has always had on purpose: shortcuts
# (also the ones pinned to the taskbar), the Windows firewall rule and the
# updater of the versions already installed all point at EcclesiaCast.App.exe.
# An .exe of .NET only starts the .dll written inside it, so renaming it is safe.
#
# With -Interfaces nueva only the new one is left (batch 34, when WPF goes); the
# installer (/DInterfaces=nueva) then deletes what archivos-interfaz-anterior.txt
# lists. That list is checked here on every build with both; -ActualizarLista
# adds what is missing and never forgets what an earlier version installed.
#
# It never opens the program.
param(
    [Parameter(Mandatory = $true)] [string] $Version,
    [string] $Salida = 'publish',                                # inside the repository, or a full path
    [ValidateSet('ambas', 'nueva')] [string] $Interfaces = 'ambas',
    [switch] $ActualizarLista
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$list = Join-Path $PSScriptRoot 'archivos-interfaz-anterior.txt'
if (-not [IO.Path]::IsPathRooted($Salida)) { $Salida = Join-Path $repo $Salida }
if ((Test-Path $Salida) -and (Get-ChildItem $Salida -Force | Select-Object -First 1)) {
    throw "La carpeta $Salida ya tiene algo adentro: vaciala o elegi otra con -Salida."
}

# .NET for WPF brings its own, fuller edition of these, and that is the one that
# stays. Any other difference between the two would mean that one of the
# interfaces runs with a library it was not tried with, so it stops the build.
$fromWpf = 'Microsoft.VisualBasic.dll', 'Microsoft.Win32.SystemEvents.dll',
    'System.Drawing.Common.dll', 'System.Drawing.dll', 'WindowsBase.dll'

# WPF's System.Drawing.Common needs these two, which the new interface does not
# know of: .NET only loads what its deps.json names, even with the file there.
$drawingParts = 'System.Private.Windows.Core.dll', 'System.Private.Windows.GdiPlus.dll'

function Add-ToRuntime([string] $deps, [string[]] $files) {
    $text = [IO.File]::ReadAllText($deps)
    $runtime = [regex]::Match($text, '"runtimepack\.Microsoft\.NETCore\.App\.Runtime\.win-x64/[^"]+":\s*\{\s*"runtime":\s*\{')
    if (-not $runtime.Success) { throw "No encontre las piezas de .NET en $deps." }
    $new = -join ($files | Where-Object { -not $text.Contains("`"$_`"") } | ForEach-Object { "`"$_`": {}," })
    [IO.File]::WriteAllText($deps, $text.Insert($runtime.Index + $runtime.Length, $new))
}

function Publish-Program([string] $project, [string] $to) {
    # Out-Host: what dotnet says must not become the result of the function.
    dotnet publish (Join-Path $repo "src\$project\$project.csproj") `
        --configuration Release --runtime win-x64 --self-contained true `
        -p:PublishSingleFile=false "-p:Version=$Version" `
        -p:VlcWindowsX86Enabled=false -p:VlcWindowsArm64Enabled=false --output $to | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish de $project fallo." }

    # The program is only for x64, and these are never read by anyone. The
    # Bibles and the backgrounds go in through the installer's own choices.
    foreach ($extra in 'runtimes\win-x86', 'runtimes\win-arm64', 'libvlc\win-x86', 'libvlc\win-arm64',
        'bibles', 'fondos', 'libSkiaSharp.pdb', 'libHarfBuzzSharp.pdb',
        'EcclesiaCast.Desktop.exe', 'EcclesiaCast.Desktop.deps.json', 'EcclesiaCast.Desktop.runtimeconfig.json') {
        $path = Join-Path $to $extra
        if (Test-Path $path) { Remove-Item $path -Recurse -Force }
    }
    Get-ChildItem $to -Filter 'Microsoft.Web.WebView2.*.xml' | Remove-Item
}

function Get-RelativeFiles([string] $folder) {
    $root = (Resolve-Path $folder).ProviderPath.TrimEnd('\') + '\'
    Get-ChildItem $folder -Recurse -File | ForEach-Object { $_.FullName.Substring($root.Length) }
}

# Every file the program says it needs is there: .NET refuses to start without a
# library (not without the symbols of Skia and HarfBuzz, 105 MB, left out above).
function Assert-Complete([string] $folder, [string] $program) {
    $deps = Get-Content (Join-Path $folder "$program.deps.json") -Raw | ConvertFrom-Json
    foreach ($target in $deps.targets.PSObject.Properties) {
        foreach ($library in $target.Value.PSObject.Properties) {
            foreach ($kind in 'runtime', 'native', 'resources') {
                if (-not $library.Value.$kind) { continue }
                foreach ($asset in $library.Value.$kind.PSObject.Properties) {
                    $file = Split-Path $asset.Name -Leaf
                    if ($file -like '*.pdb') { continue }
                    if ($kind -eq 'resources') { $file = Join-Path $asset.Value.locale $file }
                    if (-not (Test-Path (Join-Path $folder $file))) { throw "A $program le falta $file." }
                }
            }
        }
    }
}

function Assert-Starts([string] $exe, [string] $dll) {
    $text = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($exe))
    if (-not $text.Contains("$dll`0")) { throw "$exe no abre $dll." }
}

$work = Join-Path $repo ('artifacts\dos-interfaces-' + [Guid]::NewGuid().ToString('N'))
try {
    $new = Join-Path $work 'nueva'
    Publish-Program 'EcclesiaCast.Desktop.Windows' $new
    $whole = $new

    if ($Interfaces -eq 'ambas') {
        $old = Join-Path $work 'anterior'
        Publish-Program 'EcclesiaCast.App' $old

        $newFiles = [Collections.Generic.HashSet[string]]::new([string[]] @(Get-RelativeFiles $new), [StringComparer]::OrdinalIgnoreCase)
        $oldFiles = @(Get-RelativeFiles $old)
        $clash = @($oldFiles | Where-Object {
            $newFiles.Contains($_) -and $fromWpf -notcontains $_ -and
            (Get-FileHash (Join-Path $old $_)).Hash -ne (Get-FileHash (Join-Path $new $_)).Hash })
        if ($clash) { throw "Las dos interfaces traen versiones distintas de: $($clash -join ', ')" }

        # What goes away with the interface before, for the installer that retires it.
        $only = @($oldFiles | Where-Object { -not $newFiles.Contains($_) -and $_ -ne 'EcclesiaCast.App.exe' }) +
            'EcclesiaCast.Anterior.exe' | Sort-Object
        # A line of a file that no longer comes stays: someone may jump from the
        # version that had it. One that the new interface brings now has to go.
        $listed = @(Get-Content $list | Where-Object { $_ })
        if ($ActualizarLista) {
            $listed = @($listed + $only | Where-Object { -not $newFiles.Contains($_) } | Sort-Object -Unique)
            [IO.File]::WriteAllLines($list, [string[]] $listed, (New-Object Text.UTF8Encoding($false)))
        }
        $wrong = @($only | Where-Object { $listed -notcontains $_ }) + @($listed | Where-Object { $newFiles.Contains($_) })
        if ($wrong) {
            throw "installer\archivos-interfaz-anterior.txt no esta al dia (correlo con -ActualizarLista): $($wrong -join ', ')"
        }

        Rename-Item (Join-Path $old 'EcclesiaCast.App.exe') 'EcclesiaCast.Anterior.exe'
        Copy-Item (Join-Path $old '*') $whole -Recurse -Force
        Add-ToRuntime (Join-Path $whole 'EcclesiaCast.Desktop.Windows.deps.json') $drawingParts
        Assert-Complete $whole 'EcclesiaCast.App'
        Assert-Starts (Join-Path $whole 'EcclesiaCast.Anterior.exe') 'EcclesiaCast.App.dll'
    }

    Rename-Item (Join-Path $whole 'EcclesiaCast.Desktop.Windows.exe') 'EcclesiaCast.App.exe'
    Assert-Complete $whole 'EcclesiaCast.Desktop.Windows'
    Assert-Starts (Join-Path $whole 'EcclesiaCast.App.exe') 'EcclesiaCast.Desktop.Windows.dll'

    Copy-Item (Join-Path $repo 'LICENSE') (Join-Path $whole 'LICENSE.txt')
    Copy-Item (Join-Path $repo 'THIRD-PARTY-NOTICES.md') $whole

    # Moved when it is whole: half a program never stays where it was asked for.
    if (Test-Path $Salida) { Remove-Item $Salida }
    New-Item -ItemType Directory -Force (Split-Path -Parent $Salida) | Out-Null
    Move-Item $whole $Salida
    $size = (Get-ChildItem $Salida -Recurse -File | Measure-Object Length -Sum)
    Write-Host "Listo: $Salida ($($size.Count) archivos, $([math]::Round($size.Sum / 1MB)) MB), version $Version, interfaces: $Interfaces"
}
finally {
    if (Test-Path $work) { Remove-Item $work -Recurse -Force }
}
