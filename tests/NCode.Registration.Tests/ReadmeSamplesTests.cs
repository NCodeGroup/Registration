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

    [Fact]
    public void QuickStart_WhenRegisteredInOrder_BindsTheGreeting()
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration("Greeting:Greeting", "Hi");

        // begin-snippet: QuickStartHost
        services.AddClockLibrary().AddGreetingLibrary(configuration.GetSection("Greeting"));
        // end-snippet

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IStartupValidator>().Validate();
        Assert.Equal("Hi", provider.GetRequiredService<IOptions<GreetingOptions>>().Value.Greeting);
        Assert.Same(TimeProvider.System, provider.GetRequiredService<TimeProvider>());
    }

    [Fact]
    public void QuickStart_WhenAMarkerIsRegisteredTwice_Throws()
    {
        var services = new ServiceCollection();
        services.AddClockLibrary();

        Assert.Throws<InvalidOperationException>(() => services.AddClockLibrary());
    }

    [Fact]
    public void QuickStart_WhenTheSectionHasAKeyNoPropertyTakes_FailsTheStartupValidation()
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration("Greeting:Greting", "Hi");
        services.AddClockLibrary().AddGreetingLibrary(configuration.GetSection("Greeting"));
        using var provider = services.BuildServiceProvider();
        var validator = provider.GetRequiredService<IStartupValidator>();

        var exception = Assert.Throws<InvalidOperationException>(validator.Validate);

        Assert.Contains("'Greting'", exception.Message, StringComparison.Ordinal);
    }
}
