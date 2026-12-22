$ErrorActionPreference = 'Stop'

$msbuild = 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe'
$project = Join-Path $PSScriptRoot 'IAICertification.csproj'

if (-not (Test-Path -LiteralPath $msbuild)) {
    throw "MSBuild Visual Studio tidak ditemukan di $msbuild"
}

# The .NET 11 SDK can import a language service target for this legacy project.
# Publishing does not require that target's unsupported-project marker.
& $msbuild $project /t:Build /p:Configuration=Release /p:DeployOnBuild=true /p:PublishProfile=FolderProfile /p:EnableProjectDataOnBuild=false /p:_ProjectDataShouldWriteUnsupportedMarker=false /nologo /verbosity:minimal
if ($LASTEXITCODE -ne 0) {
    throw "Publish gagal. MSBuild exit code: $LASTEXITCODE"
}

Write-Host "Publish lokal selesai: $(Join-Path $PSScriptRoot 'bin\Release\PublishOutput')"
