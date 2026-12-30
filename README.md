<!-- template:readme-header -->
<p align="center">
  <img src="NCodeGroup.png" alt="NCode Group" width="96" height="96">
</p>

<h1 align="center">NCode.Registration</h1>

<p align="center">
  Dependency injection registration for .NET that proves each library's prerequisites at compile time: every AddLibrary() returns a marker builder that the libraries it needs extend, plus strict configuration binding.
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/NCode.Registration/"><img alt="NuGet version" src="https://img.shields.io/nuget/v/NCode.Registration?logo=nuget"></a>
  <a href="https://www.nuget.org/packages/NCode.Registration/"><img alt="NuGet downloads" src="https://img.shields.io/nuget/dt/NCode.Registration?logo=nuget"></a>
  <a href="https://github.com/NCodeGroup/Registration/actions/workflows/ci.yml?query=branch%3Amain"><img alt="CI" src="https://github.com/NCodeGroup/Registration/actions/workflows/ci.yml/badge.svg?branch=main"></a>
  <a href="https://www.nuget.org/packages/NCode.Registration#supportedframeworks-body-tab"><img alt="Target framework" src="https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FNCodeGroup%2FRegistration%2Fmain%2Fsrc%2FNCode.Registration%2FNCode.Registration.csproj&query=%2F%2FTargetFramework%20%7C%20%2F%2FTargetFrameworks&label=target&logo=dotnet&color=512BD4"></a>
  <a href="https://registration.ncode.io/"><img alt="Documentation" src="https://img.shields.io/badge/docs-registration.ncode.io-512BD4"></a>
  <a href="LICENSE.txt"><img alt="License" src="https://img.shields.io/github/license/NCodeGroup/Registration"></a>
  <a href="https://scorecard.dev/viewer/?uri=github.com/NCodeGroup/Registration"><img alt="OpenSSF Scorecard" src="https://api.scorecard.dev/projects/github.com/NCodeGroup/Registration/badge"></a>
</p>
<!-- /template:readme-header -->

Outside issues and pull requests are welcome: [CONTRIBUTING.md](CONTRIBUTING.md) says how to propose a change.

## Installation

Add the package to a project:

```shell
dotnet add package NCode.Registration
```

## Quick start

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

## Usage

The [documentation site](https://registration.ncode.io/) has a guide for each situation, and [Choose an API](https://registration.ncode.io/start/choose-an-api/) picks between the calls below that look alike.

### Requiring a second library

A registration that needs a second library takes that library's builder as a parameter, so the call compiles only once both libraries are registered. The parameter is a compile-time witness only; a marker value is never the witness, since anyone can write `default`.

### Sharing one marker

Several registrations of one capability, such as each named store, share one marker through `GetOrAddBuilder<TMarker>()`: the first call registers the marker, and every later call returns a builder over the same collection. `NewBuilder<TMarker>()` and `new ServiceBuilder<TMarker>(…)` throw `InvalidOperationException` when the marker is already registered, and `IsRegistered<TMarker>()` says whether it is.

### Asking which libraries are registered

A host or a composition root can ask at run time which libraries are registered. `services.GetBuilder<TMarker>()` gives back the builder of a library registered elsewhere without registering its marker again, and throws `InvalidOperationException` naming the marker when it isn't registered. `services.GetRegistrationMarkers()` lists the marker types an `IServiceCollection` registers, in the order they were registered, for diagnostics, and `provider.IsRegistered<TMarker>()` says whether an `IServiceProvider` resolves a library's marker:

<!-- snippet: RegisteredLibraries -->
```cs
services.GetBuilder<ClockLibrary>().AddGreetingLibrary(section);

var markers = services.GetRegistrationMarkers(); // ClockLibrary, GreetingLibrary
await using var provider = services.BuildServiceProvider();
var hasGreeting = provider.IsRegistered<GreetingLibrary>(); // true
```
<!-- endSnippet -->

A library's own `Add…Library()` still takes its prerequisite's builder, so a missing prerequisite fails to compile rather than when the host runs.

### Registering several implementations of one service

`TryAddEnumerableSingleton<TService, TImplementation>()`, `TryAddEnumerableScoped<TService, TImplementation>()` and `TryAddEnumerableTransient<TService, TImplementation>()` register one more implementation of a service in one line, with its lifetime in the method's name, and return the collection. Each passes `TryAddEnumerable` the `ServiceDescriptor` of its lifetime, so a repeated call registers once and another implementation of the same service registers beside it:

<!-- snippet: SeveralImplementations -->
```cs
services
    .TryAddEnumerableSingleton<IGreeter, PlainGreeter>()
    .TryAddEnumerableSingleton<IGreeter, LoudGreeter>()
    .TryAddEnumerableSingleton<IGreeter, PlainGreeter>(); // already registered
```
<!-- endSnippet -->

`TryAddEnumerableKeyedSingleton<TService, TImplementation>(serviceKey)`, `TryAddEnumerableKeyedScoped<TService, TImplementation>(serviceKey)` and `TryAddEnumerableKeyedTransient<TService, TImplementation>(serviceKey)` do the same under a key, and a `null` key registers unkeyed.

`TryAddEnumerableInstance<TService>(instance)` registers an instance as one of several singletons of `TService` and skips an instance already registered, where `TryAddEnumerable` keeps only one registration per implementation type. `TryAddEnumerableInstances<TService>(instances)` registers each instance of a sequence that way, in order, and throws `ArgumentException` before it registers any when an element is `null`.

### Binding configuration strictly

`section.BindStrictly(instance)` binds an `IConfigurationSection` onto an object once every key of the section, at any depth and in every list, array, set and dictionary, matches the object's type. Otherwise it throws one `InvalidOperationException` that lists each key that doesn't by its full path, such as `Greeting:Items:0:Bad`, with the reason, such as `no property of GreetingOptions takes this key`, and never its value. The exception has no inner exception, so it is safe to log whole; an exception that your own getter, setter, constructor or a dictionary's `TryGetValue` throws propagates as the binder raises it, and an absent section binds nothing. Register options with `AddStrictOptions`, as the quick start does, so the error stops the host as it starts. The [Bind strictly](https://registration.ncode.io/guides/bind-configuration-strictly/#what-each-reason-means) guide lists every reason.

### Registering strictly bound options

`AddStrictOptions<TOptions>(section)`, or `(name, section)` for named options, binds options with `BindStrictly`, calls `ValidateOnStart()`, and lets a reload reach `IOptionsMonitor<TOptions>` only once the options bind and validate; one that doesn't is logged at Error, and the options keep their previous values. `AddOptionsValidator<TOptions, TValidator>()` registers a validator once, and `section.ThrowOnUnknownChildren(allowedKeys)` throws when a section that several options types read has a child that isn't one of the keys:

<!-- snippet: StrictOptions -->
```cs
var appSection = configuration.GetSection("App");
appSection.ThrowOnUnknownChildren(["Greeting", "Clock"]);

var greetingSection = appSection.GetSection("Greeting");
services.AddStrictOptions<GreetingOptions>(greetingSection);
services.AddOptionsValidator<GreetingOptions, GreetingOptionsValidator>();
```
<!-- endSnippet -->

### Testing a library registration

The `NCode.Registration.Testing` package, which a test project references beside `NCode.Registration`, tests a library's registration in any test framework: `services.BuildValidatedProvider()` builds the provider with `ValidateOnBuild` and `ValidateScopes`, `provider.ValidateStartup()` binds and validates every option registered with `ValidateOnStart()`, as a host does when it starts, and `exception.GetRejectedKeys()` reads the keys strict binding rejects, each with its path and reason. A test stands in for a prerequisite with `new ServiceBuilder<TMarker>(services)`, which registers the prerequisite's marker and returns its builder without any of its services. The [Test a registration](https://registration.ncode.io/guides/test-a-library-registration/) guide shows each.

### Reporting registration smells as you build

The `NCode.Registration.Analyzers` package, which a library or host references beside `NCode.Registration` as a development dependency, reports the registration smells a compiler can see as build warnings, each with what to write instead: NCR0001 reports a call to a `Bind` overload of `ConfigurationBinder`, where `BindStrictly` fails on a key that no property takes. The [Analyzers](https://registration.ncode.io/reference/analyzers/) page lists each rule ([ADR-1026](docs/decisions/1026-ncode-registration-analyzers-reports-the-registration-smells-a-compiler-can-see-and-ships-with-each-release.md)).

### Trimming and native AOT

The package is trimmable and native AOT compatible. `BindStrictly` and both `AddStrictOptions` overloads use the reflection-based configuration binder, so they carry `RequiresUnreferencedCode` and `RequiresDynamicCode`, and every other member is trim and AOT safe ([ADR-1014](docs/decisions/1014-the-package-is-aot-compatible-and-only-its-strict-binding-members-require-unreferenced-and-dynamic-code.md)).

## Development

The quickest way to start is the dev container: open the repository in a GitHub Codespace, or in VS Code with the Dev Containers extension, and [.devcontainer/devcontainer.json](.devcontainer/devcontainer.json) installs PowerShell 7 and the project's tools and packages, so the commands below run as they are. [CONTRIBUTING.md](CONTRIBUTING.md) says what to install without it.

Run from the repository root in PowerShell 7.6 or later:

| Task | Command |
|---|---|
| Build | `dotnet build` |
| Test | `dotnet test` |

## AI-Assisted Workflow

This repository is set up for plan-then-execute coding: Claude Opus plans each change into `PLAN.md`, a cheaper model executes it one verified step at a time, and any step that needs a decision goes back to Opus. [AGENTS.md](AGENTS.md) is the index of the instructions every agent follows.

Work in Claude Code or GitHub Copilot, and switch whenever you like: both have the same commands, and `PLAN.md` is the only state they share, so one can plan and the other execute. Each bills its own subscription.

| Tool | Plan | Execute | Re-plan one step | Review | Land, then finish |
|---|---|---|---|---|---|
| Claude Code | `/plan-feature <what to build>` (or `/plan-bugfix`, `/plan-refactor`, `/plan-tests`, …), or `/plan-issue #42` for an issue, then review `PLAN.md` | `/orchestrate-plan` | `/replan-step N` | `/review-plan-diff` | `/ship-plan`, then `/finish-plan` |
| Copilot Chat in VS Code | The Copilot Planner agent on Opus, or `/plan-feature` or `/plan-issue #42` | Run all steps with subagents, or Execute next step | Re-plan with the planner | Review the work | `/ship-plan`, then `/finish-plan` |
| Copilot CLI | `copilot --model claude-opus-5.5`, then `/plan-feature` or `/plan-issue #42` | `/model claude-sonnet-5.5`, then `/orchestrate-plan` | `/replan-step N` | `/review-plan-diff` | `/ship-plan`, then `/finish-plan` |

In Claude Code, plan in Accept edits mode and execute in Auto. For the rare plan that needs the deepest thinking,
`/plan-fable <request>` plans on Fable, and `/orchestrate-plan` executes it as it does any plan; `/replan-fable N`
re-plans a step on Fable once Opus re-planned it twice without success.

Each plan gets its own git worktree under `.claude/worktrees/`, in every tool, so several sessions can work on different plans at once.

The workflow files come from a Copier template, which owns them: never edit `.template/`, `.template-version`, `.githooks/pre-push`, `.github/instructions/project-template.instructions.md`, `.copier-answers.yml`, `CLAUDE.md`, `.claude/rules/agents.md` or the commands, agents and skills the template generates. To change how agents work here, edit `AGENTS.md` or a file it lists. To pull in template improvements, run `.\.template\Update-Project.ps1`: it updates itself, replaces the template's files, merges template changes into the shared settings files, and never touches `AGENTS.md`, and in this README and the packages' readmes renders again only the blocks between `<!-- template:<name> -->` and `<!-- /template:<name> -->` markers, such as the header and the `## Project` list, from the answers: change them with `.\.template\Update-Project.ps1 -Data`, never by editing inside the markers. To plan the update first, with a trial run, the project files that need changing and the checks, run `/plan-template-update`. The weekly `template-update` workflow opens an issue, labeled `template-update`, when a newer template version is out, and closes it once the project has updated; `/plan-issue` plans it.

## Project

<!-- template:readme-project -->
- [Documentation site](https://registration.ncode.io/): the guides and the API reference.
- [Issues](https://github.com/NCodeGroup/Registration/issues): report a bug or ask for a feature.
- [CONTRIBUTING.md](CONTRIBUTING.md): how to set up, build, test and propose a change.
- [SECURITY.md](SECURITY.md): how to report a vulnerability privately.
- [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md), [GOVERNANCE.md](GOVERNANCE.md) and [ROADMAP.md](ROADMAP.md): how we work together, who decides, and where the project is going.
- [docs/architecture.md](docs/architecture.md) and [docs/assurance-case.md](docs/assurance-case.md): how the project is built, and why it meets its security requirements.
- [docs/decisions/](docs/decisions/README.md): the decisions behind the design, the project's and the template's.
- [docs/replies.md](docs/replies.md): the replies the maintainers post to people outside the project.
- [CHANGELOG.md](CHANGELOG.md): in the Keep a Changelog format, what the product does until its first stable release, and what changed in each release from then on.
- [LICENSE.txt](LICENSE.txt): the license.
<!-- /template:readme-project -->

## License

NCode.Registration is licensed under the [Apache License 2.0](LICENSE.txt).
