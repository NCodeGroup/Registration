// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NCode.Registration;
using Xunit;

namespace SiteSamples.Guides;

// begin-snippet: SiteStrictOptionsTypes
public sealed class QueueOptions
{
    public int Capacity { get; set; } = 100;
}

public sealed class QueueOptionsValidator : IValidateOptions<QueueOptions>
{
    public ValidateOptionsResult Validate(string? name, QueueOptions options) =>
        options.Capacity > 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Capacity must be positive.");
}

// end-snippet

// The samples of docs/site/guides/register-strict-options.mdx. The site's build
// includes each begin-snippet region in the page by its key (ADR-1007).
public sealed class RegisterStrictOptionsSamples
{
    #region Register Options Samples

    [Fact]
    public async Task SiteStrictRegisterSample_Runs()
    {
        var configuration = CreateConfiguration("Queue:Capacity", "500");

        // begin-snippet: SiteStrictRegister
        var services = new ServiceCollection();
        var queueSection = configuration.GetSection("Queue");

        services.AddStrictOptions<QueueOptions>(queueSection);
        services.AddOptionsValidator<QueueOptions, QueueOptionsValidator>();
        // end-snippet

        await using var provider = BuildProvider(services);
        var startupValidator = provider.GetRequiredService<IStartupValidator>();
        startupValidator.Validate();
        var options = provider.GetRequiredService<IOptions<QueueOptions>>();
        Assert.Equal(500, options.Value.Capacity);
    }

    #endregion

    #region Named Options Samples

    [Fact]
    public async Task SiteStrictNamedSample_Runs()
    {
        var data = new Dictionary<string, string?>
        {
            ["Queues:Orders:Capacity"] = "500",
            ["Queues:Audit:Capacity"] = "50",
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(data)
            .Build();

        // begin-snippet: SiteStrictNamed
        var services = new ServiceCollection();
        var ordersSection = configuration.GetSection("Queues:Orders");
        var auditSection = configuration.GetSection("Queues:Audit");

        services.AddStrictOptions<QueueOptions>("orders", ordersSection);
        services.AddStrictOptions<QueueOptions>("audit", auditSection);
        // end-snippet

        await using var provider = BuildProvider(services);
        var startupValidator = provider.GetRequiredService<IStartupValidator>();
        startupValidator.Validate();
        var monitor = provider.GetRequiredService<IOptionsMonitor<QueueOptions>>();
        var orders = monitor.Get("orders");
        var audit = monitor.Get("audit");
        Assert.Equal(500, orders.Capacity);
        Assert.Equal(50, audit.Capacity);
    }

    #endregion

    #region Take A Reload Samples

    [Fact]
    public async Task SiteStrictReloadSample_Runs()
    {
        var configuration = CreateConfiguration("Queue:Capacity", "500");
        var services = new ServiceCollection();
        var queueSection = configuration.GetSection("Queue");
        services.AddStrictOptions<QueueOptions>(queueSection);
        await using var provider = BuildProvider(services);

        // begin-snippet: SiteStrictReload
        var monitor = provider.GetRequiredService<IOptionsMonitor<QueueOptions>>();

        configuration["Queue:Capacity"] = "800";
        configuration.Reload();
        var reloaded = monitor.CurrentValue.Capacity; // 800

        configuration["Queue:Capcity"] = "900";
        configuration.Reload(); // logs the mismatch at Error
        var kept = monitor.CurrentValue.Capacity; // still 800
        // end-snippet

        Assert.Equal(800, reloaded);
        Assert.Equal(800, kept);
    }

    #endregion

    #region A Section Several Options Types Read Samples

    [Fact]
    public void SiteStrictUnknownChildrenSample_Runs()
    {
        var exception = Assert.Throws<InvalidOperationException>(Sample);

        string[] expectedLines =
        [
            "The configuration section 'Messaging' has keys that no options type takes:",
            "- 'Messaging:Qeues'",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);

        static void Sample()
        {
            // begin-snippet: SiteStrictUnknownChildren
            var data = new Dictionary<string, string?>
            {
                ["Messaging:Qeues:Orders:Capacity"] = "500",
                ["Messaging:Topics:Audit:Capacity"] = "50",
            };
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(data)
                .Build();
            var messagingSection = configuration.GetSection("Messaging");

            // Throws InvalidOperationException:
            // The configuration section 'Messaging' has keys that no options type takes:
            // - 'Messaging:Qeues'
            messagingSection.ThrowOnUnknownChildren(["Queues", "Topics"]);
            // end-snippet
        }
    }

    #endregion

    private static IConfigurationRoot CreateConfiguration(string key, string value)
    {
        var data = new Dictionary<string, string?> { [key] = value };
        return new ConfigurationBuilder().AddInMemoryCollection(data).Build();
    }

    private static ServiceProvider BuildProvider(IServiceCollection services)
    {
        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        return services.BuildServiceProvider(providerOptions);
    }
}
