<#
.SYNOPSIS
  Bật / tắt trợ lý AI trong khung chat cho cụm Docker: Gemini miễn phí (mặc định) hoặc Claude trả tiền.
  Ghi ASSISTANT_API_KEY và ASSISTANT_MODEL vào file .env (đã có trong .gitignore). Khóa nhập ẩn, không in ra màn hình,
  không đi qua chat hay git.
.DESCRIPTION
  Gemini (miễn phí, không cần thẻ): tạo khóa ở https://aistudio.google.com/apikey. Đừng bật thanh toán cho dự án đó.
  Claude (trả tiền): tạo khóa ở https://platform.claude.com, phải nạp tiền trước.
  Hạn mức, chi phí, điều khoản: docs/trien-khai.md §4.1j.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts/docker/set-ai-key.ps1                  # hỏi khóa Gemini
  powershell -ExecutionPolicy Bypass -File scripts/docker/set-ai-key.ps1 -Model haiku     # dùng Claude (haiku | sonnet | opus)
  powershell -ExecutionPolicy Bypass -File scripts/docker/set-ai-key.ps1 -Off             # tắt AI, khung chat chỉ còn Zalo / Messenger
  Sau đó:  docker compose up -d --no-deps core
#>
param([switch]$Off, [ValidateSet('gemini', 'haiku', 'sonnet', 'opus')][string]$Model = 'gemini')
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$envFile = Join-Path $root '.env'
if (-not (Test-Path $envFile)) { throw "Chưa có .env — chạy scripts/docker/init-env.ps1 trước." }

# Giữ nguyên mọi dòng khác (kể cả hạn mức ASSISTANT_*_LIMIT tự đặt), chỉ thay khóa và mô hình
$lines = @([System.IO.File]::ReadAllLines($envFile) | Where-Object { $_ -notmatch '^\s*(ASSISTANT_API_KEY|ANTHROPIC_API_KEY|ASSISTANT_MODEL)\s*=' -and $_ -notmatch '^# Trợ lý AI trong khung chat' })

function Save-Env([string[]]$All) {
    # Xuống dòng kiểu Linux (LF), UTF-8 không BOM — giống init-env.ps1, file được Docker đọc.
    [System.IO.File]::WriteAllText($envFile, ($All -join "`n").TrimEnd() + "`n", (New-Object System.Text.UTF8Encoding $false))
}

if ($Off) {
    Save-Env $lines
    Write-Host "Đã bỏ khóa AI — khung chat chỉ còn Zalo / Messenger."
    Write-Host "Áp dụng:  docker compose up -d --no-deps core"
    exit 0
}

$gemini = $Model -eq 'gemini'
$name = if ($gemini) { 'Gemini' } else { 'Claude' }
$secure = Read-Host "Dán khóa $name API một lần rồi bấm Enter (chỉ hiện dấu *)" -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try { $key = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
$key = $key.Trim()
if ($key.Length -gt $(if ($gemini) { 100 } else { 200 })) { throw "Khóa dài $($key.Length) ký tự, có vẻ bị dán nhiều lần — chạy lại lệnh và dán đúng một lần." }
if ($key -notmatch '^[A-Za-z0-9_.\-]{20,}$') { throw 'Khóa không đúng dạng (phải từ 20 ký tự, không có khoảng trắng) — sao chép lại rồi chạy lại lệnh.' }
if ($gemini -eq $key.StartsWith('sk-ant-')) { throw "Đây không phải khóa $name. Khóa Claude bắt đầu bằng sk-ant-, dùng kèm -Model haiku; khóa Gemini thì không cần -Model." }

$modelId = if ($gemini) { 'gemini-3.5-flash-lite,gemini-3.6-flash' } else { "claude-$Model-5-5" }
Save-Env ($lines + @(
    '# Trợ lý AI trong khung chat — ghi bởi scripts/docker/set-ai-key.ps1 (tắt: thêm -Off)',
    "ASSISTANT_API_KEY=$key",
    "ASSISTANT_MODEL=$modelId"
))
$key = $null

Write-Host "Đã lưu khóa $name vào .env, dùng mô hình $modelId."
Write-Host "Áp dụng:  docker compose up -d --no-deps core"
Write-Host "Thử:      mở http://localhost:5200, bấm nút chat góc phải → Hỏi AI."
