#Requires -RunAsAdministrator

param(
    [ValidateRange(1, 65535)]
    [int]$Port = 5026
)

$ruleName = "DuAnWeb LAN TCP $Port"
$existingRule = Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue

if ($null -eq $existingRule) {
    New-NetFirewallRule `
        -DisplayName $ruleName `
        -Description "Allow phones and computers on the same network to access DuAnWeb." `
        -Direction Inbound `
        -Action Allow `
        -Protocol TCP `
        -LocalPort $Port `
        -Profile Any | Out-Null
} else {
    Set-NetFirewallRule -DisplayName $ruleName -Enabled True -Action Allow -Profile Any | Out-Null
}

Write-Host "DuAnWeb LAN access is enabled on TCP port $Port." -ForegroundColor Green
