$ErrorActionPreference = 'Stop'
$testScript = Join-Path $PSScriptRoot 'Test.ps1'
if (-not (Test-Path -LiteralPath $testScript)) { throw 'The unified Test.ps1 entry point is missing.' }
. (Join-Path $PSScriptRoot 'Test.Common.ps1')
$sourceFixture = New-TestDirectory
try {
    $owned = Join-Path $sourceFixture 'tools'
    $unowned = Join-Path $sourceFixture 'dist\ReadArticles\userdata'
    New-Item -ItemType Directory -Path $owned, $unowned -Force | Out-Null
    Set-Content -LiteralPath (Join-Path $owned 'valid.ps1') -Value 'Write-Host "ok"' -Encoding ASCII
    Set-Content -LiteralPath (Join-Path $unowned 'invalid.ps1') -Value 'if (' -Encoding ASCII
    Test-PowerShellSource $sourceFixture
    Set-Content -LiteralPath (Join-Path $owned 'invalid.ps1') -Value 'if (' -Encoding ASCII
    $rejected = $false
    try { Test-PowerShellSource $sourceFixture } catch { $rejected = $true }
    if (-not $rejected) { throw 'Invalid project PowerShell source was accepted.' }
    Write-Host 'PASS PowerShell source checking is limited to tools'
}
finally { Remove-TestDirectory $sourceFixture }
$global:workflowForceFailure = $false
function global:dotnet { $global:LASTEXITCODE = if ($global:workflowForceFailure) { 1 } else { 0 } }
function global:powershell.exe { $global:LASTEXITCODE = 0 }
try {
    $output = & $testScript -Suite Core *>&1 | Out-String
    if ($output -notmatch 'Failed: 0') { throw 'Core checks did not report success.' }
    Write-Host 'PASS successful commands produce a passing summary'
    $global:workflowForceFailure = $true
    $rejected = $false
    try { & $testScript -Suite Core *> $null } catch { $rejected = $true }
    if (-not $rejected) { throw 'A failed native test was accepted.' }
    Write-Host 'PASS failed native commands reject the test run'
    $global:workflowForceFailure = $false
    $output = & $testScript -Suite Full *>&1 | Out-String
    if ($output -notmatch 'Passed: 5; Failed: 0; Skipped: 0') { throw 'Full suite did not run from the unified test data directory.' }
    Write-Host 'PASS Full suite runs from unified test data without external paths'
}
finally {
    Remove-Item Function:\dotnet, Function:\powershell.exe
    Remove-Variable workflowForceFailure -Scope Global
}
