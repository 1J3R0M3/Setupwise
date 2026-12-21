<#
.SYNOPSIS
    Replaces the screenshots of a Microsoft Store submission with those in docs/store-screenshots (R-13).

.DESCRIPTION
    Used by .github/workflows/store.yml. Without -SubmissionFile it only checks the image files against the limits of
    the Store. With it, the screenshots of the German and English listing are swapped in the submission file (the JSON
    printed by "msstore submission get"), and a ZIP with the package and the new images is written. The Store takes
    all new files of a submission from one ZIP, so the package has to be in it again. Logos are left alone.

.EXAMPLE
    ./scripts/Set-StoreScreenshots.ps1 -Version 1.2.2
    ./scripts/Set-StoreScreenshots.ps1 -Version 1.2.2 -SubmissionFile submission.json -PackageFile app.msix -ZipFile upload.zip
#>
[CmdletBinding(DefaultParameterSetName = 'Check')]
param(
    [Parameter(Mandatory)]
    [string]$Version,
    [Parameter(Mandatory, ParameterSetName = 'Update')]
    [string]$SubmissionFile,
    [Parameter(Mandatory, ParameterSetName = 'Update')]
    [string]$PackageFile,
    [Parameter(Mandatory, ParameterSetName = 'Update')]
    [string]$ZipFile
)

$ErrorActionPreference = 'Stop'
$maxCount = 10   # Partner Center: 1 to 10 PNG files per listing, 1366 x 768 or larger, up to 3840 x 2160

$images = @{}
foreach ($language in 'de', 'en') {
    $files = @(Get-ChildItem (Join-Path $PSScriptRoot "../docs/store-screenshots/$language") -Filter *.png | Sort-Object Name)
    if ($files.Count -lt 1 -or $files.Count -gt $maxCount) {
        throw "docs/store-screenshots/${language}: expected 1 to $maxCount PNG files, found $($files.Count)"
    }
    foreach ($file in $files) {
        # Width and height are big-endian numbers at a fixed place in every PNG file
        $bytes = [System.IO.File]::ReadAllBytes($file.FullName)
        $width = [int]$bytes[18] * 256 + $bytes[19]
        $height = [int]$bytes[22] * 256 + $bytes[23]
        if ($width -lt 1366 -or $height -lt 768 -or $width -gt 3840 -or $height -gt 2160) {
            throw "docs/store-screenshots/$language/$($file.Name) is $width x $height, the Store wants 1366 x 768 to 3840 x 2160"
        }
    }
    $images[$language] = $files
}
Write-Host "Store screenshots found (de: $($images.de.Count), en: $($images.en.Count))"
if ($PSCmdlet.ParameterSetName -eq 'Check') { return }

$content = Join-Path ([System.IO.Path]::GetTempPath()) "setupwise-store-$([guid]::NewGuid().ToString('N'))"
New-Item $content -ItemType Directory | Out-Null
try {
    Copy-Item $PackageFile $content

    $submission = Get-Content $SubmissionFile -Raw -Encoding utf8 | ConvertFrom-Json
    $updated = @()
    foreach ($listingEntry in $submission.Listings.PSObject.Properties) {
        $language = ($listingEntry.Name -split '-')[0]
        if (-not $images.ContainsKey($language)) {
            Write-Warning "No screenshots for the Store listing '$($listingEntry.Name)'"
            continue
        }
        $result = @()
        foreach ($image in @($listingEntry.Value.BaseListing.Images | Where-Object { $_ })) {
            if ($image.ImageType -eq 'Screenshot') {
                if ($image.FileStatus -eq 'PendingUpload') { continue }   # never uploaded, nothing to delete
                $image.FileStatus = 'PendingDelete'
            }
            $result += $image
        }
        $folder = New-Item (Join-Path $content $listingEntry.Name) -ItemType Directory
        foreach ($file in $images[$language]) {
            # The version keeps the name apart from the image it replaces
            $name = "$Version-$($file.Name)"
            Copy-Item $file.FullName (Join-Path $folder.FullName $name)
            # Backslash as in Microsoft's documentation and CLI
            $result += [pscustomobject]@{ FileName = "$($listingEntry.Name)\$name"; FileStatus = 'PendingUpload'; ImageType = 'Screenshot' }
        }
        $listingEntry.Value.BaseListing | Add-Member -NotePropertyName Images -NotePropertyValue $result -Force
        $updated += $listingEntry.Name
    }
    if (-not $updated) { throw 'The submission has no German or English listing' }

    if (Test-Path $ZipFile) { Remove-Item $ZipFile }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($content, $ZipFile)
    $submission | ConvertTo-Json -Depth 32 | Set-Content $SubmissionFile -Encoding utf8
    Write-Host "Screenshots replaced for: $($updated -join ', ')"
}
finally {
    Remove-Item $content -Recurse -Force
}
