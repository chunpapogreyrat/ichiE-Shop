<#
.SYNOPSIS
  Bật / tắt trợ lý AI trong khung chat (Claude API) cho cụm Docker.
  Ghi ANTHROPIC_API_KEY và các dòng ASSISTANT_* vào file .env (đã có trong .gitignore). Khóa nhập ẩn, không in ra màn hình,
  không đi qua chat hay git.
.DESCRIPTION
  Cần một khóa API tạo ở Claude Console (https://platform.claude.com) → API keys; tài khoản phải nạp tiền trước.
  Nên đặt thêm giới hạn chi tiêu theo tháng ở Claude Console → Limits. Giải thích chi phí: docs/trien-khai.md §4.1j.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts/docker/set-claude-key.ps1                  # hỏi khóa, dùng Haiku 5.5 (rẻ nhất)
  powershell -ExecutionPolicy Bypass -File scripts/docker/set-claude-key.ps1 -Model sonnet    # đổi mô hình (haiku | sonnet | opus)
  powershell -ExecutionPolicy Bypass -File scripts/docker/set-claude-key.ps1 -Off             # tắt AI, khung chat chỉ còn Zalo / Messenger
  Sau đó:  docker compose up -d --no-deps core
#>
param([switch]$Off, [ValidateSet('haiku', 'sonnet', 'opus')][string]$Model = 'haiku')
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$envFile = Join-Path $root '.env'
if (-not (Test-Path $envFile)) { throw "Chưa có .env — chạy scripts/docker/init-env.ps1 trước." }

# Giữ nguyên mọi dòng khác (kể cả hạn mức ASSISTANT_*_LIMIT tự đặt), chỉ thay khóa và mô hình
$lines = @([System.IO.File]::ReadAllLines($envFile) | Where-Object { $_ -notmatch '^\s*(ANTHROPIC_API_KEY|ASSISTANT_MODEL)\s*=' -and $_ -notmatch '^# Trợ lý AI trong khung chat' })

function Save-Env([string[]]$All) {
    # Xuống dòng kiểu Linux (LF), UTF-8 không BOM — giống init-env.ps1, file được Docker đọc.
    [System.IO.File]::WriteAllText($envFile, ($All -join "`n").TrimEnd() + "`n", (New-Object System.Text.UTF8Encoding $false))
}

if ($Off) {
    Save-Env $lines
    Write-Host "Đã bỏ khóa Claude API — khung chat chỉ còn Zalo / Messenger."
    Write-Host "Áp dụng:  docker compose up -d --no-deps core"
    exit 0
}

$secure = Read-Host 'Khóa Claude API (bắt đầu bằng sk-ant-, gõ hoặc dán sẽ không hiện)' -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try { $key = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
$key = $key.Trim()
if ($key -notmatch '^sk-ant-[A-Za-z0-9_\-]{20,}$') { throw 'Khóa không đúng dạng sk-ant-... — sao chép lại ở Claude Console → API keys.' }

$modelId = "claude-$Model-5-5"
Save-Env ($lines + @(
    '# Trợ lý AI trong khung chat — ghi bởi scripts/docker/set-claude-key.ps1 (tắt: thêm -Off)',
    "ANTHROPIC_API_KEY=$key",
    "ASSISTANT_MODEL=$modelId"
))
$key = $null

Write-Host "Đã lưu khóa Claude API vào .env, dùng mô hình $modelId."
Write-Host "Áp dụng:  docker compose up -d --no-deps core"
Write-Host "Thử:      mở http://localhost:5200, bấm nút chat góc phải → Hỏi AI."
