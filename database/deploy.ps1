# รันสคริปต์ฐานข้อมูลทั้งหมดตามลำดับ: tables -> procedures -> seed
# ใช้: .\database\deploy.ps1                (อ่าน connection string จาก backend appsettings.Development.json)
#      .\database\deploy.ps1 -ConnectionString "Server=...;Database=IP1_NEWYEAR;User Id=...;Password=..."
param([string]$ConnectionString)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

if (-not $ConnectionString) {
    $cfg = Join-Path $root '..\backend\src\NewYear.Api\appsettings.Development.json'
    $ConnectionString = (Get-Content $cfg -Raw -Encoding UTF8 | ConvertFrom-Json).ConnectionStrings.Default
}

$files = @()
$files += Get-ChildItem (Join-Path $root 'tables') -Filter *.sql | Sort-Object Name
$files += Get-ChildItem (Join-Path $root 'procedures') -Filter *.sql | Sort-Object Name
$files += Get-ChildItem (Join-Path $root 'seed') -Filter *.sql | Sort-Object Name

$conn = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
$conn.Open()
try {
    foreach ($f in $files) {
        $sql = Get-Content $f.FullName -Raw -Encoding UTF8
        $batches = [regex]::Split($sql, '(?im)^\s*GO\s*$') | Where-Object { $_.Trim() }
        foreach ($b in $batches) {
            $cmd = $conn.CreateCommand()
            $cmd.CommandText = $b
            $cmd.CommandTimeout = 120
            [void]$cmd.ExecuteNonQuery()
        }
        Write-Host "OK  $($f.Directory.Name)/$($f.Name)  ($($batches.Count) batches)"
    }
}
finally { $conn.Close() }
