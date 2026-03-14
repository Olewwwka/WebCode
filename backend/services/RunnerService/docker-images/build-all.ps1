$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$runScriptPath = Join-Path $scriptDir "run.sh"

$languages = @("dotnet", "node", "python", "go", "rust", "cpp")

Write-Host "Building Docker images for all languages..." -ForegroundColor Green
Write-Host "Languages: $($languages -join ', ')" -ForegroundColor Cyan

foreach ($lang in $languages) {
    Write-Host ""
    Write-Host "=== $lang ===" -ForegroundColor Yellow
    
    Write-Host "  Copying run.sh..." -ForegroundColor Cyan
    Copy-Item $runScriptPath -Destination "$scriptDir\$lang\run.sh" -Force
    
    Write-Host "  Building Docker image..." -ForegroundColor Cyan
    $imageName = "devcloud-$lang" + ":latest"
    docker build -t $imageName -f "$scriptDir\$lang\Dockerfile" "$scriptDir\$lang"
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "  Loading into Minikube..." -ForegroundColor Cyan
        minikube image load $imageName
        Write-Host "  OK $lang ready" -ForegroundColor Green
    } else {
        Write-Host "  FAILED $lang build failed" -ForegroundColor Red
    }
    
    Remove-Item "$scriptDir\$lang\run.sh" -Force -ErrorAction SilentlyContinue
}

Write-Host ""
Write-Host "Done!" -ForegroundColor Green
