# Builds the test edition of the new interface for Windows: a .zip that runs without
# installing .NET and keeps everything in a data folder of its own, so it never
# touches the library of the installed program (see Services/TestEdition.cs).
#
#   .\installer\armar-prueba-windows.ps1 -Carpeta D:\pruebas -Nombre EcclesiaCast-prueba
#
# It never opens the program.
param(
    [Parameter(Mandatory = $true)] [string] $Carpeta,      # where the .zip is left
    [string] $Nombre = 'EcclesiaCast-prueba-windows',      # name of the .zip, without extension
    [string] $CarpetaDeDatos = 'EcclesiaCast-Prueba',      # folder of its data, inside %APPDATA%
    [string] $Version                                      # default: the newest in CHANGELOG.md
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

# The same rule as the program's: only «EcclesiaCast-Something», never the real folder.
if ($CarpetaDeDatos -notmatch '\AEcclesiaCast-[A-Za-z0-9_-]+\z') {
    throw "La carpeta de datos tiene que llamarse EcclesiaCast-Algo (llego: '$CarpetaDeDatos')."
}
# It also names the folder inside the .zip: «..» would publish outside the work folder.
if ($Nombre -notmatch '\A[A-Za-z0-9][A-Za-z0-9._-]*(?<!\.)\z') {
    throw "El nombre '$Nombre' no sirve: usa letras, numeros, puntos y guiones."
}
if (-not $Version) {
    $found = Select-String -Path (Join-Path $repo 'CHANGELOG.md') -Pattern '^## \[(\d+\.\d+\.\d+[^\]]*)\]' |
        Select-Object -First 1
    if (-not $found) { throw 'No encontre la version en CHANGELOG.md; pasala con -Version.' }
    $Version = $found.Matches[0].Groups[1].Value
}

New-Item -ItemType Directory -Force $Carpeta | Out-Null
$zip = Join-Path (Resolve-Path $Carpeta) "$Nombre.zip"
if (Test-Path $zip) { throw "Ya existe $zip; borralo o elegi otro nombre." }

$work = Join-Path ([IO.Path]::GetTempPath()) ("ecclesiacast-armar-prueba-" + [Guid]::NewGuid().ToString('N'))
$app = Join-Path $work $Nombre
try {
    dotnet publish (Join-Path $repo 'src\EcclesiaCast.Desktop.Windows\EcclesiaCast.Desktop.Windows.csproj') `
        --configuration Release --runtime win-x64 --self-contained true `
        -p:PublishSingleFile=false -p:TestEdition=true "-p:Version=$Version" `
        -p:VlcWindowsX86Enabled=false -p:VlcWindowsArm64Enabled=false --output $app
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish fallo.' }

    # Desktop's own executable comes along with the reference: it is not the Windows program.
    foreach ($extra in 'EcclesiaCast.Desktop.exe', 'EcclesiaCast.Desktop.runtimeconfig.json',
        'EcclesiaCast.Desktop.deps.json', 'Microsoft.Web.WebView2.Core.xml') {
        $path = Join-Path $app $extra
        if (Test-Path $path) { Remove-Item $path }
    }
    if (-not (Test-Path (Join-Path $app 'EcclesiaCast.Desktop.Windows.exe'))) {
        throw 'No quedo el programa en lo publicado.'
    }

    [IO.File]::WriteAllText((Join-Path $app 'EcclesiaCast-edicion-de-prueba.txt'), $CarpetaDeDatos)
    Copy-Item (Join-Path $repo 'LICENSE') (Join-Path $app 'LICENSE.txt')
    Copy-Item (Join-Path $repo 'THIRD-PARTY-NOTICES.md') $app
    $leeme = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'prueba-windows-LEEME.txt'), [Text.Encoding]::UTF8)
    [IO.File]::WriteAllText((Join-Path $app 'LEEME.txt'), $leeme.Replace('@CARPETA@', $CarpetaDeDatos),
        (New-Object Text.UTF8Encoding($true)))

    # Our own symbols are for whoever writes the program.
    Get-ChildItem $app -Filter '*.pdb' -Recurse | Remove-Item

    # Made apart and moved when it is whole: half a .zip never stays where it was asked for.
    $made = Join-Path $work 'armado.zip'
    Compress-Archive -Path $app -DestinationPath $made
    Move-Item $made $zip
    $mb = [math]::Round((Get-Item $zip).Length / 1MB)
    Write-Host "Listo: $zip ($mb MB), version $Version, datos en %APPDATA%\$CarpetaDeDatos"
}
finally {
    if (Test-Path $work) { Remove-Item $work -Recurse -Force }
}
