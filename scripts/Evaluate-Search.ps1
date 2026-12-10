param(
    [string]$BaseUrl = 'http://localhost:5156',
    [switch]$AssertSmoke
)

$ErrorActionPreference = 'Stop'
$baseAddress = $BaseUrl.TrimEnd('/')

$cases = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'Search-Relevance.json') | ConvertFrom-Json
$collection = Invoke-RestMethod -Uri "$baseAddress/api/diagnostics/documents"
$availableTitles = $collection.documents.title
$missingTitles = @($cases | ForEach-Object { $_.relevant } |
    Where-Object { $_ -notin $availableTitles } | Sort-Object -Unique)
if ($missingTitles.Count -gt 0) {
    throw "The sample collection is missing $($missingTitles.Count) expected document(s). Start the app with a fresh evaluation database as described in the README."
}

$rows = foreach ($case in $cases) {
    $request = @{
        Method = 'Post'
        Uri = "$baseAddress/api/search/compare"
        ContentType = 'application/json'
        Body = @{ query = $case.query; topK = 5 } | ConvertTo-Json
    }
    $response = Invoke-RestMethod @request

    foreach ($mode in @('keyword', 'vector')) {
        $results = @($response.$mode)
        $rank = 0
        for ($i = 0; $i -lt $results.Count; $i++) {
            if ($results[$i].title -in $case.relevant) {
                $rank = $i + 1
                break
            }
        }

        [pscustomobject]@{
            Query = $case.query
            Kind = $case.kind
            Mode = $mode
            SampleHasRelevantDocument = $case.relevant.Count -gt 0
            Smoke = [bool]$case.smoke
            NoMatchSmoke = [bool]$case.noMatchSmoke
            ResultCount = $results.Count
            TopResult = $(if ($results.Count) { $results[0].title } else { '-' })
            FirstRelevantRank = $(if ($rank) { $rank } else { '-' })
            HitAt1 = [int]($rank -eq 1)
            HitAt5 = [int]($rank -gt 0)
            ReciprocalRank = $(if ($rank) { 1.0 / $rank } else { 0.0 })
        }
    }
}

function Show-Metrics($groups) {
    $groups | ForEach-Object {
        [pscustomobject]@{
            Group = $_.Name
            Queries = $_.Count
            'Hit@1' = [math]::Round(($_.Group | Measure-Object HitAt1 -Average).Average, 3)
            'Hit@5' = [math]::Round(($_.Group | Measure-Object HitAt5 -Average).Average, 3)
            'MRR@5' = [math]::Round(($_.Group | Measure-Object ReciprocalRank -Average).Average, 3)
        }
    } | Format-Table
}

$rows | Format-Table Query, Mode, FirstRelevantRank, TopResult
$positive = $rows | Where-Object SampleHasRelevantDocument
'Ranking metrics for queries with relevant documents'
Show-Metrics ($positive | Group-Object Mode)
Show-Metrics ($positive | Group-Object Kind, Mode)

'Results returned for queries with no relevant sample document'
$rows | Where-Object { -not $_.SampleHasRelevantDocument } | Format-Table Query, Mode, ResultCount, TopResult

if ($AssertSmoke) {
    $failures = @($rows | Where-Object {
        ($_.NoMatchSmoke -and $_.ResultCount -ne 0) -or
        ($_.Smoke -and (($_.Mode -eq 'keyword' -and $_.ResultCount -ne 0) -or
            ($_.Mode -eq 'vector' -and $_.HitAt5 -ne 1)))
    })
    if ($failures.Count -gt 0) {
        throw "Search smoke checks failed for $($failures.Query -join ', ')."
    }
    'Typo and no-match smoke checks passed.'
}
