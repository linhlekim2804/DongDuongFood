# Font Replacement Script for .cshtml files
# This script replaces old fonts with Playfair Display (headings) and Inter (body)

$viewsPath = "d:\code\hk5\PhatTrienUngDungWeb\Project_65131708\Project_65131708\Views"
$files = Get-ChildItem -Path $viewsPath -Filter *.cshtml -Recurse
$updatedCount = 0

foreach ($file in $files) {
    try {
        $content = Get-Content $file.FullName -Raw -Encoding UTF8 -ErrorAction Stop
        $originalContent = $content
        
        # Replace common sans-serif fonts with Inter
        $content = $content -replace "font-family:\s*'Roboto',\s*sans-serif", "font-family: 'Inter', sans-serif"
        $content = $content -replace "font-family:\s*'Poppins',\s*sans-serif", "font-family: 'Inter', sans-serif"
        $content = $content -replace "font-family:\s*'Poppins',\s*'Segoe UI',\s*Roboto,\s*sans-serif", "font-family: 'Inter', sans-serif"
        $content = $content -replace "font-family:\s*'Nunito Sans',\s*'Segoe UI',\s*Roboto,\s*sans-serif", "font-family: 'Inter', sans-serif"
        $content = $content -replace "font-family:\s*'Segoe UI',\s*Tahoma,\s*Geneva,\s*Verdana,\s*sans-serif", "font-family: 'Inter', sans-serif"
        $content = $content -replace "font-family:\s*'Montserrat',\s*sans-serif", "font-family: 'Inter', sans-serif"
        $content = $content -replace "font-family:\s*'Krona One',\s*sans-serif", "font-family: 'Inter', sans-serif"
        $content = $content -replace "font-family:\s*'Segoe UI',\s*sans-serif", "font-family: 'Inter', sans-serif"
        
        # Replace serif/display fonts with Playfair Display
        $content = $content -replace "font-family:\s*'Times New Roman',\s*Times,\s*serif", "font-family: 'Playfair Display', serif"
        
        # Replace monospace fonts with Inter (except for code blocks)
        $content = $content -replace "font-family:\s*'Rajdhani',\s*monospace", "font-family: 'Inter', sans-serif"
        $content = $content -replace "font-family:\s*'Poppins',\s*monospace", "font-family: 'Inter', sans-serif"
        
        # Special case: keep monospace for actual code displays
        # (Don't replace 'Consolas', 'Courier New', monospace as these are for code)
        
        if ($content -ne $originalContent) {
            $content | Out-File -FilePath $file.FullName -Encoding UTF8 -NoNewline
            Write-Host "Updated: $($file.FullName)"
            $updatedCount++
        }
    }
    catch {
        Write-Host "Error processing $($file.FullName): $_" -ForegroundColor Red
    }
}

Write-Host "`nFont replacement complete!" -ForegroundColor Green
Write-Host "Updated $updatedCount files" -ForegroundColor Green
