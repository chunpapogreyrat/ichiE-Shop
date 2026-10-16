<#
.SYNOPSIS
    Chỉ cho dải IP của Cloudflare vào cổng web của máy chủ (cách B — không dùng Cloudflare Tunnel).

.DESCRIPTION
    Khi đặt site sau Cloudflare (DNS "Proxied", đám mây cam) mà máy chủ vẫn mở cổng 443/80 cho mọi IP, kẻ xấu biết IP
    thật của máy chủ có thể vào thẳng, bỏ qua tường lửa/giới hạn tần suất của Cloudflare. Script này:
      1. Tải danh sách IP mới nhất từ https://www.cloudflare.com/ips-v4 và /ips-v6.
      2. Tạo (hoặc thay) luật Windows Firewall "ichiE - Cloudflare only (TCP <ports>)" cho phép vào các cổng đó chỉ từ
         dải Cloudflare.
      3. Tắt các luật "World Wide Web Services (HTTP/HTTPS Traffic-In)" mặc định của IIS (đang mở cho mọi IP).
    Chạy bằng PowerShell quyền quản trị. Chạy lại định kỳ (vd mỗi tháng) để cập nhật dải IP.
    Dùng Cloudflare Tunnel (cách A, docs/trien-khai.md §11.3) thì KHÔNG cần script này — máy chủ không mở cổng nào.

.EXAMPLE
    .\cloudflare-firewall.ps1
    .\cloudflare-firewall.ps1 -Ports 443
#>
param(
    [int[]]$Ports = @(80, 443)
)
$ErrorActionPreference = "Stop"

$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw "Cần chạy PowerShell bằng quyền quản trị (Run as administrator)."
}

Write-Host "==> Tải danh sách IP Cloudflare"
$v4 = (Invoke-RestMethod -Uri "https://www.cloudflare.com/ips-v4" -UseBasicParsing) -split "`n" | ForEach-Object { $_.Trim() } | Where-Object { $_ }
$v6 = (Invoke-RestMethod -Uri "https://www.cloudflare.com/ips-v6" -UseBasicParsing) -split "`n" | ForEach-Object { $_.Trim() } | Where-Object { $_ }
$ranges = @($v4) + @($v6)
if ($ranges.Count -lt 10) { throw "Danh sách IP tải về bất thường ($($ranges.Count) dải) — dừng để tránh tự khóa máy chủ." }
Write-Host "    $($v4.Count) dải IPv4, $($v6.Count) dải IPv6"

$name = "ichiE - Cloudflare only (TCP $($Ports -join ','))"
Get-NetFirewallRule -DisplayName $name -ErrorAction SilentlyContinue | Remove-NetFirewallRule
New-NetFirewallRule -DisplayName $name -Direction Inbound -Action Allow -Protocol TCP `
    -LocalPort $Ports -RemoteAddress $ranges -Profile Any | Out-Null
Write-Host "==> Đã tạo luật: $name"

# Luật mặc định của IIS mở cổng web cho mọi IP — tắt để luật trên là đường vào duy nhất.
$iisRules = Get-NetFirewallRule -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -like "World Wide Web Services (HTTP*Traffic-In)" -and $_.Enabled -eq "True" }
foreach ($r in $iisRules) { Disable-NetFirewallRule -Name $r.Name; Write-Host "    Tắt luật mặc định: $($r.DisplayName)" }

Write-Host "Xong. Kiểm: từ máy ngoài Cloudflare, mở https://<IP-thật-máy-chủ> phải không kết nối được; https://ichie.vn vẫn vào bình thường."
