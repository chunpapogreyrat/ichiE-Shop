<#
.SYNOPSIS
  Demo chịu lỗi: tắt Inventory service → khách VẪN đặt được đơn (đơn "Chờ xử lý", sự kiện OrderPlaced nằm chờ trong hàng đợi
  RabbitMQ) → bật lại Inventory → sự kiện được xử lý tiếp, đơn có lịch sử "Kho đã giữ hàng".
  Tạo một đơn thử thật (khách vãng lai) — hủy ở trang Admin sau khi demo nếu muốn.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts/docker/demo-fault.ps1 -ProductId 2
#>
param(
    [int]$ProductId = 2,
    [string]$Gateway = 'http://localhost:5100',
    [string]$Phone = '0909000111',
    [int]$WaitSeconds = 90
)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
Push-Location $root
try {
    function Get-Order([string]$code) {
        (Invoke-RestMethod -Uri "$Gateway/api/orders/$code`?phone=$Phone" -TimeoutSec 15).data
    }
    function Show-Order($o) {
        Write-Host ("  Đơn {0} — trạng thái: {1}" -f $o.orderCode, $o.orderStatus)
        $o.histories | ForEach-Object { Write-Host ("    · {0} {1}" -f $_.status, $_.note) }
    }

    Write-Host '1) Tắt Inventory service...'
    docker compose stop inventory 2>&1 | Out-Null

    Write-Host "2) Khách đặt sản phẩm #$ProductId trong lúc kho đang tắt..."
    $body = @{
        recipientName = 'Demo chịu lỗi'; recipientPhone = $Phone; shippingAddress = '1 Đường Demo, TP.HCM'
        items = @(@{ productId = $ProductId; quantity = 1 })
    } | ConvertTo-Json -Depth 4
    $created = Invoke-RestMethod -Method Post -Uri "$Gateway/api/orders" -ContentType 'application/json; charset=utf-8' `
        -Body ([System.Text.Encoding]::UTF8.GetBytes($body)) -TimeoutSec 30
    $code = $created.data.orderCode
    Write-Host '   → Đặt hàng THÀNH CÔNG dù kho tắt (Core không gọi trực tiếp Inventory):'
    Show-Order (Get-Order $code)
    Write-Host '   Hàng đợi inventory-order-placed đang giữ sự kiện — xem http://localhost:15672 (Queues).'

    Write-Host '3) Bật lại Inventory service...'
    docker compose start inventory 2>&1 | Out-Null

    Write-Host "4) Chờ kho xử lý sự kiện còn tồn (tối đa $WaitSeconds giây)..."
    $deadline = (Get-Date).AddSeconds($WaitSeconds)
    do {
        Start-Sleep -Seconds 3
        $o = Get-Order $code
        $done = ($o.orderStatus -eq 'Cancelled') -or (@($o.histories | Where-Object { $_.status -eq 'Kho đã giữ hàng' }).Count -gt 0)
    } until ($done -or (Get-Date) -gt $deadline)
    Show-Order $o
    if ($done) { Write-Host '   → Không mất đơn, không mất sự kiện: kho xử lý bù ngay khi chạy lại.' }
    else { Write-Host '   → Chưa thấy kết quả — kiểm "docker compose logs inventory".' }
}
finally {
    Pop-Location
}
