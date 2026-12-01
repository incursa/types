[CmdletBinding()]
param(
    [string] $PackageDirectory = "artifacts/packages"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$packageRoot = (Resolve-Path -LiteralPath $PackageDirectory).Path
$expectedIds = @(
    "Incursa.Types",
    "Incursa.Types.PhoneNumbers",
    "Incursa.Types.Email.MimeKit",
    "Incursa.Types.Recurrence.Cron"
)
$packages = @(Get-ChildItem -LiteralPath $packageRoot -Filter "*.nupkg" -File |
    Where-Object { $_.Extension -eq ".nupkg" -and $_.Name -notlike "*.symbols.nupkg" })
$actualIds = @($packages | ForEach-Object { $_.BaseName -replace '\.\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$', '' } | Sort-Object)
if (($actualIds -join ",") -ne (($expectedIds | Sort-Object) -join ",")) {
    throw "Expected packages '$($expectedIds -join ', ')'; found '$($actualIds -join ', ')'."
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$requiredTargets = @("lib/net10.0/", "lib/netstandard2.0/")
$expectedDependencies = @{
    "Incursa.Types" = @("Microsoft.Bcl.HashCode", "System.Memory", "System.Text.Json")
    "Incursa.Types.PhoneNumbers" = @("Incursa.Types", "libphonenumber-csharp")
    "Incursa.Types.Email.MimeKit" = @("Incursa.Types", "MimeKit")
    "Incursa.Types.Recurrence.Cron" = @("Incursa.Types", "Cronos")
}

foreach ($package in $packages) {
    $archive = [System.IO.Compression.ZipFile]::OpenRead($package.FullName)
    try {
        $nuspecEntry = $archive.Entries |
            Where-Object { $_.FullName.EndsWith(".nuspec", [StringComparison]::OrdinalIgnoreCase) } |
            Select-Object -First 1
        if ($null -eq $nuspecEntry) { throw "Package '$($package.Name)' has no nuspec." }

        $reader = [System.IO.StreamReader]::new($nuspecEntry.Open())
        try { [xml] $nuspec = $reader.ReadToEnd() }
        finally { $reader.Dispose() }

        $namespace = [System.Xml.XmlNamespaceManager]::new($nuspec.NameTable)
        $namespace.AddNamespace("n", $nuspec.DocumentElement.NamespaceURI)
        $packageId = $nuspec.SelectSingleNode("/n:package/n:metadata/n:id", $namespace).InnerText
        $version = $nuspec.SelectSingleNode("/n:package/n:metadata/n:version", $namespace).InnerText
        if ($packageId -eq "Incursa.Types.Primitives") { throw "The removed Primitives package must not be produced." }

        $assets = @($archive.Entries | ForEach-Object { $_.FullName })
        foreach ($target in $requiredTargets) {
            if (-not ($assets | Where-Object { $_.StartsWith($target, [StringComparison]::Ordinal) -and $_.EndsWith(".dll", [StringComparison]::OrdinalIgnoreCase) })) {
                throw "Package '$packageId' is missing a DLL asset for '$target'."
            }
        }

        $dependencies = @($nuspec.SelectNodes("/n:package/n:metadata/n:dependencies//n:dependency", $namespace) |
            ForEach-Object { $_.GetAttribute("id") } | Sort-Object -Unique)
        $expected = @($expectedDependencies[$packageId] | Sort-Object -Unique)
        foreach ($dependency in $expected) {
            if ($dependencies -notcontains $dependency) {
                throw "Package '$packageId' is missing expected dependency '$dependency'."
            }
        }
        if ($packageId -eq "Incursa.Types" -and
            ($dependencies | Where-Object { $_ -match 'MimeKit|Cronos|libphonenumber|CommunityToolkit|System.Memory.Data' })) {
            throw "The core package has a parsing integration dependency: $($dependencies -join ', ')."
        }

        Write-Host "Qualified $packageId $version assets: net10.0, netstandard2.0; dependencies: $($dependencies -join ', ')."
    }
    finally { $archive.Dispose() }
}
