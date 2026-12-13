# 1014. The package is AOT compatible, and only its strict binding members require unreferenced and dynamic code

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group

## Context

`IsAotCompatible` set to `true` defaults `IsTrimmable`, `EnableTrimAnalyzer`, `EnableSingleFileAnalyzer` and
`EnableAotAnalyzer` to `true`, and publishing with native AOT needs a platform C/C++ toolchain, such as Visual
Studio's C++ workload or clang (Microsoft Learn,
[Native AOT deployment overview](https://learn.microsoft.com/dotnet/core/deploying/native-aot/), read 2026-12-13). A
warning fails the build
([project-template ADR-0100](project-template/0100-warnings-are-errors-in-every-project.md)). The package sets neither
`IsAotCompatible` nor `IsTrimmable`. Every `ConfigurationBinder.Bind` overload carries `RequiresUnreferencedCode` and
`RequiresDynamicCode` (the assembly of the version `Directory.Packages.props` pins, read 2026-12-13), and the
configuration binding source generator binds only in the project that calls the binder
([NCodeGroup/Jose ADR-1626](https://github.com/NCodeGroup/Jose/blob/v0.23.0/docs/decisions/1626-the-aspnet-core-package-is-trim-and-aot-compatible-and-its-options-are-set-in-code-and-validated-without-reflection.md),
citing Microsoft Learn). NCode.Jwt.AspNetCore and NCode.Jose.DPoP.Http reference this package and set
`IsAotCompatible`, fixing every finding in code (local clone of NCodeGroup/Jose at `7fdddcf`, read 2026-12-13).

## Decision

**`NCode.Registration` sets `IsAotCompatible` to `true`; `BindStrictly` and `AddStrictOptions` carry
`RequiresUnreferencedCode` and `RequiresDynamicCode`, and every other member is trim and AOT safe, with no
suppression.**

1. `src/NCode.Registration/NCode.Registration.csproj` sets `IsAotCompatible` to `true`, and the package's code
   carries no `UnconditionalSuppressMessage` and no `NoWarn` for a trim, single-file or AOT warning.
2. `BindStrictly` and both `AddStrictOptions` overloads carry `[RequiresUnreferencedCode]` with the message
   `Strict binding uses the reflection-based configuration binder, so members of the bound type can be trimmed away.`
   and `[RequiresDynamicCode]` with the message
   `Strict binding uses the reflection-based configuration binder, which can need code generated at run time.`
3. The builders, the marker registration, the `TryAddEnumerable…` helpers, the queries, `AddOptionsValidator` and
   `ThrowOnUnknownChildren` carry neither.
4. The proof publishes a console app that runs the README quick start's registration, with `PublishTrimmed`,
   self-contained for the runtime identifier of the machine that runs it, and runs it, and the app exits 0. It
   doesn't publish with `PublishAot`, which needs the platform toolchain on every runner and machine; the AOT analyzer
   checks the package's code at every build.
5. An app that publishes with AOT binds its options through the configuration binding source generator in its own
   code and registers them with `AddOptions`, or takes the warnings that strict binding raises.

## Options considered

- **No declaration.** Rejected: a trimmed app gets no warning at the call that can break, and a package that
  references this one can't tell which members are safe.
- **A generic `BindStrictly<T>` with `DynamicallyAccessedMembers`.** Rejected: the binder still requires dynamic code,
  so the member would carry `RequiresDynamicCode` or a suppression anyway.
- **Strict binding without reflection.** Rejected: finding a key that no property takes needs the bound type's members
  at run time, and the source generator gives them only to the project that calls the binder.
- `IsAotCompatible`, with strict binding annotated (chosen).

## Consequences

- A trimmed or AOT app sees IL2026 and IL3050 at its own calls to `BindStrictly` and `AddStrictOptions`, and none for
  the rest of the package.
- Smell: a suppression of a trim or AOT warning in the package, or a member without reflection that carries
  `RequiresUnreferencedCode`.

## References

- `src/NCode.Registration/NCode.Registration.csproj`, `src/NCode.Registration/StrictConfigurationBindingExtensions.cs`.
- [ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md),
  [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md).
- [Project-template ADR-0100](project-template/0100-warnings-are-errors-in-every-project.md).
- [#36](https://github.com/NCodeGroup/Registration/issues/36),
  [#43](https://github.com/NCodeGroup/Registration/issues/43).
