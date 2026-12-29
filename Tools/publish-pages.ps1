# Publish Build/Web to a branch that GitHub Pages serves. Nothing on the current branch changes.
#   pwsh Tools/publish-pages.ps1                 push to origin/gh-pages
#   pwsh Tools/publish-pages.ps1 -Remote <url>   push somewhere else
# Each run replaces the branch with one fresh commit, so old builds do not pile up in the repository.
param([string]$Remote="origin",[string]$Branch="gh-pages")
$ErrorActionPreference="Stop"
$PSNativeCommandUseErrorActionPreference=$true
$root=Split-Path $PSScriptRoot -Parent
$site=Join-Path $root "Build/Web"
if(-not (Test-Path (Join-Path $site "index.html"))){throw "Build/Web is missing. Run ReleaseWeb.Build first."}
if($Remote -eq "origin"){$Remote=git -C $root remote get-url origin}
$version=git -C $root rev-parse --short HEAD
$work=Join-Path ([IO.Path]::GetTempPath()) ("hero-pages-"+[guid]::NewGuid().ToString("N"))
try{
    Copy-Item $site $work -Recurse -Force
    git -C $work init --quiet --initial-branch $Branch
    git -C $work config core.autocrlf false
    git -C $work config user.name (git -C $root log -1 --format=%an)
    git -C $work config user.email (git -C $root log -1 --format=%ae)
    git -C $work add --all
    git -C $work commit --quiet -m "Publish web build from $version"
    git -C $work push --force $Remote "${Branch}:${Branch}"
}finally{
    if(Test-Path $work){Remove-Item $work -Recurse -Force}
}
Write-Host "Published $version to $Branch"
