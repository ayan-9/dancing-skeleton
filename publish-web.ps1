# Publishes Dancing Skeleton to GitHub and GitHub Pages.
# Run from the project folder in your own PowerShell:   .\publish-web.ps1
# 1) creates the public repo ayan-9/dancing-skeleton (first run only) and pushes the project
# 2) uploads the web build (Builds/WebGL) to the gh-pages branch
# 3) turns on GitHub Pages and prints the play link
# 'Continue' so messages on stderr from gh/git don't abort the script in Windows PowerShell 5; failures are checked via $LASTEXITCODE.
$ErrorActionPreference = 'Continue'
$gh    = 'C:\Program Files\GitHub CLI\gh.exe'
$repo  = 'ayan-9/dancing-skeleton'
$root  = $PSScriptRoot
$web   = Join-Path $root 'Builds\WebGL'
Set-Location $root

if (-not (Test-Path (Join-Path $web 'index.html'))) { throw "No web build found. In Unity use 'Dancing Skeleton > Build for Web (Vercel)' first." }
& $gh auth status | Out-Null
if ($LASTEXITCODE -ne 0) { throw "GitHub CLI is not logged in. Run:  & '$gh' auth login --web" }
& $gh auth setup-git | Out-Null

# --- 1. repo + source code
& $gh repo view $repo *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Creating public repo $repo ..." -ForegroundColor Cyan
    & $gh repo create $repo --public --description "Dancing Skeleton - a 3D dance-battle adventure by Ayvex Interactive (Unity)" --source . --remote origin --push
    if ($LASTEXITCODE -ne 0) { throw "Repo creation failed." }
} else {
    if (-not (git remote | Select-String -Quiet '^origin$')) { git remote add origin "https://github.com/$repo.git" }
    Write-Host "Pushing source code ..." -ForegroundColor Cyan
    git push -u origin main
    if ($LASTEXITCODE -ne 0) { throw "Push failed." }
}

# --- 2. web build -> gh-pages branch
Write-Host "Uploading web build to gh-pages ..." -ForegroundColor Cyan
$tmp = Join-Path $env:TEMP ('ds-pages-' + [guid]::NewGuid().ToString('N'))
Copy-Item $web $tmp -Recurse
New-Item (Join-Path $tmp '.nojekyll') -ItemType File | Out-Null
Push-Location $tmp
git init -q -b gh-pages
git add -A
git commit -q -m "Publish web build"
# Big upload: larger HTTP buffer + retries, because slow connections can drop mid-push.
$pushed = 1
for ($try = 1; $try -le 3 -and $pushed -ne 0; $try++) {
    git -c http.postBuffer=524288000 -c http.lowSpeedLimit=0 -c http.version=HTTP/1.1 push -f "https://github.com/$repo.git" gh-pages
    $pushed = $LASTEXITCODE
    if ($pushed -ne 0) { Write-Host "Upload dropped, retrying ($try/3) ..." -ForegroundColor Yellow }
}
Pop-Location
Remove-Item $tmp -Recurse -Force
if ($pushed -ne 0) { throw "Uploading the web build failed." }

# --- 3. enable Pages (ignored if already on)
& $gh api -X POST "repos/$repo/pages" -f "source[branch]=gh-pages" -f "source[path]=/" *> $null
& $gh api -X PUT  "repos/$repo/pages" -f "source[branch]=gh-pages" -f "source[path]=/" *> $null

$url = 'https://ayan-9.github.io/dancing-skeleton/'
Write-Host ""
Write-Host "Done! Repo:  https://github.com/$repo" -ForegroundColor Green
Write-Host "Play link:   $url   (first publish can take 1-3 minutes to go live)" -ForegroundColor Green
