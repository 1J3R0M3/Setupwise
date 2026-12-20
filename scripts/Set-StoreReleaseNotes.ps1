<#
.SYNOPSIS
    Puts the "What's new" texts from docs/store-listing.md into a Microsoft Store submission (R-13).

.DESCRIPTION
    Used by .github/workflows/store.yml. Without -SubmissionFile it only checks that the texts in both languages
    belong to the given version. The submission file is the JSON printed by "msstore submission get".

.EXAMPLE
    ./scripts/Set-StoreReleaseNotes.ps1 -Version 1.2.0
    ./scripts/Set-StoreReleaseNotes.ps1 -Version 1.2.0 -SubmissionFile submission.json
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Version,
    [string]$SubmissionFile
)

$ErrorActionPreference = 'Stop'
$listingFile = Join-Path $PSScriptRoot '../docs/store-listing.md'
$maxLength = 1500   # Partner Center limit
$headings = @{ de = 'Neuigkeiten in dieser Version'; en = "What's new in this version" }

$listing = (Get-Content $listingFile -Raw -Encoding utf8) -replace "`r`n", "`n"
$notes = @{}
foreach ($language in $headings.Keys) {
    $pattern = '(?ms)^### ' + [regex]::Escape($headings[$language]) + '[^\n]*\n(.*?)(?=^#|^---|\z)'
    $text = [regex]::Match($listing, $pattern).Groups[1].Value.Trim()
    if (-not $text.StartsWith("Version ${Version}:")) {
        throw "docs/store-listing.md: the '$language' release notes do not start with 'Version ${Version}:'"
    }
    if ($text.Length -gt $maxLength) {
        throw "docs/store-listing.md: the '$language' release notes have $($text.Length) characters (max. $maxLength)"
    }
    $notes[$language] = $text
}
Write-Host "Release notes for $Version found (de, en)"
if (-not $SubmissionFile) { return }

$submission = Get-Content $SubmissionFile -Raw -Encoding utf8 | ConvertFrom-Json
$updated = @()
foreach ($listingEntry in $submission.Listings.PSObject.Properties) {
    $language = ($listingEntry.Name -split '-')[0]
    if (-not $notes.ContainsKey($language)) {
        Write-Warning "No release notes for the Store listing '$($listingEntry.Name)'"
        continue
    }
    $listingEntry.Value.BaseListing | Add-Member -NotePropertyName ReleaseNotes -NotePropertyValue $notes[$language] -Force
    $updated += $listingEntry.Name
}
if (-not $updated) { throw 'The submission has no German or English listing' }
$submission | ConvertTo-Json -Depth 32 | Set-Content $SubmissionFile -Encoding utf8
Write-Host "Release notes set for: $($updated -join ', ')"
