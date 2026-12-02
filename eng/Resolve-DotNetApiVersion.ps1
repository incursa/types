[CmdletBinding()]
param(
    [string] $Repository = '.',
    [string] $ProjectsRoot = 'src',
    [string] $FirstReleaseVersion = '1.0.0',
    [string] $BaselineTag = '',
    [string] $RequestedVersion = '',
    [string] $TagPrefix = 'v',
    [string] $GitHubOutput = '',
    [string] $SummaryPath = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$stableSemVer = '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$'
$baselineFileNames = @('PublicAPI.Shipped.txt', 'PublicAPI.Unshipped.txt')
$repositoryRoot = (Resolve-Path -LiteralPath $Repository).Path

function Invoke-Git {
    param(
        [Parameter(Mandatory)]
        [string[]] $Arguments,
        [switch] $AllowMissing
    )

    $output = @(& git -C $repositoryRoot @Arguments 2>&1 | ForEach-Object { "$_" })
    $exitCode = $LASTEXITCODE
    if ($exitCode -ne 0) {
        if ($AllowMissing) { return '' }
        throw "git $($Arguments -join ' ') failed: $($output -join [Environment]::NewLine)"
    }

    return $output -join "`n"
}

function Get-StableVersion {
    param(
        [Parameter(Mandatory)]
        [string] $Value,
        [Parameter(Mandatory)]
        [string] $Name
    )

    if ($Value -notmatch $stableSemVer) {
        throw "$Name '$Value' must be stable SemVer x.y.z."
    }

    return [version] $Value
}

function Get-NextVersion {
    param(
        [Parameter(Mandatory)]
        [version] $Version,
        [Parameter(Mandatory)]
        [ValidateSet('Major', 'Minor', 'Patch')]
        [string] $Bump
    )

    switch ($Bump) {
        'Major' { return [version]::new($Version.Major + 1, 0, 0) }
        'Minor' { return [version]::new($Version.Major, $Version.Minor + 1, 0) }
        'Patch' { return [version]::new($Version.Major, $Version.Minor, $Version.Build + 1) }
    }
}

function Get-NormalizedApiLines {
    param([AllowEmptyString()][string] $Content)

    $lines = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($rawLine in ($Content -split "`r?`n")) {
        $line = $rawLine.Trim()
        if ([string]::IsNullOrWhiteSpace($line) -or $line.StartsWith('#', [StringComparison]::Ordinal)) {
            continue
        }
        [void] $lines.Add($line)
    }
    return ,$lines
}

function Get-CurrentProjects {
    param([Parameter(Mandatory)][string] $Root)

    $fullRoot = Join-Path $repositoryRoot $Root
    if (-not (Test-Path -LiteralPath $fullRoot -PathType Container)) {
        throw "Projects root does not exist: $Root"
    }

    $projects = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    Get-ChildItem -LiteralPath $fullRoot -Filter *.csproj -Recurse -File | ForEach-Object {
        $directory = $_.DirectoryName
        $hasBaseline = $baselineFileNames | Where-Object { Test-Path -LiteralPath (Join-Path $directory $_) -PathType Leaf }
        if ($hasBaseline) {
            $relative = [System.IO.Path]::GetRelativePath($repositoryRoot, $directory).Replace('\', '/')
            [void] $projects.Add($relative)
        }
    }
    if ($projects.Count -eq 0) {
        throw "No projects with PublicAPI baselines were found under '$Root'."
    }
    return ,$projects
}

function Get-TaggedProjects {
    param(
        [Parameter(Mandatory)][string] $Tag,
        [Parameter(Mandatory)][string] $Root
    )

    $files = (Invoke-Git -Arguments @('ls-tree', '-r', '--name-only', $Tag, '--', $Root)) -split "`r?`n"
    $projectDirectories = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $baselineDirectories = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($file in $files) {
        if ([string]::IsNullOrWhiteSpace($file)) { continue }
        $normalized = $file.Replace('\', '/')
        $directory = [System.IO.Path]::GetDirectoryName($normalized).Replace('\', '/')
        if ($normalized.EndsWith('.csproj', [StringComparison]::OrdinalIgnoreCase)) {
            [void] $projectDirectories.Add($directory)
        }
        if ($baselineFileNames -contains [System.IO.Path]::GetFileName($normalized)) {
            [void] $baselineDirectories.Add($directory)
        }
    }

    $projects = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($directory in $projectDirectories) {
        if ($baselineDirectories.Contains($directory)) { [void] $projects.Add($directory) }
    }
    return ,$projects
}

function Get-ApiSurface {
    param(
        [Parameter(Mandatory)][string] $Project,
        [string] $Tag = '',
        [switch] $IncludeUnshipped
    )

    $surface = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $fileNames = if ($IncludeUnshipped) { $baselineFileNames } else { @('PublicAPI.Shipped.txt') }
    foreach ($name in $fileNames) {
        $relative = "$Project/$name"
        if ($Tag) {
            $content = Invoke-Git -Arguments @('show', "$Tag`:$relative") -AllowMissing
        }
        else {
            $path = Join-Path $repositoryRoot $relative
            $content = if (Test-Path -LiteralPath $path -PathType Leaf) { Get-Content -LiteralPath $path -Raw -Encoding utf8 } else { '' }
        }
        foreach ($line in (Get-NormalizedApiLines -Content $content)) { [void] $surface.Add($line) }
    }
    return ,$surface
}

function Get-TargetFrameworks {
    param(
        [Parameter(Mandatory)][string] $Project,
        [string] $Tag = ''
    )

    if ($Tag) {
        $projectFile = ((Invoke-Git -Arguments @('ls-tree', '-r', '--name-only', $Tag, '--', $Project)) -split "`r?`n") |
            Where-Object { $_.EndsWith('.csproj', [StringComparison]::OrdinalIgnoreCase) } |
            Select-Object -First 1
        $content = if ($projectFile) { Invoke-Git -Arguments @('show', "$Tag`:$projectFile") } else { '' }
    }
    else {
        $projectFile = Get-ChildItem -LiteralPath (Join-Path $repositoryRoot $Project) -Filter *.csproj -File |
            Select-Object -First 1
        $content = if ($projectFile) { Get-Content -LiteralPath $projectFile.FullName -Raw -Encoding utf8 } else { '' }
    }

    $frameworks = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($match in [regex]::Matches($content, '<TargetFrameworks?>([^<]+)</TargetFrameworks?>', [Text.RegularExpressions.RegexOptions]::IgnoreCase)) {
        foreach ($framework in ($match.Groups[1].Value -split ';')) {
            $normalized = $framework.Trim()
            if (-not [string]::IsNullOrWhiteSpace($normalized)) { [void] $frameworks.Add($normalized) }
        }
    }
    return ,$frameworks
}

function Get-SetDifferenceCount {
    param(
        [Parameter(Mandatory)][System.Collections.Generic.HashSet[string]] $Left,
        [Parameter(Mandatory)][System.Collections.Generic.HashSet[string]] $Right
    )

    $count = 0
    foreach ($value in $Left) {
        if (-not $Right.Contains($value)) { $count++ }
    }
    return $count
}

if ($ProjectsRoot -notmatch '^[A-Za-z0-9._/-]+$' -or
    [System.IO.Path]::IsPathRooted($ProjectsRoot) -or
    $ProjectsRoot.Replace('\', '/').Split('/') -contains '..') {
    throw 'ProjectsRoot must be a safe repository-relative path.'
}
if ([string]::IsNullOrWhiteSpace($TagPrefix) -or $TagPrefix -match '\s') {
    throw 'TagPrefix must be non-empty and contain no whitespace.'
}

[void] (Invoke-Git -Arguments @('rev-parse', '--is-inside-work-tree'))
$firstVersion = Get-StableVersion -Value $FirstReleaseVersion -Name 'First release version'
$baselineVersion = $null
if ($BaselineTag) {
    if (-not $BaselineTag.StartsWith($TagPrefix, [StringComparison]::Ordinal)) {
        throw "Baseline tag '$BaselineTag' must start with '$TagPrefix'."
    }
    $baselineVersion = Get-StableVersion -Value $BaselineTag.Substring($TagPrefix.Length) -Name 'Baseline tag version'
    [void] (Invoke-Git -Arguments @('rev-parse', '--verify', "refs/tags/$BaselineTag`^{commit}"))
}
else {
    $releaseTags = @()
    foreach ($tag in ((Invoke-Git -Arguments @('tag', '--list', "$TagPrefix*")) -split "`r?`n")) {
        if ([string]::IsNullOrWhiteSpace($tag) -or -not $tag.StartsWith($TagPrefix, [StringComparison]::Ordinal)) { continue }
        $versionText = $tag.Substring($TagPrefix.Length)
        if ($versionText -match $stableSemVer) {
            $releaseTags += [pscustomobject]@{ Tag = $tag; Version = [version] $versionText }
        }
    }
    $latest = $releaseTags | Sort-Object Version | Select-Object -Last 1
    if ($latest) {
        $BaselineTag = $latest.Tag
        $baselineVersion = $latest.Version
    }
}

$currentProjects = Get-CurrentProjects -Root $ProjectsRoot
$unshippedProjects = [System.Collections.Generic.List[string]]::new()
foreach ($project in ($currentProjects | Sort-Object)) {
    $path = Join-Path $repositoryRoot "$project/PublicAPI.Unshipped.txt"
    $content = if (Test-Path -LiteralPath $path -PathType Leaf) { Get-Content -LiteralPath $path -Raw -Encoding utf8 } else { '' }
    $unshipped = Get-NormalizedApiLines -Content $content
    if ($unshipped.Count -gt 0) { $unshippedProjects.Add("$project ($($unshipped.Count))") }
}
if ($unshippedProjects.Count -gt 0) {
    throw "Stable version planning requires empty PublicAPI.Unshipped.txt files. Move intentional public APIs into PublicAPI.Shipped.txt or use a prerelease/development version. Unshipped declarations: $($unshippedProjects -join ', ')."
}

$deltas = [System.Collections.Generic.List[object]]::new()
if (-not $BaselineTag) {
    foreach ($project in ($currentProjects | Sort-Object)) {
        $surface = Get-ApiSurface -Project $project
        $frameworks = Get-TargetFrameworks -Project $project
        $deltas.Add([pscustomobject]@{ Project = $project; Kind = 'Initial'; Added = $surface.Count; Removed = 0; FrameworkChange = "Initial: $(@($frameworks | Sort-Object) -join ', ')" })
    }
    $changeKind = 'Initial'
    $requiredBump = 'Initial'
    $minimumVersion = $firstVersion
}
else {
    $priorProjects = Get-TaggedProjects -Tag $BaselineTag -Root $ProjectsRoot
    $allProjects = @($currentProjects) + @($priorProjects) | Sort-Object -Unique
    foreach ($project in $allProjects) {
        if (-not $currentProjects.Contains($project)) {
            $priorSurface = Get-ApiSurface -Project $project -Tag $BaselineTag -IncludeUnshipped
            $deltas.Add([pscustomobject]@{ Project = $project; Kind = 'Breaking'; Added = 0; Removed = $priorSurface.Count; FrameworkChange = 'Project removed' })
            continue
        }
        if (-not $priorProjects.Contains($project)) {
            $currentSurface = Get-ApiSurface -Project $project
            $currentFrameworks = Get-TargetFrameworks -Project $project
            $deltas.Add([pscustomobject]@{ Project = $project; Kind = 'Additive'; Added = $currentSurface.Count; Removed = 0; FrameworkChange = "Added: $(@($currentFrameworks | Sort-Object) -join ', ')" })
            continue
        }
        $currentSurface = Get-ApiSurface -Project $project
        $priorSurface = Get-ApiSurface -Project $project -Tag $BaselineTag -IncludeUnshipped
        $added = Get-SetDifferenceCount -Left $currentSurface -Right $priorSurface
        $removed = Get-SetDifferenceCount -Left $priorSurface -Right $currentSurface
        $currentFrameworks = Get-TargetFrameworks -Project $project
        $priorFrameworks = Get-TargetFrameworks -Project $project -Tag $BaselineTag
        $addedFrameworks = @($currentFrameworks | Where-Object { -not $priorFrameworks.Contains($_) } | Sort-Object)
        $removedFrameworks = @($priorFrameworks | Where-Object { -not $currentFrameworks.Contains($_) } | Sort-Object)
        $kind = if ($removed -gt 0 -or $removedFrameworks.Count -gt 0) { 'Breaking' } elseif ($added -gt 0 -or $addedFrameworks.Count -gt 0) { 'Additive' } else { 'NoChange' }
        $frameworkChanges = @()
        if ($addedFrameworks.Count -gt 0) { $frameworkChanges += "Added: $($addedFrameworks -join ', ')" }
        if ($removedFrameworks.Count -gt 0) { $frameworkChanges += "Removed: $($removedFrameworks -join ', ')" }
        $frameworkChange = if ($frameworkChanges.Count -gt 0) { $frameworkChanges -join '; ' } else { 'No change' }
        $deltas.Add([pscustomobject]@{ Project = $project; Kind = $kind; Added = $added; Removed = $removed; FrameworkChange = $frameworkChange })
    }
    $changeKind = if ($deltas.Kind -contains 'Breaking') { 'Breaking' } elseif ($deltas.Kind -contains 'Additive') { 'Additive' } else { 'NoChange' }
    $requiredBump = @{ Breaking = 'Major'; Additive = 'Minor'; NoChange = 'Patch' }[$changeKind]
    $minimumVersion = Get-NextVersion -Version $baselineVersion -Bump $requiredBump
}

$candidateVersion = if ($RequestedVersion) { Get-StableVersion -Value $RequestedVersion -Name 'Requested version' } else { $minimumVersion }
if ($candidateVersion -lt $minimumVersion) {
    throw "Requested version $candidateVersion is below the required minimum $minimumVersion ($requiredBump)."
}
if ($baselineVersion -and $candidateVersion -le $baselineVersion) {
    throw "Candidate version $candidateVersion must be greater than baseline $baselineVersion."
}

$values = [ordered]@{
    version = "$candidateVersion"
    required_bump = $requiredBump
    change_kind = $changeKind
    baseline_tag = $BaselineTag
}
if ($GitHubOutput) {
    foreach ($entry in $values.GetEnumerator()) {
        Add-Content -LiteralPath $GitHubOutput -Value "$($entry.Key)=$($entry.Value)" -Encoding utf8
    }
}
if ($SummaryPath) {
    $summary = [System.Collections.Generic.List[string]]::new()
    $summary.Add('# .NET API-aware version plan')
    $summary.Add('')
    $summary.Add("- Baseline tag: ``$(if ($BaselineTag) { $BaselineTag } else { 'none' })``")
    $summary.Add("- Effective API change: **$changeKind**")
    $summary.Add("- Required bump: **$requiredBump**")
    $summary.Add("- Candidate version: **$candidateVersion**")
    $summary.Add('')
    $summary.Add('| Project | Change | Target frameworks | Added API lines | Removed API lines |')
    $summary.Add('| --- | --- | --- | ---: | ---: |')
    foreach ($delta in $deltas) {
        $summary.Add("| ``$($delta.Project)`` | $($delta.Kind) | $($delta.FrameworkChange) | $($delta.Added) | $($delta.Removed) |")
    }
    Add-Content -LiteralPath $SummaryPath -Value $summary -Encoding utf8
}

Write-Host "Resolved $candidateVersion`: $changeKind API change requires $requiredBump from $(if ($BaselineTag) { $BaselineTag } else { 'no baseline tag' })."
