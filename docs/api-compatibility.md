# Public API compatibility

After its first stable release, the public API of a published package evolves additively. The rules are in
[ADR-0131](decisions/project-template/0131-public-api-is-tracked-and-evolves-compatibly.md),
[ADR-0136](decisions/project-template/0136-packages-follow-semantic-versioning-and-the-assembly-version-moves-only-with-the-major.md),
[ADR-0147](decisions/project-template/0147-packages-are-validated-against-the-last-published-package.md),
and [ADR-0150](decisions/project-template/0150-a-workflow-raises-the-package-validation-baseline-after-each-release.md):

- Add a new overload instead of changing a signature.
- Take required inputs as constructor parameters and optional ones as `init` properties.
- Deprecate with `[Obsolete]`, then remove in the next major version.
- Nullability is part of the signature: changing `string` to `string?` or back is a change to the API.

## What checks it

1. The PublicAPI analyzer, on every build: `RS0016` for a public symbol that is not listed and `RS0017` for a listed symbol that is gone, against `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`.
2. Package validation (`CP` diagnostics), on every `dotnet pack`: the full `./build/dod.ps1`, CI and `publish.yml`, but not `./build/dod.ps1 -Fast`. It compares each target framework with the others and, once the project sets a baseline, the package with the last published one. It runs again only when one of its inputs, such as the project's MSBuild files, `Directory.Build.props` included, the build output and the files the package holds, is newer than its marker file, `obj/<configuration>/<target framework>/Microsoft.NET.ApiCompat.ValidatePackage.semaphore` in the project's folder, so a repeat pack of unchanged code, also into a fresh output folder, passes without comparing anything. To force the comparison, delete that file, such as `src/NCode.Registration/obj/Release/<target framework>/Microsoft.NET.ApiCompat.ValidatePackage.semaphore` after the `--configuration Release` pack of `./build/dod.ps1`, or change an input.
3. `./build/Assert-ApiMap.ps1`, in `./build/gate.ps1`: every line of the `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` of `src/NCode.Registration/` and `src/NCode.Registration.Testing/` is in exactly one entry of the documentation site's API map, `docs/site/_components/data/api-map.json`, so a public member has its entry from the change that adds it ([ADR-1007](decisions/1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md)).
4. The trimming proof, `./build/Invoke-TrimmingProof.ps1`, in `./build/gate.ps1` but not `./build/gate.ps1 -Fast`: it publishes `tests/NCode.Registration.TrimmedApp`, which runs the README quick start's registration, trimmed, and runs it ([ADR-1014](decisions/1014-the-package-is-aot-compatible-and-only-its-strict-binding-members-require-unreferenced-and-dynamic-code.md)).
5. The package dependency check, `./build/Assert-PackageDependencies.ps1`, in `./build/gate.ps1` but not `./build/gate.ps1 -Fast`: each package the pack writes lists exactly the dependencies `build/PackageDependencies.json` gives it, so a dependency no decision record names fails the gate with its id ([ADR-1028](decisions/1028-the-gate-fails-when-a-package-lists-a-dependency-that-build-packagedependencies-json-doesnt-give-it.md)).
6. The analyzer release check, `./build/Update-AnalyzerReleases.ps1 -Check`, in `./build/gate.ps1`, `-Fast` included, after its offline test, `./build/Test-UpdateAnalyzerReleases.ps1`: each rule of `NCode.Registration.Analyzers` that a release tag shipped is listed under that release's `## Release <version>` heading in `AnalyzerReleases.Shipped.md`, and `AnalyzerReleases.Unshipped.md` lists only rules no tag shipped ([ADR-1030](decisions/1030-each-analyzer-rule-is-listed-under-the-release-that-shipped-it-and-the-gate-checks-it-against-the-tag.md)).

## NCode.Registration's API

The package's first stable release is v1.0.0, whose public API is the one ADR-1009 to ADR-1014 decide, frozen once NCode.Jose, NCode.Secrets and NCode.Identity build against its release candidate ([ADR-1015](decisions/1015-v1-0-0-freezes-the-api-these-records-decide-once-jose-secrets-and-identity-build-against-its-candidate.md), [#45](https://github.com/NCodeGroup/Registration/issues/45)). From v1.0.0 the rules above bind ([ADR-1024](decisions/1024-v1-0-0-is-the-first-stable-release-and-every-compatibility-rule-binds-from-its-tag.md)), and these parts of the API count as much as its signatures:

- The default body of `IServiceBuilder.NewBuilder<TNewMarker>()`, which a builder that implements only `ServiceCollection` relies on, and `ServiceBuilder<TMarker>` being a class that isn't sealed, which a composition root's builder derives from, with members that aren't virtual ([ADR-1011](decisions/1011-servicebuilder-is-unsealed-and-iservicebuilder-newbuilder-has-a-default-implementation.md)).
- The `RequiresUnreferencedCode` and `RequiresDynamicCode` attributes on `BindStrictly` and both `AddStrictOptions` overloads, and their absence from every other member, which a trimmed or AOT app's warnings follow ([ADR-1014](decisions/1014-the-package-is-aot-compatible-and-only-its-strict-binding-members-require-unreferenced-and-dynamic-code.md)).
- Strict binding's behavior, which is validation and security behavior: a 1.x release never refuses a section that an earlier 1.x release binds with `BindStrictly`, `ThrowOnUnknownChildren` or `AddStrictOptions`, and keeps `InvalidOperationException` as the type of the exception that `BindStrictly` and `ThrowOnUnknownChildren` throw for a key they refuse, the first line of its message and its lines, each `- '<full key path>': <reason>` for `BindStrictly` and `- '<full key path>'` for `ThrowOnUnknownChildren` ([ADR-1013](decisions/1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md)), that it holds no configuration value ([ADR-1017](decisions/1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md)), and the event ID 1001 and category `NCode.Registration.StrictOptions` of the Error log of a reload that doesn't bind. An exception that the caller's own code throws, such as a setter's, propagates as the binder raises it, and these rules leave it out ([ADR-1013](decisions/1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md) decision 4, [ADR-1017](decisions/1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md) decision 4). A minor release may reword a reason, and its changelog entry says so ([ADR-1024](decisions/1024-v1-0-0-is-the-first-stable-release-and-every-compatibility-rule-binds-from-its-tag.md)).

## NCode.Registration.Testing's API

`NCode.Registration.Testing` ships with each release at `NCode.Registration`'s version, and its public API, the members [ADR-1027](decisions/1027-ncode-registration-testing-holds-a-validated-provider-a-startup-check-and-a-reader-of-rejected-keys-for-any-test-framework.md) names, follows the rules above from the first release that ships it. `GetRejectedKeys()` reads the lines `- '<full key path>': <reason>` and `- '<full key path>'` that every 1.x release keeps, so a major release that changes them changes the reader in the same release. Its project takes the `PackageValidationBaselineVersion` that `Directory.Build.props` gives every packable project, so package validation compares its pack with its own published package of that version, as it does `NCode.Registration`'s: nuget.org lists it from 1.1.0, the first release that ships it ([#99](https://github.com/NCodeGroup/Registration/issues/99)). The API map lists its members beside `NCode.Registration`'s, and [Test a library's registration](https://registration.ncode.io/guides/test-a-library-registration/) shows each in use.

## NCode.Registration.Analyzers's rules

`NCode.Registration.Analyzers` ships with each release at `NCode.Registration`'s version and has no public API: its analyzers and their descriptors are internal, so its `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` list nothing and the API map has no entry for it. What a project's build depends on is its rules: a rule is added only in a minor or major release, whose changelog entry names it, since a project that treats warnings as errors fails on a warning it didn't have, and a rule's ID is never changed or reused ([ADR-1026](decisions/1026-ncode-registration-analyzers-reports-the-registration-smells-a-compiler-can-see-and-ships-with-each-release.md)). `AnalyzerReleases.Shipped.md` and `AnalyzerReleases.Unshipped.md` list the rules, and the build fails on a rule they don't list. `AnalyzerReleases.Unshipped.md` lists the rules the next release adds, removes or changes, and [`AnalyzerReleases.Shipped.md`](../src/NCode.Registration.Analyzers/AnalyzerReleases.Shipped.md) lists each released rule under the `## Release <version>` heading of the release that shipped it, which the release change writes and the gate checks against the release tags, so read there which release shipped a rule ([ADR-1030](decisions/1030-each-analyzer-rule-is-listed-under-the-release-that-shipped-it-and-the-gate-checks-it-against-the-tag.md)). Its project takes the `PackageValidationBaselineVersion` that `Directory.Build.props` gives every packable project, as `NCode.Registration.Testing`'s does, so package validation compares its pack with its own published package of that version: nuget.org lists it from 1.2.0, the first release that ships it ([#112](https://github.com/NCodeGroup/Registration/issues/112)). Its published package and its pack both hold the analyzer under `analyzers/dotnet/cs` and no `lib` or `ref` folder, so the comparison has no assembly to check: its rules, above, are what each 1.x release keeps compatible.

## Changing the public API

Run `./build/Update-PublicApi.ps1` and review the `PublicAPI.Unshipped.txt` diff. A removal is a `*REMOVED*` line, allowed only in a new major version. Raise `version` in `version.json`: the next minor for an addition, the next major for a break.

## Releasing and the baseline

The release change sets `version.json`, and from 1.0.0 on it also runs `./build/Update-PublicApi.ps1 -Release`, which moves the `PublicAPI.Unshipped.txt` entries into `PublicAPI.Shipped.txt`: before 1.0, the whole surface may stay in `PublicAPI.Unshipped.txt`, and the 1.0.0 release moves it. When `src/NCode.Registration.Analyzers/AnalyzerReleases.Unshipped.md` lists a rule, the release change also runs `./build/Update-AnalyzerReleases.ps1 -Release <version>`, which moves those rules under `## Release <version>` in `AnalyzerReleases.Shipped.md` ([ADR-1030](decisions/1030-each-analyzer-rule-is-listed-under-the-release-that-shipped-it-and-the-gate-checks-it-against-the-tag.md)). The project sets `<PackageValidationBaselineVersion>` once, to the last version on nuget.org, in `Directory.Build.props` after the import or in the packable project's `.csproj`; `.\.template\Update-Project.ps1` and the template's `Adopt-Project.ps1` name that version. From then on `./build/Update-Baseline.ps1 -Version <version>` raises it once nuget.org lists a release, and on GitHub `.github/workflows/raise-baseline.yml` runs it after each release, pushes its branch and opens an issue whose link opens the pull request to merge. A baseline one release behind still compares against a real release and only misses the breaks since then, so a late raise is safe too. A pre-release project, whose `AGENTS.md` Landing section says `pre-release: untracked` and that has no version tag of 1.0.0 or later, sets no baseline before its first stable release reaches nuget.org, and the scripts name none until then ([ADR-0157](decisions/project-template/0157-a-pre-release-library-sets-no-package-validation-baseline.md)). NCode.Registration's baseline is set in `Directory.Build.props`, first to 1.0.0 once nuget.org listed it ([#82](https://github.com/NCodeGroup/Registration/issues/82)), and `.github/workflows/raise-baseline.yml` raises it after each later release ([ADR-1024](decisions/1024-v1-0-0-is-the-first-stable-release-and-every-compatibility-rule-binds-from-its-tag.md)).

## An intended break

`dotnet pack <project> -p:ApiCompatGenerateSuppressionFile=true` writes `CompatibilitySuppressions.xml`. Review it like the API diff. When `./build/Update-Baseline.ps1` raises the baseline to the first release of the new major version, it removes the baseline suppressions, the entries with `<IsBaselineSuppression>true</IsBaselineSuppression>` and the `PKV006` and `PKV007` entries for a dropped target framework, which then match nothing and which package validation rejects as unnecessary. It keeps any suppression between the package's own target frameworks and deletes the file when nothing is left. Remove them the same way when you raise the baseline by hand. `./build/Update-Baseline.ps1 -RegenerateSuppressions` then packs each such project once with `ApiCompatGenerateSuppressionFile=true`, so the suppressions the default branch's changes since that release need are written again and the raise still packs; `.github/workflows/raise-baseline.yml` passes it.

## Known limit

The pack may print "Could not resolve reference '<assembly>.dll'" for a transitive dependency. It doesn't fail the pack.

Package validation gives each target framework's compile references to ApiCompat, never the runtime-only assemblies. A dependency package that ships a placeholder (`lib/<tfm>/_._`) as its compile asset and its real assembly only at run time, such as `Microsoft.VisualStudio.Threading.Only`, which `Nerdbank.Streams` brings in, is therefore unresolved, once per target framework. Your own code compiled without that assembly, so none of its types can be in your public API (using one is CS0012), and the warning hides no change to your API. Nothing needs fixing.

To silence it anyway, add this to `Directory.Build.props` after the import, with the assembly's path as the package's `lib` file under `$(NuGetPackageRoot)`. The package version in the path is the one this example's restore resolved, and `netN.0` stands for the target framework; use the ones your own restore resolved, which `obj/project.assets.json` lists, or the target has no effect and the warning stays. The target hooks the SDK's private `_GetReferencePathFromInnerProjects` target, so check it after an SDK update:

```xml
<Target Name="ResolveRuntimeOnlyReferences" BeforeTargets="RunPackageValidation" DependsOnTargets="_GetReferencePathFromInnerProjects">
  <PropertyGroup>
    <_RuntimeOnlyReference>$(NuGetPackageRoot)microsoft.visualstudio.threading.only/17.13.61/lib/netN.0/Microsoft.VisualStudio.Threading.dll</_RuntimeOnlyReference>
  </PropertyGroup>
  <ItemGroup>
    <PackageValidationReferencePath Update="@(PackageValidationReferencePath)" ReferencePath="%(PackageValidationReferencePath.ReferencePath),$(_RuntimeOnlyReference)" />
  </ItemGroup>
</Target>
```

## The package's dependency floor

The package depends on the `Microsoft.Extensions.*` packages at the patch release `Directory.Packages.props` pins, a patch of the target framework's release band that the tests ran against. A consumer that pins an older patch of that band fails to restore with NU1605, a package downgrade that NuGet reports as an error by default, until it raises its pin to that patch; a consumer that pins nothing restores the floor. Dependabot proposes each newer patch of the band, and merging its pull request moves the floor.

## Hand-editing PublicAPI files

Prefer the IDE's code fix. The cases that are not obvious:

- Interface variance is not written: list `IFoo<TJob>`, never `IFoo<in TJob>`, or both `RS0016` and `RS0017` fire.
- A non-positional `record class` lists the type and each `.Prop.get` and `.Prop.init`, but no `Type.Type() -> void` constructor line (`RS0017` if present).
- A non-positional `readonly record struct` does list `Type.Type() -> void` plus its properties.
- Compiler-synthesized record members (`Equals`, `GetHashCode`, `ToString`, `Deconstruct`, `PrintMembers`, `with`, operators) are never listed.
- An `extension(Receiver)` block needs the class and the block marker `Ns.Class.extension(Receiver!)`, then two lines for each member: the member line, such as `Ns.Class.extension(Receiver!).Member<T>() -> ReturnType!`, and its static form, such as `static Ns.Class.Member<T>(this Receiver! receiver) -> ReturnType!`. `./build/Update-PublicApi.ps1` writes both.

The fastest path: write the best guess, build, and let `RS0016` and `RS0017` dictate the text.
