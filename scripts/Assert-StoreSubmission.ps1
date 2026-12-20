<#
.SYNOPSIS
    Stops a Microsoft Store action that would disturb a submission Microsoft is still working on (R-13).

.DESCRIPTION
    Used by .github/workflows/store.yml. "msstore publish" deletes a pending submission before it creates a new draft,
    so "draft" must not run while an earlier submission is being processed, certified or published. "submit" needs a
    draft. "check" only prints what is possible. The submission file is the JSON printed by "msstore submission get":
    the pending submission, or the last published one if there is none.

    Status values: https://learn.microsoft.com/windows/uwp/monetize/get-status-for-an-app-submission

.EXAMPLE
    ./scripts/Assert-StoreSubmission.ps1 -Action draft -SubmissionFile submission.json
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('check', 'draft', 'submit')]
    [string]$Action,
    [Parameter(Mandatory)]
    [string]$SubmissionFile
)

$ErrorActionPreference = 'Stop'
# Only known harmless states are listed, so an unknown or new status stops the action
$allowed = @{
    draft  = 'Published', 'PendingCommit', 'Canceled', 'CommitFailed', 'PreProcessingFailed', 'CertificationFailed',
             'PublishFailed', 'ReleaseFailed'
    submit = , 'PendingCommit'
}

$status = (Get-Content $SubmissionFile -Raw -Encoding utf8 | ConvertFrom-Json).Status
if (-not $status) { throw 'The status of the latest submission could not be read' }
Write-Host "Latest submission: $status"

if ($Action -eq 'check') {
    foreach ($name in 'draft', 'submit') {
        Write-Host ("{0}: {1}" -f $name, $(if ($allowed[$name] -contains $status) { 'possible' } else { 'not possible now' }))
    }
    return
}
if ($allowed[$Action] -notcontains $status) {
    if ($Action -eq 'submit') { throw "There is no draft to submit (status: $status)" }
    throw "Microsoft is still working on the latest submission (status: $status). Nothing was changed. Run 'draft' by hand with the release tag when it is published."
}
