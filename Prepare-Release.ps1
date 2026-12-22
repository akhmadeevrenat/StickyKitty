# Run from the repository root after editing Changes.txt and AssemblyVersion.
$ErrorActionPreference = 'Stop'
$build = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe'
& $build .\StickyKitty.csproj /t:Rebuild /nologo /v:quiet
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$exe = Join-Path $PWD 'release\StickyKitty.exe'
Copy-Item -LiteralPath '.\release\Sticky Kitty.exe' -Destination $exe -Force
$version = [Reflection.AssemblyName]::GetAssemblyName($exe).Version.ToString(3)
$notes = (Get-Content -Raw -Encoding UTF8 Changes.txt).Trim()
if (!$notes.StartsWith("Что нового в Sticky Kitty $version") -or $notes.Length -lt 60) {
    throw 'Write release notes for this version in Changes.txt before publishing.'
}
$package = @{
    name = 'StickyKitty.exe'
    size = (Get-Item $exe).Length
    digest = 'sha256:' + (Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    browser_download_url = "https://github.com/akhmadeevrenat/StickyKitty/releases/download/v$version/StickyKitty.exe"
}
$manifest = @{tag_name="v$version";body=$notes;assets=@($package)} | ConvertTo-Json -Depth 4
[IO.File]::WriteAllText((Join-Path $PWD 'release\StickyKitty.json'),$manifest,[Text.UTF8Encoding]::new($false))
Write-Output "Ready for v$version. Upload release\StickyKitty.exe and release\StickyKitty.json together."
