<#
.SYNOPSIS
  Bật / tắt gửi thư THẬT qua Gmail cho cụm Docker (mã quên mật khẩu, thư đơn hàng).
  Ghi các dòng SMTP_* vào file .env (đã có trong .gitignore). Mật khẩu ứng dụng nhập ẩn, không in ra màn hình,
  không đi qua chat hay git.
.DESCRIPTION
  Cần một "Mật khẩu ứng dụng" (App password) của Gmail: Tài khoản Google → Bảo mật → bật Xác minh 2 bước →
  "Mật khẩu ứng dụng" → tạo mật khẩu 16 ký tự. Mật khẩu đăng nhập Gmail thường KHÔNG dùng được cho SMTP.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts/docker/set-gmail-smtp.ps1          # bật Gmail (hỏi địa chỉ, mật khẩu, tên)
  powershell -ExecutionPolicy Bypass -File scripts/docker/set-gmail-smtp.ps1 -Address shop@gmail.com -Name "ichiE Shop"   # chỉ hỏi mật khẩu
  powershell -ExecutionPolicy Bypass -File scripts/docker/set-gmail-smtp.ps1 -Off     # quay lại Mailpit (thư thử)
  Sau đó:  docker compose up -d identity core
#>
param([switch]$Off, [string]$Address, [string]$Name)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$envFile = Join-Path $root '.env'
if (-not (Test-Path $envFile)) { throw "Chưa có .env — chạy scripts/docker/init-env.ps1 trước." }

# Giữ nguyên mọi dòng khác, bỏ các dòng SMTP_* cũ
$lines = @([System.IO.File]::ReadAllLines($envFile) | Where-Object { $_ -notmatch '^\s*#?\s*SMTP_' -and $_ -notmatch '^# Gửi thư thật qua Gmail' })

if ($Off) {
    $content = ($lines -join "`n").TrimEnd() + "`n"
    [System.IO.File]::WriteAllText($envFile, $content, (New-Object System.Text.UTF8Encoding $false))
    Write-Host "Đã bỏ cấu hình Gmail — thư quay về Mailpit (xem ở http://localhost:5080)."
    Write-Host "Áp dụng:  docker compose up -d identity core"
    exit 0
}

$address = if ($Address) { $Address.Trim() } else { (Read-Host 'Địa chỉ Gmail dùng để gửi thư (vd shop.ichie@gmail.com)').Trim() }
if ($address -notmatch '^[^@\s]+@[^@\s]+\.[^@\s]+$') { throw "Địa chỉ email không hợp lệ: $address" }

$secure = Read-Host 'Mật khẩu ứng dụng 16 ký tự (gõ sẽ không hiện)' -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try { $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
$password = ($password -replace '\s', '')   # Google hiện mật khẩu dạng "abcd efgh ijkl mnop" — bỏ khoảng trắng
if ($password.Length -ne 16) { Write-Warning "Mật khẩu ứng dụng Gmail thường có đúng 16 ký tự (vừa nhập $($password.Length)). Vẫn lưu — nếu gửi lỗi hãy tạo lại." }
if ($password -match '[\$"''`#]') { throw 'Mật khẩu có ký tự đặc biệt ($ " '' ` #) mà .env không chứa an toàn được. Mật khẩu ứng dụng Gmail chỉ gồm chữ — kiểm tra lại.' }

$name = if ($Name) { $Name.Trim() } else { (Read-Host 'Tên người gửi hiện trên thư [ichiE Shop]').Trim() }
if (-not $name) { $name = 'ichiE Shop' }
if ($name -match '[<>"\$`#]') { throw 'Tên người gửi không được chứa các ký tự < > " $ ` #' }

$smtp = @(
    '# Gửi thư thật qua Gmail — ghi bởi scripts/docker/set-gmail-smtp.ps1 (bỏ các dòng SMTP_* để quay lại Mailpit)',
    'SMTP_HOST=smtp.gmail.com',
    'SMTP_PORT=587',
    'SMTP_SECURITY=StartTls',
    "SMTP_USER=$address",
    "SMTP_PASSWORD=$password",
    # Gmail chỉ cho gửi dưới tên chính tài khoản đó (hoặc bí danh đã xác minh) — đặt From trùng địa chỉ đăng nhập
    "SMTP_FROM=$name <$address>"
)
$content = (($lines + $smtp) -join "`n").TrimEnd() + "`n"
# Xuống dòng kiểu Linux (LF), UTF-8 không BOM — giống init-env.ps1, file được Docker đọc.
[System.IO.File]::WriteAllText($envFile, $content, (New-Object System.Text.UTF8Encoding $false))
$password = $null

Write-Host "Đã ghi cấu hình Gmail ($address) vào .env."
Write-Host "Áp dụng:  docker compose up -d identity core"
Write-Host "Thử:      vào http://localhost:5200/Auth/Login#forgot, nhập email của một tài khoản có thật → kiểm tra hộp thư (cả mục Spam)."
