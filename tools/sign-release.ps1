# Signs the draft that GitHub built and publishes it. Needs gh, Java, the Android build tools, the .NET SDK and your YubiKey.
# The Android key stays in the running Hinkelstein. The first time, choose it with the -Thumbprint of its certificate or with -Key, the name of its entry.
param([Parameter(Mandatory)] [string] $Tag, [string] $Key, [string] $Thumbprint, [string] $ReleaseKey = 'main')
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$root = Split-Path $PSScriptRoot
$repository = 'binerdy/kram'

# Phones accept an update only with this certificate, and Hinkelstein knows Kram by it, so it can never change.
$pinned = Join-Path $PSScriptRoot 'android-certificate.txt'
$isPinned = Test-Path $pinned
$Thumbprint = ($Thumbprint -replace '[^0-9a-z]').ToLowerInvariant()
if ($Thumbprint -and $Thumbprint -notmatch '^[0-9a-f]{64}$') { throw 'This is no SHA-256 thumbprint, which has 64 characters. Windows shows the shorter SHA-1 one.' }
$certificate = $isPinned ? (Get-Content $pinned -Raw).Trim() : $Thumbprint
if ($Thumbprint -and $Thumbprint -ne $certificate) { throw "Kram is already signed with another key, $certificate. Phones would refuse the update." }
if (-not $certificate -and -not $Key) { throw 'The first time, choose the key pair in Hinkelstein with -Thumbprint or -Key.' }

$library = "$env:LOCALAPPDATA/Hinkelstein/current/hinkelstein-pkcs11.dll"
if (-not (Test-Path $library)) { throw "Install Hinkelstein first: $library is missing." }

# Kram installs only updates signed with both keys in here; Hinkelstein's create-signing-key.ps1 made them.
$releaseKeys = Join-Path $HOME ".hinkelstein-release/$ReleaseKey"
if (-not (Test-Path "$releaseKeys/hybrid")) { throw "The release keys are missing: $releaseKeys." }

$sdk = $env:ANDROID_HOME ?? "${env:ProgramFiles(x86)}/Android/android-sdk"
$tools = Get-ChildItem "$sdk/build-tools" | Sort-Object { [version]($_.Name -replace '-.*') } | Select-Object -Last 1
$release = Join-Path $root "releases/$Tag"
$work = Join-Path $release 'work'
New-Item -ItemType Directory $work -Force | Out-Null
gh release download $Tag --repo $repository --dir $release --clobber
Remove-Item "$release/release.json*"
Move-Item "$release/Kram-unsigned.apk" $work -Force
& "$tools/zipalign" -f -P 16 4 "$work/Kram-unsigned.apk" "$work/aligned.apk"

# Java no longer lets apksigner load a PKCS#11 library itself, so Java has to load it at the start.
$javaHome = ((java -XshowSettings:properties -version 2>&1) -match 'java\.home')[0] -replace '.*=\s*'
$slot = (Select-String "$javaHome/conf/security/java.security" -Pattern '^security\.provider\.(\d+)=SunPKCS11').Matches[0].Groups[1].Value
"name = Hinkelstein`nlibrary = $($library -replace '\\', '/')" | Set-Content "$work/library.cfg"
"security.provider.$slot=SunPKCS11 $("$work/library.cfg" -replace '\\', '/')" | Set-Content "$work/java.properties"
$choice = @()
if ($certificate) { $env:HINKELSTEIN_SIGNING_CERTIFICATE = $certificate } else { $choice = '--ks-key-alias', $Key }
try {
    java "-Djava.security.properties=$work/java.properties" -jar "$tools/lib/apksigner.jar" sign --ks NONE --ks-type PKCS11 --ks-pass pass:none @choice --out "$release/Kram.apk" "$work/aligned.apk"
}
catch {
    throw "The app is not signed. Is Hinkelstein running and open, and does it hold this key pair with its certificate? $_"
}
finally {
    Remove-Item Env:HINKELSTEIN_SIGNING_CERTIFICATE -ErrorAction Ignore
}

$signer = (java -jar "$tools/lib/apksigner.jar" verify --print-certs "$release/Kram.apk" | Select-String 'certificate SHA-256 digest: ([0-9a-f]{64})').Matches[0].Groups[1].Value
if ($certificate -and $signer -ne $certificate) { throw 'The app is signed with another key. Phones would refuse the update.' }
if (-not $isPinned) {
    $signer | Set-Content $pinned
    Write-Host "Commit $pinned. From now on, only this key is accepted."
}

Remove-Item "$release/*.idsig"
dotnet run --project "$PSScriptRoot/Kram.Release" -- $Tag $release $releaseKeys "$root/src/Kram.App/release-signers.txt"

gh release upload $Tag "$release/Kram.apk" "$release/release.json" "$release/release.json.sig" "$release/release.json.pqsig" --repo $repository --clobber
gh release delete-asset $Tag 'Kram-unsigned.apk' --repo $repository --yes
gh release edit $Tag --repo $repository --draft=false --latest
