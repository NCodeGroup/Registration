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

public sealed class AuditLog(TimeProvider clock)
{
    public DateTimeOffset Stamp() => clock.GetUtcNow();
}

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

public readonly struct MailLibrary : IRegistrationMarker<MailLibrary>;

public static class MailLibraryRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceBuilder<MailLibrary> AddMailLibrary() =>
            services.NewBuilder<MailLibrary>();
    }
}

public sealed class ReportSender(AuditLog audit)
{
    public DateTimeOffset Send() => audit.Stamp();
}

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
    [Fact]
    public void SiteRequireClockSample_Runs()
    {
        var services = new ServiceCollection();

        services.AddClockLibrary();

        Assert.True(services.IsRegistered<ClockLibrary>());
    }

    [Fact]
    public void SiteRequireExtendSample_Runs()
    {
        // begin-snippet: SiteRequireHost
        var services = new ServiceCollection();

        services.AddClockLibrary().AddAuditLibrary();
        // end-snippet

        using var provider = services.BuildServiceProvider();
        Assert.NotNull(provider.GetRequiredService<AuditLog>());
    }

    [Fact]
    public void SiteRequireTwoSample_Runs()
    {
        // begin-snippet: SiteRequireTwoHost
        var services = new ServiceCollection();
        var mail = services.AddMailLibrary();

        services.AddClockLibrary().AddAuditLibrary().AddReportLibrary(mail);
        // end-snippet

        Assert.True(services.IsRegistered<ReportLibrary>());
        using var provider = services.BuildServiceProvider();
        Assert.NotNull(provider.GetRequiredService<ReportSender>());
    }
}
