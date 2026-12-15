<!-- template:package-header -->
# NCode.Registration.Analyzers

[![CI](https://github.com/NCodeGroup/Registration/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/NCodeGroup/Registration/actions/workflows/ci.yml?query=branch%3Amain) [![Target framework](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FNCodeGroup%2FRegistration%2Fmain%2Fsrc%2FNCode.Registration.Analyzers%2FNCode.Registration.Analyzers.csproj&query=%2F%2FTargetFramework%20%7C%20%2F%2FTargetFrameworks&label=target&logo=dotnet&color=512BD4)](https://www.nuget.org/packages/NCode.Registration.Analyzers#supportedframeworks-body-tab) [![Documentation](https://img.shields.io/badge/docs-registration.ncode.io-512BD4)](https://registration.ncode.io/) [![License](https://img.shields.io/github/license/NCodeGroup/Registration)](https://github.com/NCodeGroup/Registration/blob/main/LICENSE.txt)
<!-- /template:package-header -->

`NCode.Registration.Analyzers` reports, as build warnings, the registration smells a compiler can see in a C# project that references [NCode.Registration](https://www.nuget.org/packages/NCode.Registration/), each with what to write instead.

## Installation

```shell
dotnet add package NCode.Registration.Analyzers
```

A library or host references it beside `NCode.Registration`, at the same version. It is a development dependency, so `dotnet add package` gives its reference `PrivateAssets="all"` and a package built from the project doesn't depend on it, and it depends on no package itself. It reports only in a project that references `NCode.Registration`.

## Rules

| ID | Reports | Write instead |
| --- | --- | --- |
| NCR0001 | A call to a `Bind` overload of `ConfigurationBinder` | `BindStrictly` |
| NCR0002 | `OptionsBuilder<TOptions>.Configure` with a delegate that calls `BindStrictly` | `AddStrictOptions<TOptions>(section)`, which also calls `ValidateOnStart()` |
| NCR0003 | `TryAddEnumerable` of a descriptor that `ServiceDescriptor.Singleton`, `Scoped`, `Transient` or a keyed form of one makes from a service type and an implementation type | `TryAddEnumerableSingleton<TService, TImplementation>()` or the call of its lifetime and key |
| NCR0004 | `TryAddEnumerable` of a descriptor that `ServiceDescriptor.Singleton<TService>` makes from an instance | `TryAddEnumerableInstance<TService>(instance)` |
| NCR0005 | A `TryAddEnumerable…<TService, TImplementation>` call whose two type arguments are one type, which throws `ArgumentException` | The service the callers resolve as `TService` |
| NCR0006 | `IsRegistered<TMarker>()` or `GetBuilder<TMarker>()` on an `IServiceCollection`, in a method that returns an `IServiceBuilder<T>` | Extend `IServiceBuilder<TMarker>` |
| NCR0007 | `NewBuilder<TMarker>()` on a builder whose own marker is `TMarker`, which throws `InvalidOperationException` | `return builder;` |
| NCR0008 | `AddRegistrationMarker<TMarker>()` in a constructor or member initializer of a class derived from `ServiceBuilder<TMarker>`, which throws `InvalidOperationException` | Nothing: the base constructor registers the marker |
| NCR0009 | A parameter whose type implements `IRegistrationMarker<T>` | A parameter of type `IServiceBuilder<T>` |
| NCR0010 | `UnconditionalSuppressMessage` for `IL2026` or `IL3050` on a member that calls `BindStrictly` or `AddStrictOptions` | Keep the warning |

Each rule is a warning, and a project lowers one in `.editorconfig`, such as `dotnet_diagnostic.NCR0001.severity = suggestion`. [Analyzers](https://registration.ncode.io/reference/analyzers/) says what each rule reports, what to write instead and the decision behind it.
