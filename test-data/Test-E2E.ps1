# =============================================================================
# Insurance EIS Integration System - E2E Test Script (PowerShell)
# =============================================================================
# This script tests the complete end-to-end flow of the Insurance EIS system:
# 1. Submit feed via REST API
# 2. Poll for processing status
# 3. Verify completion
#
# PREREQUISITES:
# - Application running on https://localhost:5001 (or update $BaseUrl)
# - SQL Server LocalDB running
# - Azure Service Bus configured (or use learning transport for testing)
#
# USAGE:
#   .\Test-E2E.ps1
#   .\Test-E2E.ps1 -FeedType Policy
#   .\Test-E2E.ps1 -TestInvalidFeed
#   .\Test-E2E.ps1 -TestXXEAttack
# =============================================================================

param(
    [ValidateSet('Policy', 'Billing', 'Claims', 'All')]
    [string]$FeedType = 'All',

    [string]$BaseUrl = 'https://localhost:5001',

    [string]$ApiKey = 'dev-api-key-12345-DO-NOT-USE-IN-PRODUCTION',

    [switch]$TestInvalidFeed,

    [switch]$TestXXEAttack,

    [int]$MaxPollAttempts = 30,

    [int]$PollIntervalSeconds = 2
)

# Colors for output
$SuccessColor = 'Green'
$ErrorColor = 'Red'
$InfoColor = 'Cyan'
$WarningColor = 'Yellow'

function Write-TestHeader {
    param([string]$Message)
    Write-Host "`n===============================================================================" -ForegroundColor $InfoColor
    Write-Host $Message -ForegroundColor $InfoColor
    Write-Host "===============================================================================`n" -ForegroundColor $InfoColor
}

function Write-TestStep {
    param([string]$Message)
    Write-Host "[STEP] $Message" -ForegroundColor $InfoColor
}

function Write-TestSuccess {
    param([string]$Message)
    Write-Host "[SUCCESS] $Message" -ForegroundColor $SuccessColor
}

function Write-TestError {
    param([string]$Message)
    Write-Host "[ERROR] $Message" -ForegroundColor $ErrorColor
}

function Write-TestWarning {
    param([string]$Message)
    Write-Host "[WARNING] $Message" -ForegroundColor $WarningColor
}

function Submit-Feed {
    param(
        [string]$XmlFilePath,
        [string]$FeedName
    )

    Write-TestStep "Submitting $FeedName feed..."

    # Read XML content
    $xmlContent = Get-Content $XmlFilePath -Raw

    # Create request body
    $body = @{
        xmlContent = $xmlContent
        feedIdentifier = "TEST-$(Get-Date -Format 'yyyyMMdd-HHmmss')-$FeedName"
    } | ConvertTo-Json

    # Submit feed
    try {
        $response = Invoke-RestMethod -Uri "$BaseUrl/api/feed" `
            -Method Post `
            -Headers @{ "X-API-Key" = $ApiKey; "Content-Type" = "application/json" } `
            -Body $body `
            -SkipCertificateCheck

        Write-TestSuccess "Feed submitted successfully!"
        Write-Host "  Feed Identifier: $($response.feedIdentifier)" -ForegroundColor $InfoColor
        Write-Host "  Feed Type: $($response.feedType)" -ForegroundColor $InfoColor
        Write-Host "  Status: $($response.status)" -ForegroundColor $InfoColor
        Write-Host "  Feed Processing Log ID: $($response.feedProcessingLogId)" -ForegroundColor $InfoColor

        return $response
    }
    catch {
        Write-TestError "Failed to submit feed: $_"
        Write-Host "Response: $($_.Exception.Response)" -ForegroundColor $ErrorColor
        if ($_.ErrorDetails.Message) {
            Write-Host "Details: $($_.ErrorDetails.Message)" -ForegroundColor $ErrorColor
        }
        return $null
    }
}

function Get-FeedStatus {
    param([string]$FeedIdentifier)

    try {
        $response = Invoke-RestMethod -Uri "$BaseUrl/api/feed/$FeedIdentifier" `
            -Method Get `
            -Headers @{ "X-API-Key" = $ApiKey } `
            -SkipCertificateCheck

        return $response
    }
    catch {
        Write-TestError "Failed to get feed status: $_"
        return $null
    }
}

function Wait-ForFeedCompletion {
    param(
        [string]$FeedIdentifier,
        [int]$MaxAttempts = 30,
        [int]$IntervalSeconds = 2
    )

    Write-TestStep "Polling for feed completion (max $MaxAttempts attempts, $IntervalSeconds second intervals)..."

    for ($i = 1; $i -le $MaxAttempts; $i++) {
        $status = Get-FeedStatus -FeedIdentifier $FeedIdentifier

        if ($status) {
            $currentStatus = $status.status
            Write-Host "  Attempt $i/$MaxAttempts - Status: $currentStatus" -ForegroundColor $InfoColor

            if ($currentStatus -eq 'Completed') {
                Write-TestSuccess "Feed processing completed!"
                Write-Host "  Feed Type: $($status.feedType)" -ForegroundColor $InfoColor
                Write-Host "  Received At: $($status.receivedAt)" -ForegroundColor $InfoColor
                Write-Host "  Completed At: $($status.completedAt)" -ForegroundColor $InfoColor
                Write-Host "  Retry Count: $($status.retryCount)" -ForegroundColor $InfoColor
                return $status
            }
            elseif ($currentStatus -eq 'Failed') {
                Write-TestError "Feed processing failed!"
                Write-Host "  Error Details: $($status.errorDetails)" -ForegroundColor $ErrorColor
                Write-Host "  Retry Count: $($status.retryCount)" -ForegroundColor $ErrorColor
                return $status
            }
        }

        if ($i -lt $MaxAttempts) {
            Start-Sleep -Seconds $IntervalSeconds
        }
    }

    Write-TestWarning "Feed did not complete within $MaxAttempts attempts"
    return $null
}

function Test-ValidFeed {
    param([string]$Type)

    Write-TestHeader "Testing Valid $Type Feed - Complete E2E Flow"

    $xmlFile = "test-data/sample-$($Type.ToLower())-feed-valid.xml"

    if (-not (Test-Path $xmlFile)) {
        Write-TestError "Sample XML file not found: $xmlFile"
        return
    }

    # Step 1: Submit feed
    $submitResponse = Submit-Feed -XmlFilePath $xmlFile -FeedName $Type

    if (-not $submitResponse) {
        Write-TestError "Feed submission failed"
        return
    }

    # Step 2: Wait for completion
    $finalStatus = Wait-ForFeedCompletion `
        -FeedIdentifier $submitResponse.feedIdentifier `
        -MaxAttempts $MaxPollAttempts `
        -IntervalSeconds $PollIntervalSeconds

    if ($finalStatus -and $finalStatus.status -eq 'Completed') {
        Write-TestSuccess "E2E test passed for $Type feed!"
    }
    else {
        Write-TestError "E2E test failed for $Type feed"
    }
}

function Test-InvalidFeed {
    Write-TestHeader "Testing Invalid Feed (Missing Required Fields)"

    $xmlFile = "test-data/sample-policy-feed-invalid.xml"

    if (-not (Test-Path $xmlFile)) {
        Write-TestError "Sample XML file not found: $xmlFile"
        return
    }

    Write-TestStep "Submitting invalid feed (should fail XSD validation)..."

    $xmlContent = Get-Content $xmlFile -Raw
    $body = @{
        xmlContent = $xmlContent
        feedIdentifier = "TEST-INVALID-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
    } | ConvertTo-Json

    try {
        $response = Invoke-RestMethod -Uri "$BaseUrl/api/feed" `
            -Method Post `
            -Headers @{ "X-API-Key" = $ApiKey; "Content-Type" = "application/json" } `
            -Body $body `
            -SkipCertificateCheck

        Write-TestError "Invalid feed was accepted (should have been rejected!)"
    }
    catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        if ($statusCode -eq 400) {
            Write-TestSuccess "Invalid feed was correctly rejected with 400 Bad Request"
            if ($_.ErrorDetails.Message) {
                $errorDetails = $_.ErrorDetails.Message | ConvertFrom-Json
                Write-Host "  Validation Errors:" -ForegroundColor $InfoColor
                if ($errorDetails.validationErrors) {
                    foreach ($error in $errorDetails.validationErrors) {
                        Write-Host "    - $error" -ForegroundColor $WarningColor
                    }
                }
            }
        }
        else {
            Write-TestError "Unexpected error: $statusCode - $_"
        }
    }
}

function Test-XXEAttack {
    Write-TestHeader "Testing XXE Attack Prevention"

    $xmlFile = "test-data/sample-xxe-attack.xml"

    if (-not (Test-Path $xmlFile)) {
        Write-TestError "Sample XML file not found: $xmlFile"
        return
    }

    Write-TestStep "Attempting XXE attack (should be blocked by FluentValidation)..."

    $xmlContent = Get-Content $xmlFile -Raw
    $body = @{
        xmlContent = $xmlContent
        feedIdentifier = "TEST-XXE-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
    } | ConvertTo-Json

    try {
        $response = Invoke-RestMethod -Uri "$BaseUrl/api/feed" `
            -Method Post `
            -Headers @{ "X-API-Key" = $ApiKey; "Content-Type" = "application/json" } `
            -Body $body `
            -SkipCertificateCheck

        Write-TestError "XXE attack was not blocked (SECURITY ISSUE!)"
    }
    catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        if ($statusCode -eq 400) {
            Write-TestSuccess "XXE attack was correctly blocked with 400 Bad Request"
            if ($_.ErrorDetails.Message) {
                Write-Host "  Error: $($_.ErrorDetails.Message)" -ForegroundColor $InfoColor
            }
        }
        else {
            Write-TestError "Unexpected error: $statusCode - $_"
        }
    }
}

function Test-Authentication {
    Write-TestHeader "Testing API Authentication"

    # Test 1: Missing API Key
    Write-TestStep "Test 1: Request without API key (should return 401)..."
    try {
        $response = Invoke-RestMethod -Uri "$BaseUrl/api/feed" `
            -Method Post `
            -Headers @{ "Content-Type" = "application/json" } `
            -Body '{"xmlContent": "<test/>"}' `
            -SkipCertificateCheck

        Write-TestError "Request without API key was accepted (should be rejected!)"
    }
    catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        if ($statusCode -eq 401) {
            Write-TestSuccess "Missing API key correctly rejected with 401 Unauthorized"
        }
        else {
            Write-TestError "Unexpected error: $statusCode"
        }
    }

    # Test 2: Invalid API Key
    Write-TestStep "Test 2: Request with invalid API key (should return 401)..."
    try {
        $response = Invoke-RestMethod -Uri "$BaseUrl/api/feed" `
            -Method Post `
            -Headers @{ "X-API-Key" = "invalid-key"; "Content-Type" = "application/json" } `
            -Body '{"xmlContent": "<test/>"}' `
            -SkipCertificateCheck

        Write-TestError "Invalid API key was accepted (should be rejected!)"
    }
    catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        if ($statusCode -eq 401) {
            Write-TestSuccess "Invalid API key correctly rejected with 401 Unauthorized"
        }
        else {
            Write-TestError "Unexpected error: $statusCode"
        }
    }
}

# =============================================================================
# Main Execution
# =============================================================================

Write-Host "`n"
Write-Host "===============================================================================" -ForegroundColor $InfoColor
Write-Host "  Insurance EIS Integration System - E2E Test Suite" -ForegroundColor $InfoColor
Write-Host "===============================================================================" -ForegroundColor $InfoColor
Write-Host "  Base URL: $BaseUrl" -ForegroundColor $InfoColor
Write-Host "  API Key: $($ApiKey.Substring(0, 20))..." -ForegroundColor $InfoColor
Write-Host "===============================================================================`n" -ForegroundColor $InfoColor

# Test authentication
Test-Authentication

# Test specific scenarios
if ($TestInvalidFeed) {
    Test-InvalidFeed
}
elseif ($TestXXEAttack) {
    Test-XXEAttack
}
else {
    # Test valid feeds
    if ($FeedType -eq 'All') {
        Test-ValidFeed -Type 'Policy'
        Test-ValidFeed -Type 'Billing'
        Test-ValidFeed -Type 'Claims'
    }
    else {
        Test-ValidFeed -Type $FeedType
    }
}

Write-Host "`n===============================================================================" -ForegroundColor $InfoColor
Write-Host "  Test Suite Complete" -ForegroundColor $InfoColor
Write-Host "===============================================================================`n" -ForegroundColor $InfoColor
