// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using NCode.Registration;

namespace TrimmedApp;

/// <summary>
/// Runs the README quick start's registration in an app published with trimming.
/// </summary>
// The trimming proof's app (ADR-1014 decision 4): build/Invoke-TrimmingProof.ps1 publishes it trimmed and runs it.
internal static class Program
{
    /// <summary>
    /// Registers the clock and greeting libraries from in-memory configuration, validates the options as a host's
    /// start does, and checks the bound greeting and the clock.
    /// </summary>
    /// <returns>0 when the greeting binds and the clock resolves; otherwise 1.</returns>
    private static int Main()
    {
        const string greeting = "Hi";
        var values = new Dictionary<string, string?> { ["Greeting:Greeting"] = greeting };
        var configurationBuilder = new ConfigurationBuilder().AddInMemoryCollection(values);
        var configuration = configurationBuilder.Build();
        var section = configuration.GetSection("Greeting");
        var services = new ServiceCollection();
        var clockBuilder = AddClockLibrary(services);
        // Registers the greeting library's marker and options; its builder isn't needed here.
        _ = AddGreetingLibrary(clockBuilder, section);

        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        using var provider = services.BuildServiceProvider(providerOptions);
        var startupValidator = provider.GetRequiredService<IStartupValidator>();
        startupValidator.Validate();
        var options = provider.GetRequiredService<IOptions<GreetingOptions>>();
        var clock = provider.GetRequiredService<TimeProvider>();
        var isBound =
            options.Value.Greeting == greeting && ReferenceEquals(clock, TimeProvider.System);
        return isBound ? 0 : 1;
    }

    /// <summary>
    /// Registers the clock library, as the quick start's <c>AddClockLibrary</c> does.
    /// </summary>
    /// <param name="services">The service collection to register the library in.</param>
    /// <returns>The clock library's builder.</returns>
    private static IServiceBuilder<ClockLibrary> AddClockLibrary(IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        return services.NewBuilder<ClockLibrary>();
    }

    /// <summary>
    /// Registers the greeting library, as the quick start's <c>AddGreetingLibrary</c> does. Strict binding requires
    /// unreferenced code, so the app keeps the properties of <see cref="GreetingOptions"/> with a
    /// <see cref="DynamicDependencyAttribute"/> and suppresses strict binding's IL2026 warning at this call.
    /// </summary>
    /// <param name="builder">The clock library's builder, which the greeting library needs.</param>
    /// <param name="section">The configuration section to bind the greeting options to.</param>
    /// <returns>The greeting library's builder.</returns>
    // ADR-1014 decision 5 leaves the warnings strict binding raises to the app that calls it: this one keeps the bound
    // properties with DynamicDependency and suppresses IL2026 at this call.
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(GreetingOptions))]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "The DynamicDependency keeps the properties of GreetingOptions that strict binding binds."
    )]
    private static IServiceBuilder<GreetingLibrary> AddGreetingLibrary(
        IServiceBuilder<ClockLibrary> builder,
        IConfigurationSection section
    )
    {
        // Registers the options; their OptionsBuilder isn't needed here.
        _ = builder.ServiceCollection.AddStrictOptions<GreetingOptions>(section);
        return builder.NewBuilder<GreetingLibrary>();
    }
}
