# Xefww ConfigEditor - Installer (grabs files from GitHub)
# Repo: https://github.com/Cg231/Xefww-ConfigEditor
$ErrorActionPreference = 'Stop'
$RepoUrl = 'https://github.com/Cg231/Xefww-ConfigEditor'
$OwnerRepo = 'Cg231/Xefww-ConfigEditor'
$ApiLatestRelease = "https://api.github.com/repos/$OwnerRepo/releases/latest"
$DefaultInstallDir = Join-Path $env:LOCALAPPDATA 'XefwwConfigEditor'
$AppName = 'Xefww ConfigEditor'
$ExeName = 'XefwwConfigEditor.exe'

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$form = New-Object System.Windows.Forms.Form
$form.Text = "$AppName - Setup Wizard"
$form.Size = New-Object System.Drawing.Size(660, 460)
$form.StartPosition = 'CenterScreen'
$form.FormBorderStyle = 'FixedDialog'
$form.MaximizeBox = $false
$form.BackColor = [System.Drawing.Color]::FromArgb(12,16,22)

$header = New-Object System.Windows.Forms.Panel
$header.Size = New-Object System.Drawing.Size(660, 86)
$header.Location = New-Object System.Drawing.Point(0,0)
$header.BackColor = [System.Drawing.Color]::FromArgb(24,92,196)
$form.Controls.Add($header)

$title = New-Object System.Windows.Forms.Label
$title.Text = 'Xefww ConfigEditor'
$title.ForeColor = [System.Drawing.Color]::White
$title.Font = New-Object System.Drawing.Font('Segoe UI', 20, [System.Drawing.FontStyle]::Bold)
$title.AutoSize = $true
$title.Location = New-Object System.Drawing.Point(20,14)
$header.Controls.Add($title)

$subtitle = New-Object System.Windows.Forms.Label
$subtitle.Text = 'Install Wizard  -  Downloads/Installs from GitHub'
$subtitle.ForeColor = [System.Drawing.Color]::FromArgb(225,238,255)
$subtitle.Font = New-Object System.Drawing.Font('Segoe UI', 10)
$subtitle.AutoSize = $true
$subtitle.Location = New-Object System.Drawing.Point(22,54)
$header.Controls.Add($subtitle)

$body = New-Object System.Windows.Forms.Panel
$body.Location = New-Object System.Drawing.Point(0,86)
$body.Size = New-Object System.Drawing.Size(660, 290)
$body.BackColor = [System.Drawing.Color]::FromArgb(12,16,22)
$form.Controls.Add($body)

$info = New-Object System.Windows.Forms.Label
$info.Text = "Source: $RepoUrl`r`n`r`nHow this works:`r`n- Downloads the latest release app from GitHub Releases.`r`n- Installs the desktop app (not a browser page).`r`n- Creates Desktop and Start Menu shortcuts.`r`n`r`nTip: If GitHub Releases has no asset yet, include XefwwConfigEditor.exe in 'app\' next to this script."
$info.ForeColor = [System.Drawing.Color]::FromArgb(225,235,245)
$info.Font = New-Object System.Drawing.Font('Segoe UI', 9)
$info.Size = New-Object System.Drawing.Size(600, 145)
$info.Location = New-Object System.Drawing.Point(24,14)
$body.Controls.Add($info)

$pathLabel = New-Object System.Windows.Forms.Label
$pathLabel.Text = 'Install location:'
$pathLabel.ForeColor = [System.Drawing.Color]::FromArgb(180,200,220)
$pathLabel.Font = New-Object System.Drawing.Font('Segoe UI', 9, [System.Drawing.FontStyle]::Bold)
$pathLabel.AutoSize = $true
$pathLabel.Location = New-Object System.Drawing.Point(24,166)
$body.Controls.Add($pathLabel)

$pathBox = New-Object System.Windows.Forms.TextBox
$pathBox.Text = $DefaultInstallDir
$pathBox.Size = New-Object System.Drawing.Size(480, 24)
$pathBox.Location = New-Object System.Drawing.Point(24,190)
$pathBox.BackColor = [System.Drawing.Color]::FromArgb(28,38,52)
$pathBox.ForeColor = [System.Drawing.Color]::White
$pathBox.BorderStyle = 'FixedSingle'
$body.Controls.Add($pathBox)

$browse = New-Object System.Windows.Forms.Button
$browse.Text = 'Browse...'
$browse.Size = New-Object System.Drawing.Size(90, 26)
$browse.Location = New-Object System.Drawing.Point(514,188)
$browse.FlatStyle = 'Flat'
$browse.BackColor = [System.Drawing.Color]::FromArgb(40,55,72)
$browse.ForeColor = [System.Drawing.Color]::White
$browse.Add_Click({
  $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
  $dlg.Description = 'Choose install folder'
  $dlg.SelectedPath = $pathBox.Text
  if ($dlg.ShowDialog() -eq 'OK') { $pathBox.Text = $dlg.SelectedPath }
})
$body.Controls.Add($browse)

$chkDesktop = New-Object System.Windows.Forms.CheckBox
$chkDesktop.Text = 'Create Desktop shortcut'
$chkDesktop.Checked = $true
$chkDesktop.AutoSize = $true
$chkDesktop.ForeColor = [System.Drawing.Color]::White
$chkDesktop.Location = New-Object System.Drawing.Point(24,222)
$body.Controls.Add($chkDesktop)

$chkStart = New-Object System.Windows.Forms.CheckBox
$chkStart.Text = 'Create Start Menu shortcut'
$chkStart.Checked = $true
$chkStart.AutoSize = $true
$chkStart.ForeColor = [System.Drawing.Color]::White
$chkStart.Location = New-Object System.Drawing.Point(220,222)
$body.Controls.Add($chkStart)

$status = New-Object System.Windows.Forms.Label
$status.Text = 'Ready to install from GitHub.'
$status.ForeColor = [System.Drawing.Color]::FromArgb(140,210,140)
$status.Font = New-Object System.Drawing.Font('Segoe UI', 9)
$status.AutoSize = $true
$status.Location = New-Object System.Drawing.Point(24,328)
$form.Controls.Add($status)

$footer = New-Object System.Windows.Forms.Panel
$footer.Size = New-Object System.Drawing.Size(660, 58)
$footer.Location = New-Object System.Drawing.Point(0,364)
$footer.BackColor = [System.Drawing.Color]::FromArgb(10,13,18)
$form.Controls.Add($footer)

$cancel = New-Object System.Windows.Forms.Button
$cancel.Text = 'Cancel'
$cancel.Size = New-Object System.Drawing.Size(90, 30)
$cancel.Location = New-Object System.Drawing.Point(430,14)
$cancel.FlatStyle = 'Flat'
$cancel.BackColor = [System.Drawing.Color]::FromArgb(45,55,68)
$cancel.ForeColor = [System.Drawing.Color]::White
$cancel.Add_Click({ $form.Tag = 'cancel'; $form.Close() })
$footer.Controls.Add($cancel)

$installBtn = New-Object System.Windows.Forms.Button
$installBtn.Text = 'Install'
$installBtn.Size = New-Object System.Drawing.Size(100, 30)
$installBtn.Location = New-Object System.Drawing.Point(530,14)
$installBtn.FlatStyle = 'Flat'
$installBtn.BackColor = [System.Drawing.Color]::FromArgb(24,92,196)
$installBtn.ForeColor = [System.Drawing.Color]::White
$installBtn.Font = New-Object System.Drawing.Font('Segoe UI', 9, [System.Drawing.FontStyle]::Bold)
$footer.Controls.Add($installBtn)

$installBtn.Add_Click({
  try {
    $installDir = $pathBox.Text.Trim()
    if ([string]::IsNullOrWhiteSpace($installDir)) { throw 'Please choose an install location.' }
    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
    $target = Join-Path $installDir $ExeName

    $localFallback = Join-Path $PSScriptRoot "app\$ExeName"
    $got = $false

    $status.Text = 'Checking GitHub Releases...'
    $form.Refresh()

    # 1) Try GitHub API latest release assets
    try {
      [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 -bor [Net.SecurityProtocolType]::Tls13
      $headers = @{ 'User-Agent' = 'Xefww-ConfigEditor-Setup' }
      $rel = Invoke-RestMethod -Uri $ApiLatestRelease -Headers $headers -TimeoutSec 20
      foreach ($asset in $rel.assets) {
        if ($asset.name -eq $ExeName -or $asset.name -like '*.exe') {
          $status.Text = "Downloading $($asset.name) from GitHub..."
          $form.Refresh()
          Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $target -Headers $headers -TimeoutSec 300
          $got = $true
          break
        }
      }
      if (-not $got) {
        # try zip asset
        foreach ($asset in $rel.assets) {
          if ($asset.name -like '*.zip') {
            $status.Text = "Downloading $($asset.name)..."
            $form.Refresh()
            $zip = Join-Path $env:TEMP $asset.name
            Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip -Headers $headers -TimeoutSec 300
            $tmpExtract = Join-Path $env:TEMP ('xefww_extract_' + [guid]::NewGuid().ToString('n'))
            Expand-Archive -Path $zip -DestinationPath $tmpExtract -Force
            $found = Get-ChildItem -Path $tmpExtract -Recurse -Filter $ExeName | Select-Object -First 1
            if ($found) { Copy-Item $found.FullName $target -Force; $got = $true }
            Remove-Item $zip -Force -ErrorAction SilentlyContinue
            Remove-Item $tmpExtract -Recurse -Force -ErrorAction SilentlyContinue
            break
          }
        }
      }
    } catch {
      # release may not exist yet; fall back below
    }

    # 2) Fallback: direct raw exe in repo (if published to repo) or bundled exe
    if (-not $got) {
      try {
        $status.Text = 'Trying direct download from GitHub repo...'
        $form.Refresh()
        $rawUrl = "$RepoUrl/raw/main/release/$ExeName"
        Invoke-WebRequest -Uri $rawUrl -OutFile $target -Headers @{ 'User-Agent' = 'Xefww-ConfigEditor-Setup' } -TimeoutSec 120
        if ((Get-Item $target).Length -gt 1000000) { $got = $true } else { Remove-Item $target -Force -ErrorAction SilentlyContinue }
      } catch {}
    }

    if (-not $got -and (Test-Path $localFallback)) {
      $status.Text = 'Using bundled app (offline fallback)...'
      $form.Refresh()
      Copy-Item $localFallback $target -Force
      $got = $true
    }

    if (-not $got) {
      throw "Could not download $ExeName from GitHub.`r`n`r`nFix: publish a GitHub Release with $ExeName attached (or put it in release/$ExeName in the repo), then run Setup.bat again."
    }

    $status.Text = 'Creating shortcuts...'
    $form.Refresh()
    $shell = New-Object -ComObject WScript.Shell
    if ($chkStart.Checked) {
      $startMenu = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'
      $lnk = $shell.CreateShortcut((Join-Path $startMenu 'Xefww ConfigEditor.lnk'))
      $lnk.TargetPath = $target
      $lnk.WorkingDirectory = $installDir
      $lnk.Description = 'Xefww ConfigEditor - Apex Legends desktop config app'
      $lnk.Save()
    }
    if ($chkDesktop.Checked) {
      $desktop = [Environment]::GetFolderPath('Desktop')
      $lnk2 = $shell.CreateShortcut((Join-Path $desktop 'Xefww ConfigEditor.lnk'))
      $lnk2.TargetPath = $target
      $lnk2.WorkingDirectory = $installDir
      $lnk2.Description = 'Xefww ConfigEditor - Apex Legends desktop config app'
      $lnk2.Save()
    }

    # Uninstall script
    $uninstallScript = @"
@echo off
setlocal
echo Uninstalling Xefww ConfigEditor...
del /q "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Xefww ConfigEditor.lnk" >nul 2>nul
del /q "%USERPROFILE%\Desktop\Xefww ConfigEditor.lnk" >nul 2>nul
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Sleep -Milliseconds 300; Remove-Item -LiteralPath '$installDir' -Recurse -Force -ErrorAction SilentlyContinue"
echo Done.
pause
"@
    Set-Content -Path (Join-Path $installDir 'Uninstall.bat') -Value $uninstallScript -Encoding ASCII

    $result = [System.Windows.Forms.MessageBox]::Show("Xefww ConfigEditor installed successfully!`r`n`r`nLocation:`r`n$installDir`r`n`r`nLaunch it now?", 'Setup Complete', [System.Windows.Forms.MessageBoxButtons]::YesNo, [System.Windows.Forms.MessageBoxIcon]::Information)
    if ($result -eq [System.Windows.Forms.DialogResult]::Yes) { Start-Process $target }
    $form.Tag = 'ok'
    $form.Close()
  } catch {
    [System.Windows.Forms.MessageBox]::Show("Install failed:`r`n$($_.Exception.Message)", 'Setup Error', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error)
    $status.Text = 'Install failed (see message).'
    $status.ForeColor = [System.Drawing.Color]::FromArgb(255,120,120)
  }
})

[void]$form.ShowDialog()
if ($form.Tag -ne 'ok') { exit 1 }
