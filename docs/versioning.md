# Package versioning

`Incursa.Types` and `Incursa.Types.Primitives` use synchronized semantic versions. Version `2.0.0` is the first release under this policy.

Earlier public releases used four-part date versions such as `2026.11.29.151`. Those versions are intentionally unlisted after `2.0.0` is verified on nuget.org. Unlisting preserves exact restores but removes the legacy releases from normal package discovery. Because `2.0.0` is numerically lower than the old date versions, existing consumers must explicitly change their package reference to `2.0.0` or a later `2.x` release.

Stable releases are calculated from the committed public API baselines:

- a removed or changed API requires a major version;
- an added API requires a minor version;
- no public API change produces a patch version;
- both packages always receive the same version.

Every stable release is built and tested from source, recorded in an immutable release manifest, published to nuget.org with a short-lived trusted-publishing credential, verified on the public feed, and tagged as `v<version>` only after publication succeeds.

Development builds use `0.0.0-ci.<run>.<attempt>` prerelease versions and do not influence the stable release sequence.
