<!-- template:package-header -->
# NCode.Registration

[![CI](https://github.com/NCodeGroup/Registration/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/NCodeGroup/Registration/actions/workflows/ci.yml?query=branch%3Amain) [![Target framework](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FNCodeGroup%2FRegistration%2Fmain%2Fsrc%2FNCode.Registration%2FNCode.Registration.csproj&query=%2F%2FTargetFramework%20%7C%20%2F%2FTargetFrameworks&label=target&logo=dotnet&color=512BD4)](https://www.nuget.org/packages/NCode.Registration#supportedframeworks-body-tab) [![Documentation](https://img.shields.io/badge/docs-registration.ncode.io-512BD4)](https://registration.ncode.io/) [![License](https://img.shields.io/github/license/NCodeGroup/Registration)](https://github.com/NCodeGroup/Registration/blob/main/LICENSE.txt)
<!-- /template:package-header -->

Dependency injection registration for .NET that proves each library's prerequisites at compile time: every `Add…Library()` returns a marker builder, `IServiceBuilder<TMarker>`, that the libraries it needs extend, so a registration whose prerequisite is missing doesn't compile. `BindStrictly` binds a configuration section so that a key no property takes stops the host instead of being ignored, and `AddStrictOptions` registers options bound that way in one call.

## Installation

```shell
dotnet add package NCode.Registration
```

The package depends on Microsoft.Extensions.DependencyInjection.Abstractions, Microsoft.Extensions.Configuration.Binder, Microsoft.Extensions.Options and Microsoft.Extensions.Logging.Abstractions.

## Example

Each library declares a marker, an empty `readonly struct`, and its `Add…Library()` returns the builder for that marker. A library with no prerequisite extends `IServiceCollection`; a library that needs another extends that library's builder:

<!-- snippet: QuickStart -->
```cs
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NCode.Registration;

public readonly struct ClockLibrary : IRegistrationMarker<ClockLibrary>;

public readonly struct GreetingLibrary : IRegistrationMarker<GreetingLibrary>;

public sealed class GreetingOptions
{
    public string Greeting { get; set; } = "Hello";
}

public static class ClockLibraryRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceBuilder<ClockLibrary> AddClockLibrary()
        {
            services.TryAddSingleton(TimeProvider.System);
            return services.NewBuilder<ClockLibrary>();
        }
    }
}

public static class GreetingLibraryRegistration
{
    extension(IServiceBuilder<ClockLibrary> builder)
    {
        public IServiceBuilder<GreetingLibrary> AddGreetingLibrary(IConfigurationSection section)
        {
            builder.ServiceCollection.AddStrictOptions<GreetingOptions>(section);
            return builder.NewBuilder<GreetingLibrary>();
        }
    }
}
```
<!-- endSnippet -->

A host registers the libraries in order, and `services.AddGreetingLibrary(…)` without `AddClockLibrary()` before it doesn't compile:

<!-- snippet: QuickStartHost -->
```cs
services.AddClockLibrary().AddGreetingLibrary(configuration.GetSection("Greeting"));
```
<!-- endSnippet -->

Registering a library's marker twice throws `InvalidOperationException`, and a `Greeting` section with a key such as `Greting` that `GreetingOptions` has no property for stops the host as it starts.

## Trimming and native AOT

The package is trimmable and native AOT compatible. Only `BindStrictly` and both `AddStrictOptions` overloads need the reflection-based configuration binder, so only they carry `RequiresUnreferencedCode` and `RequiresDynamicCode`, and a trimmed or AOT app sees a warning only at its own calls to them; every other member is trim and AOT safe, as [Bind configuration strictly](https://registration.ncode.io/guides/bind-configuration-strictly/#trimming-and-native-aot) shows.

## Documentation

The documentation site, [registration.ncode.io](https://registration.ncode.io/), helps you [choose an API](https://registration.ncode.io/start/choose-an-api/) between the calls that look alike, and has a guide for each situation:

- [Write a library's registration](https://registration.ncode.io/guides/write-a-library-registration/)
- [Require another library](https://registration.ncode.io/guides/require-another-library/)
- [Bind configuration strictly](https://registration.ncode.io/guides/bind-configuration-strictly/)
- [Register strictly bound options](https://registration.ncode.io/guides/register-strict-options/)
- [Test a library's registration](https://registration.ncode.io/guides/test-a-library-registration/)

The [repository's readme](https://github.com/NCodeGroup/Registration#usage) shows how to require a second library, share one marker among several registrations, register several implementations or instances of one service, bind configuration strictly, register strictly bound options and ask which libraries are registered.

## Versioning

The versions follow Semantic Versioning from 1.0.0: a minor or patch release never breaks code built against an earlier 1.x release, nor refuses a configuration section that one binds, and a removal is marked `[Obsolete]` in a minor release before a major release deletes it. The [compatibility rules](https://github.com/NCodeGroup/Registration/blob/main/docs/api-compatibility.md) say which parts of the API count.
