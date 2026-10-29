<#
.SYNOPSIS
  Tạo file .env cho docker-compose.yml (một lần trên mỗi máy): mật khẩu SQL Server (sa), mật khẩu RabbitMQ và khóa ký JWT
  của Identity service — đều sinh ngẫu nhiên. File .env đã có trong .gitignore, KHÔNG đưa lên git, không in giá trị ra màn hình.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts/docker/init-env.ps1
  powershell -ExecutionPolicy Bypass -File scripts/docker/init-env.ps1 -Force   # tạo lại (mọi phiên đăng nhập cũ mất hiệu lực)
#>
param([switch]$Force)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$envFile = Join-Path $root '.env'

if ((Test-Path $envFile) -and -not $Force) {
    Write-Host ".env đã có ($envFile) — giữ nguyên. Muốn tạo lại: thêm -Force (lưu ý: đổi mật khẩu sa khi CSDL Docker đã tạo thì phải xóa volume: docker compose down -v)."
    exit 0
}

function New-Secret([int]$length) {
    # Chỉ chữ + số: không vướng ký tự đặc biệt của chuỗi kết nối (;) hay của Compose ($). Có đủ hoa / thường / số cho chính sách mật khẩu SQL Server.
    $chars = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789'.ToCharArray()
    $bytes = New-Object byte[] $length
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $body = -join ($bytes | ForEach-Object { $chars[$_ % $chars.Length] })
    return "Ie7" + $body
}

Write-Host 'Đang sinh khóa ký JWT (RSA 2048) bằng Identity service...'
$identity = Join-Path $root 'src\Services\Identity\IchiEShop.Identity.Api'
$keyOutput = & dotnet run --project $identity --no-launch-profile -- --generate-signing-key
if ($LASTEXITCODE -ne 0) { throw 'Không sinh được khóa ký JWT (cần .NET 10 SDK).' }
$signingKey = ($keyOutput | Where-Object { $_ -match '^[A-Za-z0-9+/=]{200,}$' } | Select-Object -Last 1)
if (-not $signingKey) { throw 'Không đọc được khóa ký JWT từ kết quả của Identity.' }

$content = @"
# Bí mật cho docker-compose.yml — sinh bởi scripts/docker/init-env.ps1. KHÔNG đưa lên git.
SQL_SA_PASSWORD=$(New-Secret 24)
RABBITMQ_USER=ichie
RABBITMQ_PASSWORD=$(New-Secret 24)
JWT_SIGNING_KEY=$signingKey
"@
# Xuống dòng kiểu Linux (LF) — file được Docker (Linux) đọc.
[System.IO.File]::WriteAllText($envFile, ($content -replace "`r`n", "`n") + "`n", (New-Object System.Text.UTF8Encoding $false))
Write-Host "Đã tạo $envFile (mật khẩu sa, RabbitMQ, khóa ký JWT). Tiếp theo: docker compose up -d --build"
