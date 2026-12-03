# Package versioning

`Incursa.Types` uses semantic versions. The optional parsing packages
(`Incursa.Types.PhoneNumbers`, `Incursa.Types.Email.MimeKit`, and
`Incursa.Types.Recurrence.Cron`) are versioned independently. Version `2.0.0`
was the first release under this policy for the former synchronized package
pair.

Earlier public releases used four-part date versions such as `2026.11.29.151`. Those versions are intentionally unlisted after `2.0.0` is verified on nuget.org. Unlisting preserves exact restores but removes the legacy releases from normal package discovery. Because `2.0.0` is numerically lower than the old date versions, existing consumers must explicitly change their package reference to `2.0.0` or a later `2.x` release.

Stable releases are calculated from the committed public API baselines:

- a removed or changed API requires a major version;
- an added API requires a minor version;
- no public API change produces a patch version;
- packages in the same release may advance independently when their public APIs
  change at different rates.

Every pull request and push to `main` builds, tests, and packs the repository but
does not publish packages. A stable release requires an explicit manual run of
the `Build and publish public packages` workflow from `main` with a requested
semantic version. The workflow verifies that the requested version satisfies
the calculated API bump, records the packages in an immutable release manifest,
publishes them to nuget.org with a short-lived trusted-publishing credential,
verifies them on the public feed, and tags the source as `v<version>` only after
publication succeeds.

Development builds use `0.0.0-ci.<run>.<attempt>` prerelease versions and do not influence the stable release sequence.
