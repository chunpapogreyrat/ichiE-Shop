<#
.SYNOPSIS
  Demo "tối ưu mở rộng": gửi N yêu cầu tới Catalog qua Gateway và đếm mỗi bản Catalog trả lời bao nhiêu (header X-Instance).
  Chạy sau: docker compose up -d --scale catalog=3   (đợi ~30 giây cho các bản mới khỏe và Gateway nhận ra).
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts/docker/demo-scale.ps1
  powershell -ExecutionPolicy Bypass -File scripts/docker/demo-scale.ps1 -Requests 60 -OutFile docs/ket-qua-chia-tai.csv
#>
param(
    [int]$Requests = 30,
    [string]$Url = 'http://localhost:5100/api/products?pageSize=1',
    [string]$OutFile
)
$ErrorActionPreference = 'Stop'

# Mã container (= hostname = X-Instance) → tên container (vd ichie-catalog-2)
$names = @{}
try {
    docker ps --filter 'label=com.docker.compose.service=catalog' --format '{{.ID}}|{{.Names}}' | ForEach-Object {
        $p = $_ -split '\|'; $names[$p[0]] = $p[1]
    }
} catch { }

$counts = @{}
$sw = [System.Diagnostics.Stopwatch]::StartNew()
for ($i = 1; $i -le $Requests; $i++) {
    $r = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 15
    # PowerShell 5.1 trả header dạng mảng → lấy phần tử đầu để làm khóa đếm.
    $inst = @($r.Headers['X-Instance'])[0]
    if (-not $inst) { $inst = '(không có X-Instance)' }
    $counts[$inst] = 1 + [int]$counts[$inst]
}
$sw.Stop()

$rows = $counts.GetEnumerator() | Sort-Object Name | ForEach-Object {
    [pscustomobject]@{
        Instance  = $_.Name
        Container = $(if ($names.ContainsKey($_.Name)) { $names[$_.Name] } else { '' })
        Requests  = $_.Value
        Percent   = '{0:N1}%' -f (100.0 * $_.Value / $Requests)
    }
}
Write-Host ("{0} yêu cầu tới {1} trong {2:N0} ms — {3} bản Catalog trả lời:" -f $Requests, $Url, $sw.ElapsedMilliseconds, $counts.Count)
$rows | Format-Table -AutoSize
if ($OutFile) {
    $rows | Export-Csv -Path $OutFile -NoTypeInformation -Encoding UTF8
    Write-Host "Đã ghi $OutFile"
}
