<#
.SYNOPSIS
    Khôi phục CSDL ichiE Shop từ file .bak (và ảnh tải lên từ file .zip nếu có).

.DESCRIPTION
    - Khôi phục ĐÈ lên CSDL đang dùng thì phải truyền -Force (đá mọi kết nối đang mở: SINGLE_USER ... ROLLBACK IMMEDIATE).
      Nên dừng Web API trước khi khôi phục.
    - Khôi phục sang TÊN MỚI (vd để kiểm tra bản sao lưu mà không đụng DB thật): truyền -Database <tên mới>;
      script tự đổi tên file .mdf/.ldf (WITH MOVE) để không đụng file của DB gốc.
    - -UploadsZip: giải nén ảnh tải lên về wwwroot/uploads của Web API (ghi đè file trùng tên).

.EXAMPLE
    .\restore-db.ps1 -BackupFile "C:\...\Backup\IchiEShopDb_Code-20261015-220000.bak" -Database IchiEShopDb_RestoreTest
    .\restore-db.ps1 -BackupFile "...\IchiEShopDb_Code-20261015-220000.bak" -Force -UploadsZip "...\uploads-20261015-220000.zip"
#>
param(
    [Parameter(Mandatory = $true)][string]$BackupFile,
    [string]$Server = ".",
    [string]$Database = "IchiEShopDb_Code",
    [string]$UploadsZip = "",
    [string]$UploadsDir = "",
    [switch]$Force
)
$ErrorActionPreference = "Stop"
# PowerShell 5.1: $PSScriptRoot rỗng trong giá trị mặc định của param ở script có [Parameter(...)] nên tính ở đây
if ([string]::IsNullOrWhiteSpace($UploadsDir)) { $UploadsDir = Join-Path $PSScriptRoot "..\src\IchiEShop.WebApi\wwwroot\uploads" }

function Invoke-Sql([string]$query) {
    $out = & sqlcmd -S $Server -d master -E -b -I -h -1 -W -s "|" -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd lỗi (mã $LASTEXITCODE): $out" }
    return $out
}

$escapedBak = $BackupFile.Replace("'", "''")
$exists = (Invoke-Sql "SELECT COUNT(*) FROM sys.databases WHERE name = N'$Database';" | Select-Object -First 1).Trim() -eq "1"
if ($exists -and -not $Force) {
    throw "CSDL [$Database] đang tồn tại. Thêm -Force để khôi phục đè (mọi dữ liệu hiện tại của [$Database] sẽ bị thay thế), hoặc chọn tên khác bằng -Database."
}

Invoke-Sql "RESTORE VERIFYONLY FROM DISK = N'$escapedBak' WITH CHECKSUM;" | Out-Null

# Đổi tên file vật lý theo tên DB đích để không giẫm lên file của DB gốc
$dataDir = (Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400));" | Select-Object -First 1).Trim()
$logDir = (Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(400));" | Select-Object -First 1).Trim()
$fileList = Invoke-Sql "RESTORE FILELISTONLY FROM DISK = N'$escapedBak';"
$moves = @()
$i = 0
foreach ($line in $fileList) {
    $cols = $line -split "\|"
    if ($cols.Count -lt 3) { continue }
    $logical = $cols[0].Trim(); $type = $cols[2].Trim()
    if ($type -eq "L") { $target = Join-Path $logDir "$Database`_log$i.ldf" } else { $target = Join-Path $dataDir "$Database$i.mdf" }
    $moves += "MOVE N'$($logical.Replace("'", "''"))' TO N'$($target.Replace("'", "''"))'"
    $i++
}
if ($moves.Count -eq 0) { throw "Không đọc được danh sách file trong bản sao lưu." }

Write-Host "==> Khôi phục [$Database] từ $BackupFile"
$restore = "RESTORE DATABASE [$Database] FROM DISK = N'$escapedBak' WITH REPLACE, CHECKSUM, " + ($moves -join ", ") + ";"
if ($exists) {
    Invoke-Sql "ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; $restore ALTER DATABASE [$Database] SET MULTI_USER;" | Out-Null
} else {
    Invoke-Sql $restore | Out-Null
}
Write-Host "    OK."

if (-not [string]::IsNullOrWhiteSpace($UploadsZip)) {
    Write-Host "==> Giải nén ảnh tải lên -> $UploadsDir"
    New-Item -ItemType Directory -Force -Path $UploadsDir | Out-Null
    Expand-Archive -Path $UploadsZip -DestinationPath $UploadsDir -Force
}
Write-Host "Xong. Khởi động lại Web API (migration mới hơn bản sao lưu sẽ tự áp dụng khi API chạy)."
