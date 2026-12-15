# Build solution (kèm biên dịch view), chạy test, tuỳ chọn dựng lại CSDL thử trên LocalDB.
# Cách dùng (từ thư mục gốc repo):
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\kiem-tra.ps1 [-ResetDb] [-Filter "FullyQualifiedName~Ten"]
# Chỉ đụng tới (localdb)\MSSQLLocalDB, không đụng máy chủ trong Web.config.
param(
    [switch]$ResetDb,
    [string]$Filter
)

$ErrorActionPreference = 'Stop'
# Chạy trên thư mục hiện tại nếu đó là một bản sao repo (có file .sln), không thì trên repo chứa script.
$root = if (Test-Path (Join-Path (Get-Location) 'LTWeb-Nhom_2-QLBanVePTDL.sln')) { (Get-Location).Path } else { Split-Path -Parent $PSScriptRoot }
Set-Location $root

function Stop-Loi([string]$buoc) {
    Write-Host "KIEM TRA: LOI o buoc $buoc"
    exit 1
}

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vsPath = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
if (-not $vsPath) { Stop-Loi 'tim Visual Studio' }
$msbuild = Join-Path $vsPath 'MSBuild\Current\Bin\MSBuild.exe'
$vstest = Join-Path $vsPath 'Common7\IDE\Extensions\TestPlatform\vstest.console.exe'

if ($ResetDb) {
    Write-Host '== Dung lai CSDL tren LocalDB'
    sqllocaldb start MSSQLLocalDB | Out-Null
    foreach ($sql in @(
        'CSDL_QLBanVePTDL.sql',
        'CSDL_ThanhToan_ALTER.sql',
        'CSDL_LoTrinhXeKhach_ALTER.sql',
        'Alter_tblTinTuc_Add_MaDiaDiem.sql',
        'CSDL_GoogleLogin_ALTER.sql',
        'CSDL_ThongBao_ALTER.sql'
    )) {
        if (Test-Path $sql) {
            sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -l 60 -f 65001 -i $sql | Out-Null
            if ($LASTEXITCODE -ne 0) { Stop-Loi "chay $sql" }
            Write-Host "   da chay $sql"
        }
    }
}

Write-Host '== Restore'
& $msbuild LTWeb-Nhom_2-QLBanVePTDL.sln -t:restore -p:RestorePackagesConfig=true -v:quiet -nologo
if ($LASTEXITCODE -ne 0) { Stop-Loi 'restore' }

Write-Host '== Build (kem bien dich view)'
& $msbuild LTWeb-Nhom_2-QLBanVePTDL.sln -p:Configuration=Debug -p:MvcBuildViews=true -v:minimal -nologo -clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { Stop-Loi 'build' }

$testDll = Join-Path $root 'LTWeb-Nhom_2-QLBanVePTDL.Tests\bin\Debug\LTWeb-Nhom_2-QLBanVePTDL.Tests.dll'
if (Test-Path $testDll) {
    Write-Host '== Test'
    $testArgs = @($testDll)
    if ($Filter) { $testArgs += "/TestCaseFilter:$Filter" }
    & $vstest @testArgs
    if ($LASTEXITCODE -ne 0) { Stop-Loi 'test' }
} else {
    Write-Host '== Chua co project test, bo qua buoc test'
}

Write-Host 'KIEM TRA: OK'
exit 0
