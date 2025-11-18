#!/bin/bash
# =============================================================================
# Insurance EIS Integration System - E2E Test Script (Bash)
# =============================================================================
# This script tests the complete end-to-end flow of the Insurance EIS system:
# 1. Submit feed via REST API
# 2. Poll for processing status
# 3. Verify completion
#
# PREREQUISITES:
# - Application running on https://localhost:5001 (or update BASE_URL)
# - SQL Server LocalDB running
# - Azure Service Bus configured (or use learning transport for testing)
# - jq installed for JSON parsing: sudo apt-get install jq  or  brew install jq
#
# USAGE:
#   chmod +x test-e2e.sh
#   ./test-e2e.sh
#   ./test-e2e.sh policy
#   ./test-e2e.sh billing
#   ./test-e2e.sh claims
#   ./test-e2e.sh invalid
#   ./test-e2e.sh xxe
#   ./test-e2e.sh auth
# =============================================================================

# Configuration
BASE_URL="${BASE_URL:-https://localhost:5001}"
API_KEY="${API_KEY:-dev-api-key-12345-DO-NOT-USE-IN-PRODUCTION}"
MAX_POLL_ATTEMPTS=30
POLL_INTERVAL_SECONDS=2

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

# Functions
print_header() {
    echo ""
    echo -e "${CYAN}===============================================================================${NC}"
    echo -e "${CYAN}$1${NC}"
    echo -e "${CYAN}===============================================================================${NC}"
    echo ""
}

print_step() {
    echo -e "${CYAN}[STEP]${NC} $1"
}

print_success() {
    echo -e "${GREEN}[SUCCESS]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

# Check if jq is installed
if ! command -v jq &> /dev/null; then
    print_error "jq is not installed. Please install it first:"
    echo "  Ubuntu/Debian: sudo apt-get install jq"
    echo "  macOS: brew install jq"
    exit 1
fi

submit_feed() {
    local xml_file=$1
    local feed_name=$2

    print_step "Submitting $feed_name feed..."

    # Read XML content and escape it for JSON
    xml_content=$(cat "$xml_file" | jq -Rs .)

    # Create request body
    feed_id="TEST-$(date +%Y%m%d-%H%M%S)-$feed_name"
    body=$(jq -n \
        --arg xml "$xml_content" \
        --arg id "$feed_id" \
        '{xmlContent: $xml, feedIdentifier: $id}')

    # Submit feed
    response=$(curl -s -w "\n%{http_code}" -k \
        -X POST "$BASE_URL/api/feed" \
        -H "X-API-Key: $API_KEY" \
        -H "Content-Type: application/json" \
        -d "$body")

    http_code=$(echo "$response" | tail -n1)
    body=$(echo "$response" | sed '$d')

    if [ "$http_code" == "202" ]; then
        print_success "Feed submitted successfully!"
        feed_identifier=$(echo "$body" | jq -r '.feedIdentifier')
        feed_type=$(echo "$body" | jq -r '.feedType')
        status=$(echo "$body" | jq -r '.status')
        log_id=$(echo "$body" | jq -r '.feedProcessingLogId')

        echo -e "  ${CYAN}Feed Identifier:${NC} $feed_identifier"
        echo -e "  ${CYAN}Feed Type:${NC} $feed_type"
        echo -e "  ${CYAN}Status:${NC} $status"
        echo -e "  ${CYAN}Feed Processing Log ID:${NC} $log_id"

        echo "$feed_identifier"
    else
        print_error "Failed to submit feed (HTTP $http_code)"
        echo "$body" | jq '.' 2>/dev/null || echo "$body"
        echo ""
    fi
}

get_feed_status() {
    local feed_id=$1

    response=$(curl -s -w "\n%{http_code}" -k \
        -X GET "$BASE_URL/api/feed/$feed_id" \
        -H "X-API-Key: $API_KEY")

    http_code=$(echo "$response" | tail -n1)
    body=$(echo "$response" | sed '$d')

    if [ "$http_code" == "200" ]; then
        echo "$body"
    else
        echo ""
    fi
}

wait_for_completion() {
    local feed_id=$1

    print_step "Polling for feed completion (max $MAX_POLL_ATTEMPTS attempts, $POLL_INTERVAL_SECONDS second intervals)..."

    for ((i=1; i<=MAX_POLL_ATTEMPTS; i++)); do
        status_response=$(get_feed_status "$feed_id")

        if [ -n "$status_response" ]; then
            current_status=$(echo "$status_response" | jq -r '.status')
            echo -e "  ${CYAN}Attempt $i/$MAX_POLL_ATTEMPTS - Status: $current_status${NC}"

            if [ "$current_status" == "Completed" ]; then
                print_success "Feed processing completed!"
                feed_type=$(echo "$status_response" | jq -r '.feedType')
                received_at=$(echo "$status_response" | jq -r '.receivedAt')
                completed_at=$(echo "$status_response" | jq -r '.completedAt')
                retry_count=$(echo "$status_response" | jq -r '.retryCount')

                echo -e "  ${CYAN}Feed Type:${NC} $feed_type"
                echo -e "  ${CYAN}Received At:${NC} $received_at"
                echo -e "  ${CYAN}Completed At:${NC} $completed_at"
                echo -e "  ${CYAN}Retry Count:${NC} $retry_count"
                return 0
            elif [ "$current_status" == "Failed" ]; then
                print_error "Feed processing failed!"
                error_details=$(echo "$status_response" | jq -r '.errorDetails')
                retry_count=$(echo "$status_response" | jq -r '.retryCount')

                echo -e "  ${RED}Error Details:${NC} $error_details"
                echo -e "  ${CYAN}Retry Count:${NC} $retry_count"
                return 1
            fi
        fi

        if [ $i -lt $MAX_POLL_ATTEMPTS ]; then
            sleep $POLL_INTERVAL_SECONDS
        fi
    done

    print_warning "Feed did not complete within $MAX_POLL_ATTEMPTS attempts"
    return 1
}

test_valid_feed() {
    local feed_type=$1

    print_header "Testing Valid $feed_type Feed - Complete E2E Flow"

    xml_file="test-data/sample-${feed_type,,}-feed-valid.xml"

    if [ ! -f "$xml_file" ]; then
        print_error "Sample XML file not found: $xml_file"
        return 1
    fi

    # Step 1: Submit feed
    feed_id=$(submit_feed "$xml_file" "$feed_type")

    if [ -z "$feed_id" ]; then
        print_error "Feed submission failed"
        return 1
    fi

    # Step 2: Wait for completion
    if wait_for_completion "$feed_id"; then
        print_success "E2E test passed for $feed_type feed!"
        return 0
    else
        print_error "E2E test failed for $feed_type feed"
        return 1
    fi
}

test_invalid_feed() {
    print_header "Testing Invalid Feed (Missing Required Fields)"

    xml_file="test-data/sample-policy-feed-invalid.xml"

    if [ ! -f "$xml_file" ]; then
        print_error "Sample XML file not found: $xml_file"
        return 1
    fi

    print_step "Submitting invalid feed (should fail XSD validation)..."

    xml_content=$(cat "$xml_file" | jq -Rs .)
    feed_id="TEST-INVALID-$(date +%Y%m%d-%H%M%S)"
    body=$(jq -n \
        --arg xml "$xml_content" \
        --arg id "$feed_id" \
        '{xmlContent: $xml, feedIdentifier: $id}')

    response=$(curl -s -w "\n%{http_code}" -k \
        -X POST "$BASE_URL/api/feed" \
        -H "X-API-Key: $API_KEY" \
        -H "Content-Type: application/json" \
        -d "$body")

    http_code=$(echo "$response" | tail -n1)
    body=$(echo "$response" | sed '$d')

    if [ "$http_code" == "400" ]; then
        print_success "Invalid feed was correctly rejected with 400 Bad Request"
        echo -e "  ${CYAN}Validation Errors:${NC}"
        echo "$body" | jq '.validationErrors[]?' 2>/dev/null | sed 's/^/    - /'
    else
        print_error "Invalid feed was accepted (should have been rejected!) HTTP: $http_code"
    fi
}

test_xxe_attack() {
    print_header "Testing XXE Attack Prevention"

    xml_file="test-data/sample-xxe-attack.xml"

    if [ ! -f "$xml_file" ]; then
        print_error "Sample XML file not found: $xml_file"
        return 1
    fi

    print_step "Attempting XXE attack (should be blocked by FluentValidation)..."

    xml_content=$(cat "$xml_file" | jq -Rs .)
    feed_id="TEST-XXE-$(date +%Y%m%d-%H%M%S)"
    body=$(jq -n \
        --arg xml "$xml_content" \
        --arg id "$feed_id" \
        '{xmlContent: $xml, feedIdentifier: $id}')

    response=$(curl -s -w "\n%{http_code}" -k \
        -X POST "$BASE_URL/api/feed" \
        -H "X-API-Key: $API_KEY" \
        -H "Content-Type: application/json" \
        -d "$body")

    http_code=$(echo "$response" | tail -n1)
    body=$(echo "$response" | sed '$d')

    if [ "$http_code" == "400" ]; then
        print_success "XXE attack was correctly blocked with 400 Bad Request"
        echo -e "  ${CYAN}Error:${NC}"
        echo "$body" | jq '.' 2>/dev/null || echo "$body"
    else
        print_error "XXE attack was not blocked (SECURITY ISSUE!) HTTP: $http_code"
    fi
}

test_authentication() {
    print_header "Testing API Authentication"

    # Test 1: Missing API Key
    print_step "Test 1: Request without API key (should return 401)..."
    response=$(curl -s -w "\n%{http_code}" -k \
        -X POST "$BASE_URL/api/feed" \
        -H "Content-Type: application/json" \
        -d '{"xmlContent": "<test/>"}')

    http_code=$(echo "$response" | tail -n1)

    if [ "$http_code" == "401" ]; then
        print_success "Missing API key correctly rejected with 401 Unauthorized"
    else
        print_error "Unexpected HTTP code: $http_code (expected 401)"
    fi

    # Test 2: Invalid API Key
    print_step "Test 2: Request with invalid API key (should return 401)..."
    response=$(curl -s -w "\n%{http_code}" -k \
        -X POST "$BASE_URL/api/feed" \
        -H "X-API-Key: invalid-key" \
        -H "Content-Type: application/json" \
        -d '{"xmlContent": "<test/>"}')

    http_code=$(echo "$response" | tail -n1)

    if [ "$http_code" == "401" ]; then
        print_success "Invalid API key correctly rejected with 401 Unauthorized"
    else
        print_error "Unexpected HTTP code: $http_code (expected 401)"
    fi
}

# =============================================================================
# Main Execution
# =============================================================================

echo ""
print_header "Insurance EIS Integration System - E2E Test Suite"
echo -e "${CYAN}  Base URL:${NC} $BASE_URL"
echo -e "${CYAN}  API Key:${NC} ${API_KEY:0:20}..."
print_header ""

# Parse command line argument
case "${1,,}" in
    policy)
        test_valid_feed "Policy"
        ;;
    billing)
        test_valid_feed "Billing"
        ;;
    claims)
        test_valid_feed "Claims"
        ;;
    invalid)
        test_invalid_feed
        ;;
    xxe)
        test_xxe_attack
        ;;
    auth)
        test_authentication
        ;;
    all|"")
        test_authentication
        test_valid_feed "Policy"
        test_valid_feed "Billing"
        test_valid_feed "Claims"
        ;;
    *)
        echo "Usage: $0 [policy|billing|claims|invalid|xxe|auth|all]"
        exit 1
        ;;
esac

print_header "Test Suite Complete"
