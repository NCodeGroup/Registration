// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NCode.Registration;
using NCode.Registration.Testing;
using Xunit;

namespace SiteSamples.Guides;

// begin-snippet: SiteTestFixedTime
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

// end-snippet

// The samples of docs/site/guides/test-a-library-registration.mdx. The site's build
// includes each begin-snippet region in the page by its key (ADR-1007).
public sealed class TestALibraryRegistrationSamples
{
    #region Build A Validated Provider Samples

    [Fact]
    public async Task SiteTestValidatedProviderSample_Runs()
    {
        // begin-snippet: SiteTestValidatedProvider
        var services = new ServiceCollection();
        services.AddClockLibrary().AddAuditLibrary();

        await using var provider = services.BuildValidatedProvider();
        var audit = provider.GetRequiredService<AuditLog>();
        // end-snippet

        var stamped = audit.Stamp();
        Assert.NotEqual(default, stamped);
    }

    #endregion

    #region Stand In For A Prerequisite Samples

    [Fact]
    public async Task SiteTestStandInSample_Runs()
    {
        // begin-snippet: SiteTestStandIn
        var services = new ServiceCollection();
        var stamp = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var time = new FixedTimeProvider(stamp);
        services.AddSingleton<TimeProvider>(time);
        var clock = new ServiceBuilder<ClockLibrary>(services); // registers only the marker

        clock.AddAuditLibrary();
        // end-snippet

        await using var provider = services.BuildServiceProvider();
        var audit = provider.GetRequiredService<AuditLog>();
        var actual = audit.Stamp();
        Assert.Equal(stamp, actual);
    }

    #endregion

    #region Check The Registration Samples

    [Fact]
    public void SiteTestRegisteredSample_Runs()
    {
        // begin-snippet: SiteTestRegistered
        var services = new ServiceCollection();
        services.AddClockLibrary().AddAuditLibrary();

        var registered = services.IsRegistered<AuditLibrary>(); // true
        var markers = services.GetRegistrationMarkers(); // ClockLibrary, AuditLibrary
        // end-snippet

        Assert.True(registered);
        Assert.Equal([typeof(ClockLibrary), typeof(AuditLibrary)], markers);
    }

    [Fact]
    public async Task SiteTestMarkerOnlySample_Runs()
    {
        // begin-snippet: SiteTestMarkerOnly
        var services = new ServiceCollection();
        services.AddRegistrationMarker<MailLibrary>();

        await using var provider = services.BuildServiceProvider();
        var hasMail = provider.IsRegistered<MailLibrary>(); // true
        // end-snippet

        Assert.True(hasMail);
    }

    #endregion

    #region Test Strictly Bound Options Samples

    [Fact]
    public async Task SiteTestOptionsOnStartSample_Runs()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(Sample);

        Assert.Contains(
            "- 'Queue:Capcity': no property of QueueOptions takes this key",
            exception.Message,
            StringComparison.Ordinal
        );

        static async Task Sample()
        {
            // begin-snippet: SiteTestOptionsOnStart
            var data = new Dictionary<string, string?> { ["Queue:Capcity"] = "500" };
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(data)
                .Build();
            var queueSection = configuration.GetSection("Queue");
            var services = new ServiceCollection();
            services.AddStrictOptions<QueueOptions>(queueSection);

            await using var provider = services.BuildValidatedProvider();
            provider.ValidateStartup(); // throws InvalidOperationException
            // end-snippet
        }
    }

    #endregion

    #region Assert The Rejected Keys Samples

    [Fact]
    public async Task SiteTestRejectedKeysSample_Runs()
    {
        var data = new Dictionary<string, string?> { ["Queue:Capcity"] = "500" };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(data)
            .Build();
        var queueSection = configuration.GetSection("Queue");
        var services = new ServiceCollection();
        services.AddStrictOptions<QueueOptions>(queueSection);
        await using var provider = services.BuildValidatedProvider();

        // begin-snippet: SiteTestRejectedKeys
        var exception = Assert.Throws<InvalidOperationException>(
            provider.ValidateStartup
        );
        var rejectedKeys = exception.GetRejectedKeys();

        var rejectedKey = Assert.Single(rejectedKeys);
        Assert.Equal("Queue:Capcity", rejectedKey.Path);
        Assert.Equal("no property of QueueOptions takes this key", rejectedKey.Reason);
        // end-snippet
    }

    #endregion
}
