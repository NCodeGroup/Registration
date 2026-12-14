// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NCode.Registration;
using Xunit;

namespace SiteSamples.Guides;

// begin-snippet: SiteRequireClock
public readonly struct ClockLibrary : IRegistrationMarker<ClockLibrary>;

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

// end-snippet

// begin-snippet: SiteRequireExtend
public readonly struct AuditLibrary : IRegistrationMarker<AuditLibrary>;

public static class AuditLibraryRegistration
{
    extension(IServiceBuilder<ClockLibrary> builder)
    {
        public IServiceBuilder<AuditLibrary> AddAuditLibrary()
        {
            builder.ServiceCollection.TryAddSingleton<AuditLog>();
            return builder.NewBuilder<AuditLibrary>();
        }
    }
}

// end-snippet

// begin-snippet: SiteRequireAddTo
public static class FileAuditSinkRegistration
{
    extension(IServiceBuilder<AuditLibrary> builder)
    {
        public IServiceBuilder<AuditLibrary> AddFileAuditSink()
        {
            var services = builder.ServiceCollection;
            services.TryAddEnumerableSingleton<IAuditSink, FileAuditSink>();
            return builder;
        }
    }
}

// end-snippet

// begin-snippet: SiteRequireTwo
public readonly struct ReportLibrary : IRegistrationMarker<ReportLibrary>;

public static class ReportLibraryRegistration
{
    extension(IServiceBuilder<AuditLibrary> builder)
    {
        public IServiceBuilder<ReportLibrary> AddReportLibrary(
            IServiceBuilder<MailLibrary> mail
        )
        {
            ArgumentNullException.ThrowIfNull(mail);
            builder.ServiceCollection.TryAddSingleton<ReportSender>();
            return builder.NewBuilder<ReportLibrary>();
        }
    }
}

// end-snippet

// The samples of docs/site/guides/require-another-library.mdx. The site's build includes
// each begin-snippet region in the page by its key (ADR-1007).
public sealed class RequireAnotherLibrarySamples
{
    #region The Prerequisite Samples

    [Fact]
    public void SiteRequireClockSample_Runs()
    {
        var services = new ServiceCollection();

        services.AddClockLibrary();

        var registered = services.IsRegistered<ClockLibrary>();
        Assert.True(registered);
    }

    #endregion

    #region Extend The Prerequisite's Builder Samples

    [Fact]
    public async Task SiteRequireExtendSample_Runs()
    {
        // begin-snippet: SiteRequireHost
        var services = new ServiceCollection();

        services.AddClockLibrary().AddAuditLibrary();
        // end-snippet

        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var exception = Record.Exception(() => provider.GetRequiredService<AuditLog>());
        Assert.Null(exception);
    }

    #endregion

    #region Add To A Library Samples

    [Fact]
    public async Task SiteRequireAddToSample_Runs()
    {
        // begin-snippet: SiteRequireAddToHost
        var services = new ServiceCollection();

        services.AddClockLibrary().AddAuditLibrary().AddFileAuditSink();
        // end-snippet

        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var sinks = provider.GetServices<IAuditSink>();
        var sink = Assert.Single(sinks);
        Assert.Equal("file", sink.Name);
    }

    #endregion

    #region Require Two Libraries Samples

    [Fact]
    public async Task SiteRequireTwoSample_Runs()
    {
        // begin-snippet: SiteRequireTwoHost
        var services = new ServiceCollection();
        var mail = services.AddMailLibrary();

        services.AddClockLibrary().AddAuditLibrary().AddReportLibrary(mail);
        // end-snippet

        var registered = services.IsRegistered<ReportLibrary>();
        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var exception = Record.Exception(() =>
            provider.GetRequiredService<ReportSender>()
        );
        Assert.True(registered);
        Assert.Null(exception);
    }

    #endregion
}
