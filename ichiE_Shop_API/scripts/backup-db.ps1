<#
.SYNOPSIS
    Sao lưu CSDL ichiE Shop (file .bak) + thư mục ảnh người dùng tải lên (file .zip).

.DESCRIPTION
    - CSDL: BACKUP DATABASE ... WITH CHECKSUM, rồi RESTORE VERIFYONLY để chắc file đọc lại được.
      File .bak do chính dịch vụ SQL Server ghi, nên mặc định lưu vào thư mục backup mặc định của instance
      (tài khoản dịch vụ SQL chắc chắn có quyền ghi ở đó). Muốn lưu chỗ khác thì truyền -OutDir và cấp quyền ghi
      cho tài khoản dịch vụ SQL Server (vd NT SERVICE\MSSQLSERVER).
    - Ảnh tải lên (sản phẩm, banner, bài viết, ký gửi) KHÔNG nằm trong CSDL mà ở wwwroot/uploads của Web API —
      phải sao lưu cùng lúc, nếu không khôi phục xong DB sẽ trỏ tới ảnh không còn tồn tại. File .zip do chính
      người chạy script ghi nên để riêng ở -UploadsOutDir (mặc định ichiE_Shop_API/backups, đã .gitignore).
    - Giữ lại -Keep bản gần nhất mỗi loại, xóa bản cũ hơn.

.EXAMPLE
    .\backup-db.ps1
    .\backup-db.ps1 -Server "." -Database IchiEShopDb_Code -Keep 14
#>
param(
    [string]$Server = ".",
    [string]$Database = "IchiEShopDb_Code",
    [string]$OutDir = "",
    [string]$UploadsDir = (Join-Path $PSScriptRoot "..\src\IchiEShop.WebApi\wwwroot\uploads"),
    [string]$UploadsOutDir = (Join-Path $PSScriptRoot "..\backups"),
    [int]$Keep = 7
)
$ErrorActionPreference = "Stop"

function Invoke-Sql([string]$query) {
    $out = & sqlcmd -S $Server -d master -E -b -I -h -1 -W -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd lỗi (mã $LASTEXITCODE): $out" }
    return $out
}

if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw "Không tìm thấy sqlcmd. Cài 'SQL Server Command Line Utilities' rồi chạy lại." }

if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = (Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(400));" | Select-Object -First 1).Trim()
}

$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$bak = Join-Path $OutDir "$Database-$stamp.bak"
$escapedBak = $bak.Replace("'", "''")

Write-Host "==> Sao lưu CSDL [$Database] trên [$Server] -> $bak"
Invoke-Sql "BACKUP DATABASE [$Database] TO DISK = N'$escapedBak' WITH INIT, CHECKSUM, NAME = N'$Database full $stamp';" | Out-Null
Invoke-Sql "RESTORE VERIFYONLY FROM DISK = N'$escapedBak' WITH CHECKSUM;" | Out-Null
Write-Host "    OK - file đã kiểm tra đọc lại được (VERIFYONLY)."

if (Test-Path $UploadsDir) {
    if (Get-ChildItem -Path $UploadsDir -Recurse -File -ErrorAction SilentlyContinue | Select-Object -First 1) {
        New-Item -ItemType Directory -Force -Path $UploadsOutDir | Out-Null
        $zip = Join-Path $UploadsOutDir "uploads-$stamp.zip"
        Write-Host "==> Nén ảnh tải lên $UploadsDir -> $zip"
        Compress-Archive -Path (Join-Path $UploadsDir "*") -DestinationPath $zip -Force
    } else {
        Write-Host "==> Thư mục ảnh tải lên chưa có file nào, bỏ qua."
    }
} else {
    Write-Warning "Không thấy thư mục ảnh tải lên: $UploadsDir (bỏ qua phần ảnh)."
}

# Xoay vòng: giữ $Keep bản mới nhất mỗi loại. Thư mục backup của SQL Server thường chỉ quản trị viên mới xóa được —
# không xóa được thì chỉ cảnh báo, bản sao lưu vừa tạo vẫn an toàn.
foreach ($set in @(@($OutDir, "$Database-*.bak"), @($UploadsOutDir, "uploads-*.zip"))) {
    try { $files = Get-ChildItem -Path $set[0] -Filter $set[1] -ErrorAction Stop }
    catch { Write-Warning "Không đọc được thư mục $($set[0]) để xoay vòng bản cũ (thiếu quyền) - bản vừa tạo vẫn an toàn."; continue }
    $files | Sort-Object LastWriteTime -Descending | Select-Object -Skip $Keep |
        ForEach-Object {
            $name = $_.Name
            try { Remove-Item $_.FullName -Force -ErrorAction Stop; Write-Host "    Xóa bản cũ: $name" }
            catch { Write-Warning "Không xóa được bản cũ $name (thiếu quyền) - xóa tay hoặc chạy script bằng quyền quản trị." }
        }
}
Write-Host "Xong."
