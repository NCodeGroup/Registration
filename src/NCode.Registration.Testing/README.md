<!-- template:package-header -->
# NCode.Registration.Testing

[![CI](https://github.com/NCodeGroup/Registration/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/NCodeGroup/Registration/actions/workflows/ci.yml?query=branch%3Amain) [![Target framework](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FNCodeGroup%2FRegistration%2Fmain%2Fsrc%2FNCode.Registration.Testing%2FNCode.Registration.Testing.csproj&query=%2F%2FTargetFramework%20%7C%20%2F%2FTargetFrameworks&label=target&logo=dotnet&color=512BD4)](https://www.nuget.org/packages/NCode.Registration.Testing#supportedframeworks-body-tab) [![Documentation](https://img.shields.io/badge/docs-registration.ncode.io-512BD4)](https://registration.ncode.io/) [![License](https://img.shields.io/github/license/NCodeGroup/Registration)](https://github.com/NCodeGroup/Registration/blob/main/LICENSE.txt)
<!-- /template:package-header -->

`NCode.Registration.Testing` tests a library's registration made with [NCode.Registration](https://www.nuget.org/packages/NCode.Registration/), in any test framework: it builds a provider that validates every registration as it builds, checks the options as a host does when it starts, and reads the configuration keys that strict binding rejects, so a test asserts on a key's path and reason instead of on an exception's message.

## Installation

```shell
dotnet add package NCode.Registration.Testing
```

A test project references it beside `NCode.Registration`, at the same version. It depends on NCode.Registration, Microsoft.Extensions.DependencyInjection and Microsoft.Extensions.Options, and on no test framework.

## Usage

Its members are extension members in the namespace `NCode.Registration.Testing`:

- `services.BuildValidatedProvider()` builds the provider with `ValidateOnBuild` and `ValidateScopes` set, so a service whose dependency no registration adds fails as the provider builds.
- `provider.ValidateStartup()` binds and validates every option registered with `ValidateOnStart()`, as `AddStrictOptions` registers them, and throws the exception that would stop a host.
- `exception.GetRejectedKeys()` returns a `RejectedKey`, with the key's `Path` and its `Reason`, for each key the exception's message lists, and throws `ArgumentException` when it lists none, so a test never passes on an exception that rejected no key.

[Test a library's registration](https://registration.ncode.io/guides/test-a-library-registration/) shows each one in a test.
