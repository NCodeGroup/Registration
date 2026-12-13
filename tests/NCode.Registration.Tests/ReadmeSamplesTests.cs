// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ReadmeSamples;
using Xunit;

namespace NCode.Registration.Tests;

// `dotnet mdsnippets` copies each begin-snippet block into README.md and src/NCode.Registration/README.md
// (ADR-1007). The QuickStart sample is in ReadmeSamples/QuickStart.cs.
public sealed class ReadmeSamplesTests
{
    private static IConfiguration CreateConfiguration(string key, string value) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })
            .Build();

    #region Quick Start Tests

    [Fact]
    public async Task QuickStart_WhenRegisteredInOrder_BindsTheGreeting()
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration("Greeting:Greeting", "Hi");

        // begin-snippet: QuickStartHost
        services.AddClockLibrary().AddGreetingLibrary(configuration.GetSection("Greeting"));
        // end-snippet

        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        provider.GetRequiredService<IStartupValidator>().Validate();
        var options = provider.GetRequiredService<IOptions<GreetingOptions>>();
        var clock = provider.GetRequiredService<TimeProvider>();
        Assert.Equal("Hi", options.Value.Greeting);
        Assert.Same(TimeProvider.System, clock);
    }

    [Fact]
    public void QuickStart_WhenAMarkerIsRegisteredTwice_Throws()
    {
        var services = new ServiceCollection();
        services.AddClockLibrary();

        Assert.Throws<InvalidOperationException>(() => services.AddClockLibrary());
    }

    [Fact]
    public async Task QuickStart_WhenTheSectionHasAKeyNoPropertyTakes_FailsTheStartupValidation()
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration("Greeting:Greting", "Hi");
        var section = configuration.GetSection("Greeting");
        services.AddClockLibrary().AddGreetingLibrary(section);
        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var validator = provider.GetRequiredService<IStartupValidator>();

        var exception = Assert.Throws<InvalidOperationException>(validator.Validate);

        Assert.Contains("'Greting'", exception.Message, StringComparison.Ordinal);
    }

    #endregion

    #region Several Implementations Tests

    [Fact]
    public async Task SeveralImplementations_WhenAnImplementationIsAddedTwice_ResolvesEachOnce()
    {
        var services = new ServiceCollection();

        // begin-snippet: SeveralImplementations
        services
            .TryAddEnumerableSingleton<IGreeter, PlainGreeter>()
            .TryAddEnumerableSingleton<IGreeter, LoudGreeter>()
            .TryAddEnumerableSingleton<IGreeter, PlainGreeter>(); // already registered
        // end-snippet

        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var greetings = provider.GetServices<IGreeter>().Select(greeter => greeter.Greet("Hi"));
        Assert.Equal(["Hi", "HI"], greetings);
    }

    #endregion

    private interface IGreeter
    {
        string Greet(string greeting);
    }

    private sealed class PlainGreeter : IGreeter
    {
        public string Greet(string greeting) => greeting;
    }

    private sealed class LoudGreeter : IGreeter
    {
        public string Greet(string greeting) => greeting.ToUpperInvariant();
    }
}
