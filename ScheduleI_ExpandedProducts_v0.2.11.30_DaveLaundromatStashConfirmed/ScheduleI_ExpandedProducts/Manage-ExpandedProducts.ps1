$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$modName = 'ExpandedProducts.dll'
$project = Join-Path $PSScriptRoot 'src\ExpandedProducts.csproj'
$work = Join-Path $env:TEMP 'ScheduleI-ExpandedProducts-Setup'

function Select-GameFolder {
    Add-Type -AssemblyName System.Windows.Forms
    $dialog = New-Object System.Windows.Forms.FolderBrowserDialog
    $dialog.Description = 'Select the Schedule I installation folder (the folder containing Schedule I.exe).'
    $dialog.ShowNewFolderButton = $false
    if ($dialog.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) { return $null }
    return $dialog.SelectedPath
}
function Find-GameManagedFolder([string]$root) {
    # Steam rips and repacks sometimes rename the data directory or nest the game one level deeper.
    $candidates = @()
    $standard = Join-Path $root 'Schedule I_Data\Managed'
    if (Test-Path -LiteralPath (Join-Path $standard 'Assembly-CSharp.dll')) { return $standard }
    $dataDirs = Get-ChildItem -LiteralPath $root -Directory -Filter '*_Data' -ErrorAction SilentlyContinue
    foreach ($data in $dataDirs) {
        $managed = Join-Path $data.FullName 'Managed'
        if (Test-Path -LiteralPath (Join-Path $managed 'Assembly-CSharp.dll')) { $candidates += $managed }
    }
    if ($candidates.Count -gt 0) { return $candidates[0] }
    # Last resort: locate the assembly anywhere below the selected folder.
    $assembly = Get-ChildItem -LiteralPath $root -Filter 'Assembly-CSharp.dll' -File -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($assembly) { return $assembly.Directory.FullName }
    return $null
}
function Get-GameRuntime([string]$root) {
    $il2cppDirs = @(
        (Join-Path $root 'MelonLoader\Il2CppAssemblies'),
        (Join-Path $root 'MelonLoader\Il2CppAssemblies\')
    )
    foreach ($dir in $il2cppDirs) {
        if (Test-Path -LiteralPath (Join-Path $dir 'Assembly-CSharp.dll')) { return 'Il2cpp' }
    }
    $managed = Find-GameManagedFolder $root
    if ($managed) { return 'Mono' }
    if (Test-Path -LiteralPath (Join-Path $root 'GameAssembly.dll')) { return 'Il2cpp' }
    $data = Get-ChildItem -LiteralPath $root -Directory -Filter '*_Data' -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($data -and (Test-Path -LiteralPath (Join-Path $data.FullName 'il2cpp_data\Metadata\global-metadata.dat'))) { return 'Il2cpp' }
    return $null
}
function Find-Il2CppAssembliesFolder([string]$root) {
    $preferred = Join-Path $root 'MelonLoader\Il2CppAssemblies'
    if (Test-Path -LiteralPath (Join-Path $preferred 'Assembly-CSharp.dll')) { return $preferred }
    $found = Get-ChildItem -LiteralPath $root -Filter 'Assembly-CSharp.dll' -File -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match 'Il2CppAssemblies' } | Select-Object -First 1
    if ($found) { return $found.Directory.FullName }
    return $null
}
function Get-S1ApiDll([string]$root, [string]$runtime = '') {
    $locations = @((Join-Path $root 'UserLibs'), (Join-Path $root 'Mods'), (Join-Path $root 'Plugins'))
    $all = @()
    foreach ($loc in $locations) {
        if (Test-Path $loc) {
            $all += Get-ChildItem -LiteralPath $loc -Filter '*S1API*.dll' -File -Recurse -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -match 'S1API' -and $_.Name -notmatch 'S1MAPI' }
        }
    }
    if ($all.Count -eq 0) { return $null }
    if ($runtime -eq 'Il2cpp') {
        $preferred = $all | Where-Object { $_.FullName -match 'Il2Cpp|Il2cpp|net6' } | Select-Object -First 1
        if ($preferred) { return $preferred.FullName }
    } else {
        $preferred = $all | Where-Object { $_.FullName -match 'Mono|netstandard2.1|net35' } | Select-Object -First 1
        if ($preferred) { return $preferred.FullName }
    }
    return ($all | Select-Object -First 1).FullName
}
function Install-DotNetSdk {
    # Prefer an existing SDK, including the standard per-user install location.
    $dotnetCmd = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    if (-not $dotnetCmd) { $dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue }
    $userDotnet = Join-Path $env:LOCALAPPDATA 'Programs\dotnet\dotnet.exe'
    if (-not $dotnetCmd -and (Test-Path -LiteralPath $userDotnet)) {
        $env:PATH = (Split-Path -Parent $userDotnet) + ';' + $env:PATH
        $dotnetCmd = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    }
    if ($dotnetCmd) {
        $sdk = (& $dotnetCmd.Source --list-sdks 2>$null | Out-String)
        if ($LASTEXITCODE -eq 0 -and $sdk -match '\d+\.\d+\.\d+') {
            Write-Host '.NET SDK already installed.'
            return $dotnetCmd.Source
        }
    }

    # Install per-user; this avoids requiring administrator rights or winget.
    Write-Host 'Installing .NET 6 SDK for the current Windows user...'
    New-Item -ItemType Directory -Path $work -Force | Out-Null
    $installScript = Join-Path $work 'dotnet-install.ps1'
    Invoke-WebRequest -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $installScript -UseBasicParsing
    $installDir = Join-Path $env:LOCALAPPDATA 'Programs\dotnet'
    & powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File $installScript -Channel 6.0 -InstallDir $installDir -NoPath
    if ($LASTEXITCODE -ne 0) { throw 'Automatic .NET 6 SDK installation failed. Check your internet connection and rerun.' }
    $dotnetExe = Join-Path $installDir 'dotnet.exe'
    if (-not (Test-Path -LiteralPath $dotnetExe)) { throw '.NET SDK installer completed but dotnet.exe was not found.' }
    $env:DOTNET_ROOT = $installDir
    $env:PATH = $installDir + ';' + $env:PATH
    $sdk = (& $dotnetExe --list-sdks 2>$null | Out-String)
    if ($LASTEXITCODE -ne 0 -or $sdk -notmatch '\d+\.\d+\.\d+') { throw '.NET SDK installation could not be verified.' }
    Write-Host '.NET SDK installed successfully.' -ForegroundColor Green
    return $dotnetExe
}

function Install-PortableDotNet6Runtime([string]$root) {
    # MelonLoader's IL2CPP bootstrap looks for a private runtime in this exact folder.
    # A per-user SDK install is not enough: the bootstrap does not automatically use it.
    $runtimeDir = Join-Path $root 'MelonLoader\Dependencies\dotnet'
    $hostFxrRoot = Join-Path $runtimeDir 'host\fxr'
    $sharedRoot = Join-Path $runtimeDir 'shared\Microsoft.NETCore.App'
    $hasHostFxr = (Test-Path -LiteralPath $hostFxrRoot) -and
        (Get-ChildItem -LiteralPath $hostFxrRoot -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -like '6.*' } | Select-Object -First 1)
    $hasRuntime = (Test-Path -LiteralPath $sharedRoot) -and
        (Get-ChildItem -LiteralPath $sharedRoot -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -like '6.*' } | Select-Object -First 1)
    if ($hasHostFxr -and $hasRuntime) {
        Write-Host '.NET 6 portable runtime already exists for MelonLoader.'
        return
    }
    Write-Host 'Installing the .NET 6 runtime into MelonLoader so its IL2CPP bootstrap can start...'
    New-Item -ItemType Directory -Path $work -Force | Out-Null
    $installScript = Join-Path $work 'dotnet-install.ps1'
    if (-not (Test-Path -LiteralPath $installScript)) {
        Invoke-WebRequest -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $installScript -UseBasicParsing
    }
    New-Item -ItemType Directory -Path $runtimeDir -Force | Out-Null
    & powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File $installScript -Runtime dotnet -Channel 6.0 -InstallDir $runtimeDir -NoPath
    if ($LASTEXITCODE -ne 0) { throw 'Automatic .NET 6 runtime installation for MelonLoader failed. Check your internet connection and rerun.' }
    $hostFxr = Get-ChildItem -LiteralPath $hostFxrRoot -Filter 'hostfxr.dll' -File -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
    $runtimeFiles = Get-ChildItem -LiteralPath $sharedRoot -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -like '6.*' } | Select-Object -First 1
    if (-not $hostFxr -or -not $runtimeFiles) { throw 'The .NET 6 runtime installer finished, but the portable runtime layout could not be verified.' }
    Write-Host 'Portable .NET 6 runtime installed for MelonLoader.' -ForegroundColor Green
}

function Install-MelonLoader([string]$root) {
    $known = Join-Path $root 'MelonLoader\net6\MelonLoader.dll'
    if (Test-Path $known) { Write-Host 'MelonLoader files detected.'; return }
    Write-Host 'Downloading the official MelonLoader installer...'
    New-Item -ItemType Directory -Path $work -Force | Out-Null
    $exe = Join-Path $work 'MelonLoader.Installer.exe'
    Invoke-WebRequest -Uri 'https://github.com/LavaGang/MelonLoader.Installer/releases/latest/download/MelonLoader.Installer.exe' -OutFile $exe
    Write-Host 'The official installer will open. Select Schedule I, choose a stable MelonLoader version, and click Install.' -ForegroundColor Yellow
    Start-Process -FilePath $exe -Wait
    if (-not (Test-Path $known)) {
        $alt = Join-Path $root 'MelonLoader\MelonLoader.dll'
        if (-not (Test-Path $alt)) { throw 'MelonLoader was not detected after its installer closed. Complete the official installer, then run this tool again.' }
    }
}
function Install-S1Api([string]$root, [string]$runtime) {
    $existing = Get-S1ApiDll $root $runtime
    if ($existing) { Write-Host "S1API detected: $existing"; return $existing }
    Write-Host 'Downloading the official S1API stable release...'
    New-Item -ItemType Directory -Path $work -Force | Out-Null
    $release = Invoke-RestMethod -Uri 'https://api.github.com/repos/ifBars/S1API/releases/latest' -Headers @{ 'User-Agent'='ScheduleI-ExpandedProducts-Installer' }
    $asset = $release.assets | Where-Object { $_.name -match 'S1API.*\.zip$' } | Select-Object -First 1
    if (-not $asset) { throw 'Could not find an S1API ZIP in the latest official GitHub release. Install S1API from https://github.com/ifBars/S1API/releases and rerun.' }
    $zip = Join-Path $work $asset.name
    Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip
    $extract = Join-Path $work 'S1API'
    if (Test-Path $extract) { Remove-Item $extract -Recurse -Force }
    Expand-Archive -LiteralPath $zip -DestinationPath $extract -Force
    # S1API release packages preserve their intended game-folder layout. Merge, never replace, existing folders.
    Get-ChildItem -LiteralPath $extract -Force | ForEach-Object {
        $dest = Join-Path $root $_.Name
        if ($_.PSIsContainer) { Copy-Item -LiteralPath $_.FullName -Destination $dest -Recurse -Force }
        else { Copy-Item -LiteralPath $_.FullName -Destination $dest -Force }
    }
    $found = Get-S1ApiDll $root $runtime
    if (-not $found) { throw 'S1API archive was installed but no S1API DLL was found in UserLibs, Mods or Plugins. Check the package layout and install S1API manually if needed.' }
    return $found
}

try {
    Write-Host ''
    Write-Host 'Schedule I - Expanded Products manager' -ForegroundColor Cyan
    Write-Host '--------------------------------------'
    Write-Host '1. Install / update mod (including prerequisites)'
    Write-Host '2. Uninstall Expanded Products only'
    $choice = Read-Host 'Choose 1 or 2'
    if ($choice -notin @('1','2')) { Write-Host 'No action selected.'; exit 0 }
    $root = Select-GameFolder
    if (-not $root) { Write-Host 'Cancelled.'; exit 0 }
    if (-not (Test-Path -LiteralPath (Join-Path $root 'Schedule I.exe'))) { throw 'That folder does not contain Schedule I.exe.' }
    $mods = Join-Path $root 'Mods'
    $target = Join-Path $mods $modName
    if ($choice -eq '2') {
        if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Force; Write-Host "Removed $modName." -ForegroundColor Green }
        else { Write-Host 'ExpandedProducts.dll is not installed in that folder.' }
        Write-Host 'MelonLoader, S1API, saves and all other mods were left untouched.'
        exit 0
    }
    if (-not (Test-Path -LiteralPath $project)) { throw 'The source project is missing. Keep the installer beside the src folder.' }
    $runtime = Get-GameRuntime $root
    if (-not $runtime) { throw 'Could not identify this game build as Mono or IL2CPP. Select the folder containing Schedule I.exe.' }
    Write-Host "Detected game runtime: $runtime" -ForegroundColor Green
    $dotnetExe = Install-DotNetSdk
    Install-MelonLoader $root
    if ($runtime -eq 'Il2cpp') {
        Install-PortableDotNet6Runtime $root
        $managed = Find-Il2CppAssembliesFolder $root
        if (-not $managed) {
            throw 'This is an IL2CPP game copy, but MelonLoader has not generated Il2CppAssemblies yet. Start the game once with MelonLoader installed, wait until it reaches the main menu, close it, then run this installer again.'
        }
        $melon = Join-Path $root 'MelonLoader\net6\MelonLoader.dll'
        if (-not (Test-Path -LiteralPath $melon)) { $melon = Get-ChildItem -LiteralPath (Join-Path $root 'MelonLoader') -Filter 'MelonLoader.dll' -File -Recurse -ErrorAction SilentlyContinue | Where-Object { $_.FullName -match 'net6' } | Select-Object -First 1 -ExpandProperty FullName }
    } else {
        $managed = Find-GameManagedFolder $root
        $melon = Get-ChildItem -LiteralPath (Join-Path $root 'MelonLoader') -Filter 'MelonLoader.dll' -File -Recurse -ErrorAction SilentlyContinue | Where-Object { $_.FullName -match 'net6|net35' } | Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $managed) { throw 'Could not locate the required game assemblies.' }
    if (-not $melon) { throw 'The matching MelonLoader.dll could not be located.' }
    $s1api = Install-S1Api $root $runtime
    New-Item -ItemType Directory -Path $mods -Force | Out-Null
    $melonDir = Split-Path -Parent $melon
    Write-Host "Building Expanded Products for $runtime..."
    & $dotnetExe build $project -c $runtime "-p:MelonLoaderPath=$melon" "-p:MelonLoaderDir=$melonDir" "-p:GameAssembliesPath=$managed" "-p:S1ApiPath=$s1api"
    if ($LASTEXITCODE -ne 0) { throw 'Build failed. No new mod DLL was copied. The installed dependency/game versions may not match this source project.' }
    $tfm = if ($runtime -eq 'Il2cpp') { 'net6.0' } else { 'netstandard2.1' }
    $built = Join-Path $PSScriptRoot "src\bin\$runtime\$tfm\ExpandedProducts_$runtime.dll"
    if (-not (Test-Path -LiteralPath $built)) { throw 'Build reported success but the output DLL was not found.' }
    Copy-Item -LiteralPath $built -Destination $target -Force
    Write-Host ''
    Write-Host 'Expanded Products installed successfully.' -ForegroundColor Green
    Write-Host "Location: $target"
    Write-Host 'Restart Schedule I to load the mod.'
} catch {
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
