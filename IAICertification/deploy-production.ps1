
$ErrorActionPreference = "Stop"

# ==================================================
# KONFIGURASI
# ==================================================

$Server          = "10.184.0.9"
$AppPool         = "FrontEnd"

$RemoteApp       = "C:\inetpub\wwwroot\sertifikasi\Application"
$RemoteBackupRoot = "C:\inetpub\wwwroot\_deploy_backups\FrontEnd"

$HealthUrl       = "https://sertifikasi.iaiglobal.or.id"
$PublishPath     = Join-Path $PSScriptRoot "bin\Release\PublishOutput"

$Timestamp       = Get-Date -Format "yyyyMMdd-HHmmss"
$RemoteStage     = "C:\Windows\Temp\IAICertification-Deploy-$Timestamp"
$RemoteBackup    = "$RemoteBackupRoot\$Timestamp"

$Session         = $null
$TransferDrive   = $null
$BackupReady     = $false
$DeploymentStarted = $false

# ==================================================
# KREDENSIAL
# ==================================================

$Username = "iai-sertifikasi\helpdesk"

# Isi password di sini jika memang ingin ditanam dalam script.
# PERINGATAN: jangan commit file ini ke Git atau membagikannya.
$PlainPassword = "Y{RNTiDg&?%eUF*"

if ($PlainPassword -eq "ISI_PASSWORD_DI_SINI") {
    throw "Password server belum diisi."
}

$SecurePassword = ConvertTo-SecureString $PlainPassword -AsPlainText -Force
$Credential = [PSCredential]::new($Username, $SecurePassword)

# ==================================================
# FUNGSI HEALTH CHECK
# ==================================================

function Test-ProductionHealth {
    param(
        [string]$Url,
        [int]$Attempts = 6
    )

    for ($i = 1; $i -le $Attempts; $i++) {
        try {
            $response = Invoke-WebRequest `
                -Uri $Url `
                -UseBasicParsing `
                -TimeoutSec 20

            if ($response.StatusCode -eq 200) {
                return $true
            }
        }
        catch {
            Write-Host "Health check $i gagal: $($_.Exception.Message)" -ForegroundColor Yellow
        }

        Start-Sleep -Seconds 5
    }

    return $false
}

# ==================================================
# VALIDASI PUBLISH
# ==================================================

Write-Host "`n=== VALIDASI PUBLISH ===" -ForegroundColor Cyan

if (!(Test-Path $PublishPath)) {
    throw "Folder PublishOutput tidak ditemukan."
}

if (!(Test-Path "$PublishPath\Web.config")) {
    throw "Web.config hasil publish tidak ditemukan."
}

$LocalFiles = Get-ChildItem $PublishPath -Recurse -File
$LocalCount = $LocalFiles.Count
$LocalBytes = ($LocalFiles | Measure-Object Length -Sum).Sum

if ($LocalCount -eq 0) {
    throw "Folder PublishOutput kosong."
}

Write-Host "Publish : $PublishPath"
Write-Host "Jumlah file: $LocalCount"
Write-Host "Ukuran: $([math]::Round($LocalBytes / 1MB, 2)) MB" -ForegroundColor Green

try {

    # ==================================================
    # KONEKSI SERVER
    # ==================================================

    Write-Host "`n=== KONEKSI SERVER ===" -ForegroundColor Cyan

    $Session = New-PSSession `
        -ComputerName $Server `
        -Credential $Credential `
        -Authentication Negotiate

    Write-Host "Koneksi berhasil." -ForegroundColor Green

    # ==================================================
    # PERSIAPAN STAGING
    # ==================================================

    Invoke-Command -Session $Session -ArgumentList $RemoteStage, $RemoteBackupRoot -ScriptBlock {
        param($Stage, $BackupRoot)

        New-Item -ItemType Directory -Path $Stage -Force | Out-Null
        New-Item -ItemType Directory -Path $BackupRoot -Force | Out-Null
    }

    # ==================================================
    # TRANSFER FILE
    # ==================================================

    Write-Host "`n=== TRANSFER FILE ===" -ForegroundColor Cyan

    $TransferDriveName = $null
    foreach ($candidate in @("Z", "Y", "X", "W", "V", "U", "T")) {
        if (!(Get-PSDrive -Name $candidate -ErrorAction SilentlyContinue) -and
            !(Test-Path -LiteralPath ($candidate + ":\"))) {
            $TransferDriveName = $candidate
            break
        }
    }

    if (!$TransferDriveName) {
        throw "Tidak ada drive letter kosong untuk transfer SMB."
    }

    $TransferDrive = New-PSDrive `
        -Name $TransferDriveName `
        -PSProvider FileSystem `
        -Root "\\$Server\C$" `
        -Credential $Credential `
        -Persist

    $TransferDestination = Join-Path ($TransferDriveName + ":\") "Windows\Temp\IAICertification-Deploy-$Timestamp"

    Write-Host "Transfer menggunakan Robocopy MT:16..." -ForegroundColor Cyan

    robocopy $PublishPath $TransferDestination /E /MT:16 /R:2 /W:2 /NFL /NDL /NP
    $TransferCode = $LASTEXITCODE

    if ($TransferCode -ge 8) {
        throw "Transfer gagal. Robocopy exit code: $TransferCode"
    }

    Remove-PSDrive -Name $TransferDriveName -Force
    $TransferDrive = $null

    Write-Host "Transfer selesai. Robocopy exit code: $TransferCode" -ForegroundColor Green

    $RemoteInfo = Invoke-Command -Session $Session -ArgumentList $RemoteStage -ScriptBlock {
        param($Stage)

        $files = Get-ChildItem $Stage -Recurse -File

        [PSCustomObject]@{
            Count = $files.Count
            Bytes = ($files | Measure-Object Length -Sum).Sum
        }
    }

    if ($RemoteInfo.Count -ne $LocalCount -or $RemoteInfo.Bytes -ne $LocalBytes) {
        throw "Verifikasi transfer gagal. Jumlah atau ukuran file tidak cocok."
    }

    Write-Host "Transfer dan verifikasi berhasil." -ForegroundColor Green

    # ==================================================
    # BACKUP PRODUCTION
    # ==================================================

    Write-Host "`n=== BACKUP PRODUCTION ===" -ForegroundColor Cyan

    Invoke-Command -Session $Session -ArgumentList $RemoteApp, $RemoteBackup -ScriptBlock {
        param($App, $Backup)

        $ErrorActionPreference = "Stop"

        if (!(Test-Path "$App\Web.config")) {
            throw "Web.config production tidak ditemukan."
        }

        New-Item -ItemType Directory -Path $Backup -Force | Out-Null

        robocopy $App $Backup /E /COPY:DAT /DCOPY:DAT /R:2 /W:2 /XJ /NFL /NDL /NP
        $rc = $LASTEXITCODE

        if ($rc -ge 8) {
            throw "Backup gagal. Robocopy exit code: $rc"
        }

        if (!(Test-Path "$Backup\Web.config")) {
            throw "Backup Web.config gagal."
        }

        Write-Output "Backup berhasil. Robocopy exit code: $rc"
    }

    $BackupReady = $true

    Write-Host "Backup tersimpan: $RemoteBackup" -ForegroundColor Green

    # ==================================================
    # DEPLOYMENT
    # ==================================================

    Write-Host "`n=== DEPLOYMENT ===" -ForegroundColor Cyan

    $DeploymentStarted = $true

    Invoke-Command -Session $Session -ArgumentList $RemoteStage, $RemoteApp, $AppPool, $RemoteBackup -ScriptBlock {
        param($Stage, $App, $Pool, $Backup)

        $ErrorActionPreference = "Stop"

        Import-Module WebAdministration

        if (!(Test-Path "$Stage\Web.config")) {
            throw "Web.config staging tidak ditemukan."
        }

        if (!(Test-Path "$Backup\Web.config")) {
            throw "Backup Web.config tidak ditemukan."
        }

        # Stop App Pool
        Stop-WebAppPool -Name $Pool

        $timeout = 30

        while ((Get-WebAppPoolState -Name $Pool).Value -ne "Stopped" -and $timeout -gt 0) {
            Start-Sleep -Seconds 1
            $timeout--
        }

        if ((Get-WebAppPoolState -Name $Pool).Value -ne "Stopped") {
            throw "App Pool gagal dihentikan."
        }

        # Deploy tanpa menghapus file tambahan production
        robocopy $Stage $App /E /COPY:DAT /DCOPY:DAT /R:2 /W:2 /XJ /NFL /NDL /NP
        $rc = $LASTEXITCODE

        if ($rc -ge 8) {
            throw "Deployment gagal. Robocopy exit code: $rc"
        }

        # Pertahankan Web.config production
        Copy-Item "$Backup\Web.config" "$App\Web.config" -Force

        # Start App Pool
        Start-WebAppPool -Name $Pool

        $timeout = 30

        while ((Get-WebAppPoolState -Name $Pool).Value -ne "Started" -and $timeout -gt 0) {
            Start-Sleep -Seconds 1
            $timeout--
        }

        if ((Get-WebAppPoolState -Name $Pool).Value -ne "Started") {
            throw "App Pool gagal dijalankan."
        }

        Write-Output "Deployment berhasil. Robocopy exit code: $rc"
    }

    # ==================================================
    # HEALTH CHECK
    # ==================================================

    Write-Host "`n=== HEALTH CHECK ===" -ForegroundColor Cyan

    if (!(Test-ProductionHealth -Url $HealthUrl)) {
        throw "Health check gagal setelah deployment."
    }

    Write-Host "`nDEPLOYMENT BERHASIL!" -ForegroundColor Green
    Write-Host "Website : $HealthUrl"
    Write-Host "Backup  : $RemoteBackup"

    # ==================================================
    # CLEANUP STAGING
    # ==================================================

    
# ==================================================
# CLEANUP STAGING
# ==================================================

Write-Host "`n=== CLEANUP STAGING ===" -ForegroundColor Cyan

try {
    Invoke-Command -Session $Session -ArgumentList $RemoteStage -ScriptBlock {
        param($Stage)

        if (Test-Path -LiteralPath $Stage) {
            $cmd = "rd /s /q `"$Stage`""
            cmd.exe /c $cmd

            if (Test-Path -LiteralPath $Stage) {
                throw "Folder staging masih ada: $Stage"
            }
        }
    }

    Write-Host "Folder staging berhasil dibersihkan." -ForegroundColor Green
}
catch {
    Write-Warning "Cleanup staging gagal: $($_.Exception.Message)"
    Write-Warning "Deployment tetap dianggap berhasil karena aplikasi sudah lolos health check."
}


    Write-Host "Folder staging dibersihkan." -ForegroundColor Green

}
catch {

    Write-Host "`nDEPLOYMENT GAGAL!" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red

    # ==================================================
    # ROLLBACK
    # ==================================================

    if ($BackupReady -and $DeploymentStarted -and $Session) {

        Write-Host "`n=== ROLLBACK PRODUCTION ===" -ForegroundColor Yellow

        try {

            Invoke-Command -Session $Session -ArgumentList $RemoteBackup, $RemoteApp, $AppPool -ScriptBlock {
                param($Backup, $App, $Pool)

                $ErrorActionPreference = "Stop"

                Import-Module WebAdministration

                Stop-WebAppPool -Name $Pool

                $timeout = 30

                while ((Get-WebAppPoolState -Name $Pool).Value -ne "Stopped" -and $timeout -gt 0) {
                    Start-Sleep -Seconds 1
                    $timeout--
                }

                if ((Get-WebAppPoolState -Name $Pool).Value -ne "Stopped") {
                    throw "App Pool gagal dihentikan untuk rollback."
                }

                try {
                    robocopy $Backup $App /MIR /COPY:DAT /DCOPY:DAT /R:2 /W:2 /XJ /NFL /NDL /NP
                    $rc = $LASTEXITCODE

                    if ($rc -ge 8) {
                        throw "Rollback gagal. Robocopy exit code: $rc"
                    }
                }
                finally {
                    # Usahakan App Pool hidup kembali meskipun rollback gagal.
                    Start-WebAppPool -Name $Pool
                }

                $timeout = 30

                while ((Get-WebAppPoolState -Name $Pool).Value -ne "Started" -and $timeout -gt 0) {
                    Start-Sleep -Seconds 1
                    $timeout--
                }

                if ((Get-WebAppPoolState -Name $Pool).Value -ne "Started") {
                    throw "App Pool gagal dijalankan setelah rollback."
                }

                Write-Output "Rollback selesai."
            }

            Write-Host "Rollback berhasil." -ForegroundColor Green

            if (Test-ProductionHealth -Url $HealthUrl) {
                Write-Host "Website kembali normal setelah rollback." -ForegroundColor Green
            }
            else {
                Write-Host "PERINGATAN: Website belum lolos health check setelah rollback." -ForegroundColor Red
            }

        }
        catch {
            Write-Host "ROLLBACK GAGAL: $($_.Exception.Message)" -ForegroundColor Red
            Write-Host "Perlu pemeriksaan manual di server." -ForegroundColor Red
        }
    }

    throw
}
finally {

    if ($TransferDrive) {
        Remove-PSDrive -Name $TransferDrive.Name -Force -ErrorAction SilentlyContinue
    }

    if ($Session) {
        Remove-PSSession $Session -ErrorAction SilentlyContinue
    }

}
