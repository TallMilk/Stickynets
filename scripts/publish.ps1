param([string]$Destination = (Join-Path $PSScriptRoot '../publish'))
$ErrorActionPreference = 'Stop'
dotnet publish (Join-Path $PSScriptRoot '../Stickynets.App/Stickynets.App.csproj') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false -p:DebugType=None -p:DebugSymbols=false -o $Destination
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
