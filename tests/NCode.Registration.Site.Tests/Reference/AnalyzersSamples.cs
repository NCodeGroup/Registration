// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NCode.Registration;
using SiteSamples.Guides;
using Xunit;

namespace SiteSamples.Reference;

// The samples of docs/site/reference/analyzers.mdx. The site's build includes
// each begin-snippet region in the page by its key (ADR-1007).
public sealed class AnalyzersSamples
{
    #region NCR0001 Samples

    [Fact]
    public void SiteAnalyzersBindSample_Runs()
    {
        var configuration = BuildMisspelledConfiguration();

        // begin-snippet: SiteAnalyzersBind
        var options = new MailOptions();

        // warning NCR0001: Bind ignores a configuration key that no property takes:
        // call BindStrictly, which fails on it
        configuration.GetSection("Mail").Bind(options);

        // Mail:Hots is ignored, so options.Host == "localhost"
        // end-snippet

        Assert.Equal("localhost", options.Host);
    }

    [Fact]
    public void SiteAnalyzersBindStrictlySample_Runs()
    {
        var configuration = BuildMisspelledConfiguration();

        var exception = Assert.Throws<InvalidOperationException>(Sample);

        Assert.Contains(
            "- 'Mail:Hots': no property of MailOptions takes this key",
            exception.Message,
            StringComparison.Ordinal
        );

        void Sample()
        {
            // begin-snippet: SiteAnalyzersBindStrictly
            var options = new MailOptions();

            // Throws InvalidOperationException:
            // - 'Mail:Hots': no property of MailOptions takes this key
            configuration.GetSection("Mail").BindStrictly(options);
            // end-snippet
        }
    }

    #endregion

    #region NCR0003 Samples

    [Fact]
    public void SiteAnalyzersTryAddEnumerableDescriptorSample_Runs()
    {
        // begin-snippet: SiteAnalyzersTryAddEnumerableDescriptor
        var services = new ServiceCollection();

        // warning NCR0003: Call TryAddEnumerableSingleton, which builds the same
        // descriptor and registers it, instead of TryAddEnumerable with
        // ServiceDescriptor.Singleton
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IAuditSink, FileAuditSink>()
        );
        // end-snippet

        Assert.Single(services);
    }

    [Fact]
    public void SiteAnalyzersTryAddEnumerableLifetimeSample_Runs()
    {
        // begin-snippet: SiteAnalyzersTryAddEnumerableLifetime
        var services = new ServiceCollection();

        services.TryAddEnumerableSingleton<IAuditSink, FileAuditSink>();
        services.TryAddEnumerableKeyedSingleton<IAuditSink, FileAuditSink>("orders");
        // end-snippet

        Assert.Equal(2, services.Count);
    }

    #endregion

    #region NCR0004 Samples

    [Fact]
    public void SiteAnalyzersTryAddEnumerableInstanceDescriptorSample_Runs()
    {
        // begin-snippet: SiteAnalyzersTryAddEnumerableInstanceDescriptor
        var services = new ServiceCollection();
        var file = new AuditSink("file");
        var console = new AuditSink("console");

        // warning NCR0004 on each call: TryAddEnumerable keeps one registration per
        // implementation type, so it drops another instance of the same type:
        // call TryAddEnumerableInstance, which keeps each instance
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IAuditSink>(file));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IAuditSink>(console));

        // services.Count == 1: the console sink is dropped
        // end-snippet

        Assert.Single(services);
    }

    [Fact]
    public void SiteAnalyzersTryAddEnumerableInstanceSample_Runs()
    {
        // begin-snippet: SiteAnalyzersTryAddEnumerableInstance
        var services = new ServiceCollection();
        var file = new AuditSink("file");
        var console = new AuditSink("console");

        services.TryAddEnumerableInstance<IAuditSink>(file);
        services.TryAddEnumerableInstance<IAuditSink>(console);

        // services.Count == 2
        // end-snippet

        Assert.Equal(2, services.Count);
    }

    #endregion

    #region NCR0005 Samples

    [Fact]
    public void SiteAnalyzersImplementationAsServiceSample_Runs()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<ArgumentException>(Sample);

        Assert.Contains(
            nameof(FileAuditSink),
            exception.Message,
            StringComparison.Ordinal
        );
        Assert.Empty(services);

        void Sample()
        {
            // begin-snippet: SiteAnalyzersImplementationAsService
            // warning NCR0005: TryAddEnumerableSingleton throws ArgumentException
            // when the implementation type is the service type: register
            // FileAuditSink as the service its callers resolve
            services.TryAddEnumerableSingleton<FileAuditSink, FileAuditSink>();

            // Throws ArgumentException
            // end-snippet
        }
    }

    [Fact]
    public void SiteAnalyzersServiceTypeSample_Runs()
    {
        var services = new ServiceCollection();

        // begin-snippet: SiteAnalyzersServiceType
        services.TryAddEnumerableSingleton<IAuditSink, FileAuditSink>();
        // end-snippet

        var descriptor = Assert.Single(services);
        Assert.Equal(typeof(IAuditSink), descriptor.ServiceType);
    }

    #endregion

    private static IConfigurationRoot BuildMisspelledConfiguration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?> { ["Mail:Hots"] = "smtp.example.com" }
            )
            .Build();
}
