# 테스트, 빌드, 설치 파일 만들기를 차례로 한다. 결과는 artifacts 폴더에 생긴다.
# -AppName: 시험용 설치 파일을 만들 때 다른 이름을 준다.
param([string]$AppName = 'DevClock')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'

function Invoke-Step([string]$Name, [scriptblock]$Command) {
    Write-Host "== $Name"
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$Name 실패 (코드 $LASTEXITCODE)" }
}

$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6", "${env:ProgramFiles(x86)}\Inno Setup 6") |
    ForEach-Object { Join-Path $_ 'ISCC.exe' } | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6이 필요합니다: winget install JRSoftware.InnoSetup' }

Invoke-Step '테스트' { dotnet test $root -v q }
Invoke-Step '빌드' { dotnet build "$root\src\DevClock.App" -c Release -v q -o "$artifacts\app" }
Invoke-Step '설치 파일' { & $iscc /Qp "/DAppName=$AppName" "$PSScriptRoot\DevClock.iss" }

$version = (Get-Item "$artifacts\app\DevClock.exe").VersionInfo.ProductVersion
$setup = Get-Item "$artifacts\$AppName-$version-setup.exe"
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLower()
"$hash  $($setup.Name)" | Out-File "$setup.sha256" -Encoding ascii
Write-Host "$($setup.FullName)`n크기 $([math]::Round($setup.Length / 1MB, 2))MB, SHA-256 $hash"
