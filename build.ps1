$ErrorActionPreference = "Stop"
$projectDir = $PSScriptRoot
if (-not $projectDir) { $projectDir = Get-Location }

Write-Host "========================================" -ForegroundColor Cyan
Write-Host " Dang build Fruitkha Web (ltwebend)...  " -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

$csc = Join-Path $projectDir "bin\roslyn\csc.exe"
if (-not (Test-Path $csc)) {
    Write-Error "Khong tim thay csc.exe tai $csc"
    exit 1
}

$refs = @(
    "System.dll",
    "System.Core.dll",
    "System.Data.dll",
    "System.Data.DataSetExtensions.dll",
    "System.Drawing.dll",
    "System.Web.dll",
    "System.Web.Extensions.dll",
    "System.Web.Routing.dll",
    "System.Web.Services.dll",
    "System.Xml.dll",
    "System.Xml.Linq.dll",
    "System.ComponentModel.DataAnnotations.dll",
    "System.Configuration.dll",
    (Join-Path $projectDir "bin\EntityFramework.dll"),
    (Join-Path $projectDir "bin\EntityFramework.SqlServer.dll"),
    (Join-Path $projectDir "..\packages\Microsoft.Web.Infrastructure.2.0.0\lib\net40\Microsoft.Web.Infrastructure.dll"),
    (Join-Path $projectDir "..\packages\Microsoft.AspNet.Mvc.5.2.9\lib\net45\System.Web.Mvc.dll"),
    (Join-Path $projectDir "..\packages\Microsoft.AspNet.WebPages.3.2.9\lib\net45\System.Web.Helpers.dll"),
    (Join-Path $projectDir "..\packages\Microsoft.AspNet.WebPages.3.2.9\lib\net45\System.Web.WebPages.dll"),
    (Join-Path $projectDir "..\packages\Microsoft.AspNet.Razor.3.2.9\lib\net45\System.Web.Razor.dll"),
    (Join-Path $projectDir "..\packages\Microsoft.AspNet.Web.Optimization.1.1.3\lib\net40\System.Web.Optimization.dll"),
    (Join-Path $projectDir "..\packages\Newtonsoft.Json.13.0.3\lib\net45\Newtonsoft.Json.dll"),
    (Join-Path $projectDir "..\packages\WebGrease.1.6.0\lib\WebGrease.dll"),
    (Join-Path $projectDir "..\packages\Antlr.3.5.0.2\lib\Antlr3.Runtime.dll")
)

$refArgs = $refs | ForEach-Object { "/r:$_" }

$edmxResDir = Join-Path $projectDir "obj\Debug\edmxResourcesToEmbed\Models"
$resArgs = @(
    "/resource:`"$edmxResDir\Model1.csdl`",Models.Model1.csdl",
    "/resource:`"$edmxResDir\Model1.ssdl`",Models.Model1.ssdl",
    "/resource:`"$edmxResDir\Model1.msl`",Models.Model1.msl"
)

$csFiles = Get-ChildItem -Path $projectDir -Recurse -Filter "*.cs" | Where-Object { $_.FullName -notmatch '\\obj\\' -and $_.FullName -notmatch '\\bin\\' } | Select-Object -ExpandProperty FullName
$outDll = Join-Path $projectDir "bin\ltwebend.dll"

& $csc /target:library /out:$outDll $refArgs $resArgs $csFiles

if ($LASTEXITCODE -eq 0) {
    Write-Host "Build thanh cong 100%! DLL tao tai: $outDll" -ForegroundColor Green
} else {
    Write-Host "Build that bai, ma loi: $LASTEXITCODE" -ForegroundColor Red
    exit $LASTEXITCODE
}