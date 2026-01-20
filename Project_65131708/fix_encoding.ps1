$path = 'd:\code\hk5\PhatTrienUngDungWeb\Project_65131708\Project_65131708\Controllers\Chat_65131708Controller.cs'
$lines = [System.IO.File]::ReadAllLines($path, [System.Text.Encoding]::UTF8)

for ($i = 0; $i -lt $lines.Length; $i++) {
    # Fix debug WriteLine statements
    if ($lines[$i] -match 'Debug\.WriteLine.*ðŸ".*Analyzing query') {
        $lines[$i] = $lines[$i] -replace 'ðŸ".*Analyzing query', '[SEARCH] Analyzing query'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*ðŸ".*Keywords extracted') {
        $lines[$i] = $lines[$i] -replace 'ðŸ".*Keywords extracted', '[SEARCH] Keywords extracted'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*ðŸ"¸.*Image detected') {
        $lines[$i] = $lines[$i] -replace 'ðŸ"¸.*Image detected', '[IMAGE] Detected'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*âœ….*Backend found') {
        $lines[$i] = $lines[$i] -replace 'âœ….*Backend found', '[SUCCESS] Backend found'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*ðŸ"¦.*Filtered Ingredients') {
        $lines[$i] = $lines[$i] -replace 'ðŸ"¦.*Filtered Ingredients', '[DATA] Filtered Ingredients'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*âš ï¸.*AI FAILED') {
        $lines[$i] = $lines[$i] -replace 'âš ï¸.*AI FAILED', '[WARNING] AI FAILED'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*ðŸŽ¯.*CROSS-SELL') {
        $lines[$i] = $lines[$i] -replace 'ðŸŽ¯.*CROSS-SELL', '[CROSS-SELL]'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*âœ….*Added.*related dishes') {
        $lines[$i] = $lines[$i] -replace 'âœ….*Added', '[SUCCESS] Added'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*âœ….*Using.*backend-matched') {
        $lines[$i] = $lines[$i] -replace 'âœ….*Using', '[SUCCESS] Using'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*â„¹ï¸.*Using.*AI-suggested') {
        $lines[$i] = $lines[$i] -replace 'â„¹ï¸.*Using', '[INFO] Using'
    }
    if ($lines[$i] -match "Debug\.WriteLine.*ðŸ'°.*UP-SELL") {
        $lines[$i] = $lines[$i] -replace "ðŸ'°.*UP-SELL", '[UP-SELL]'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*âœ….*Added.*ingredients') {
        $lines[$i] = $lines[$i] -replace 'âœ….*Added', '[SUCCESS] Added'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*âš ï¸.*UP-SELL SKIPPED') {
        $lines[$i] = $lines[$i] -replace 'âš ï¸.*UP-SELL SKIPPED', '[INFO] UP-SELL SKIPPED'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*âŒ.*AI SERVICE') {
        $lines[$i] = $lines[$i] -replace 'âŒ.*AI SERVICE', '[ERROR] AI SERVICE'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*ðŸ"„.*FALLBACK') {
        $lines[$i] = $lines[$i] -replace 'ðŸ"„.*FALLBACK.*AI.*', '[FALLBACK] Using BuildBotReply - AI failed'
    }
    if ($lines[$i] -match 'Debug\.WriteLine.*ðŸ›¡ï¸.*TOXIC') {
        $lines[$i] = $lines[$i] -replace 'ðŸ›¡ï¸.*TOXIC', '[TOXIC]'
    }
    
    # Fix comments
    if ($lines[$i] -match '// 3.*BACKEND SEARCH FILTER.*TÃ¬m') {
        $lines[$i] = '                    // 3. BACKEND SEARCH FILTER - Exact search'
    }
    if ($lines[$i] -match '// TOXIC DETECTION.*Kiá»ƒm') {
        $lines[$i] = '            // TOXIC DETECTION - Check for violations BEFORE PROCESSING'
    }
    if ($lines[$i] -match '// Láº¥y.*nguyÃªn') {
        $lines[$i] = '                    // Get 3 HOT ingredients to suggest'
    }
}

[System.IO.File]::WriteAllLines($path, $lines, (New-Object System.Text.UTF8Encoding $false))
Write-Host "Fixed encoding - replaced all garbled emojis and Vietnamese text"
