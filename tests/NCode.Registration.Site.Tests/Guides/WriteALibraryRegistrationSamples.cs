// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NCode.Registration;
using Xunit;

namespace SiteSamples.Guides;

// begin-snippet: SiteWriteMarker
public readonly struct CacheLibrary : IRegistrationMarker<CacheLibrary>;

// end-snippet

// begin-snippet: SiteWriteRegistration
public static class CacheLibraryRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceBuilder<CacheLibrary> AddCacheLibrary()
        {
            services.TryAddSingleton<ICache, InMemoryCache>();
            return services.NewBuilder<CacheLibrary>();
        }
    }
}

// end-snippet

// begin-snippet: SiteWriteSharedMarker
public readonly struct StoreLibrary : IRegistrationMarker<StoreLibrary>;

public static class StoreLibraryRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceBuilder<StoreLibrary> AddStore(string name)
        {
            services.AddKeyedSingleton(name, new Store(name));
            return services.GetOrAddBuilder<StoreLibrary>();
        }
    }
}

// end-snippet

// begin-snippet: SiteWriteCompositionRoot
public readonly struct ReportingServer : IRegistrationMarker<ReportingServer>;

public interface IReportingServerBuilder : IServiceBuilder<ReportingServer>
{
    IServiceBuilder<CacheLibrary> CacheBuilder { get; }
}

public sealed class ReportingServerBuilder(IServiceCollection services)
    : ServiceBuilder<ReportingServer>(services),
        IReportingServerBuilder
{
    // ServiceBuilder<ReportingServer>(services) registered the ReportingServer marker
    public IServiceBuilder<CacheLibrary> CacheBuilder { get; } =
        services.AddCacheLibrary();
}

public static class ReportingServerRegistration
{
    extension(IServiceCollection services)
    {
        public IReportingServerBuilder AddReportingServer() =>
            new ReportingServerBuilder(services);
    }
}

// end-snippet

// begin-snippet: SiteWriteGroupBuilder
public sealed class ReportGroupBuilder(IServiceBuilder inner, string groupName)
    : IServiceBuilder
{
    public IServiceCollection ServiceCollection { get; } = inner.ServiceCollection;

    public ReportGroupBuilder AddReport(string name)
    {
        var report = new Report(name);
        ServiceCollection.AddKeyedSingleton(groupName, report);
        return this;
    }
}

// end-snippet

// The samples of docs/site/guides/write-a-library-registration.mdx. The site's build
// includes each begin-snippet region in the page by its key (ADR-1007).
public sealed class WriteALibraryRegistrationSamples
{
    #region Declare The Marker Samples

    [Fact]
    public void SiteWriteMarkerSample_Runs()
    {
        var services = new ServiceCollection();

        services.AddRegistrationMarker<CacheLibrary>();

        var registered = services.IsRegistered<CacheLibrary>();
        Assert.True(registered);
    }

    #endregion

    #region Return The Builder Samples

    [Fact]
    public void SiteWriteRegistrationSample_Runs()
    {
        var services = new ServiceCollection();

        var builder = services.AddCacheLibrary();

        Assert.Same(services, builder.ServiceCollection);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICache));
    }

    #endregion

    #region Check Whether A Library Is Registered Samples

    [Fact]
    public void SiteWriteIsRegisteredSample_Runs()
    {
        // begin-snippet: SiteWriteIsRegistered
        var services = new ServiceCollection();
        var before = services.IsRegistered<CacheLibrary>(); // false

        services.AddCacheLibrary();
        var after = services.IsRegistered<CacheLibrary>(); // true
        // end-snippet

        Assert.False(before);
        Assert.True(after);
    }

    [Fact]
    public async Task SiteWriteRegistrationMarkersSample_Runs()
    {
        // begin-snippet: SiteWriteRegistrationMarkers
        var services = new ServiceCollection();
        services.AddCacheLibrary();
        services.AddStore("orders");

        var markers = services.GetRegistrationMarkers(); // CacheLibrary, StoreLibrary
        await using var provider = services.BuildServiceProvider();
        var hasCache = provider.IsRegistered<CacheLibrary>(); // true
        // end-snippet

        Assert.Equal([typeof(CacheLibrary), typeof(StoreLibrary)], markers);
        Assert.True(hasCache);
    }

    #endregion

    #region Share One Marker Among Several Registrations Samples

    [Fact]
    public async Task SiteWriteSharedMarkerSample_Runs()
    {
        // begin-snippet: SiteWriteSharedMarkerHost
        var services = new ServiceCollection();

        services.AddStore("orders");
        services.AddStore("invoices"); // shares the StoreLibrary marker
        // end-snippet

        var registered = services.IsRegistered<StoreLibrary>();
        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var invoices = provider.GetRequiredKeyedService<Store>("invoices");
        Assert.True(registered);
        Assert.Equal("invoices", invoices.Name);
    }

    #endregion

    #region Register Several Implementations Of One Service Samples

    [Fact]
    public async Task SiteWriteEnumerableImplementationSample_Runs()
    {
        // begin-snippet: SiteWriteEnumerableImplementation
        var services = new ServiceCollection();

        services
            .TryAddEnumerableSingleton<IAuditSink, FileAuditSink>()
            .TryAddEnumerableSingleton<IAuditSink, ConsoleAuditSink>()
            .TryAddEnumerableSingleton<IAuditSink, FileAuditSink>(); // already registered

        // services.Count == 2
        // end-snippet

        Assert.Equal(2, services.Count);
        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var names = provider.GetServices<IAuditSink>().Select(sink => sink.Name);
        Assert.Equal(["file", "console"], names);
    }

    [Fact]
    public async Task SiteWriteEnumerableLifetimesSample_Runs()
    {
        // begin-snippet: SiteWriteEnumerableLifetimes
        var services = new ServiceCollection();

        services
            .TryAddEnumerableScoped<IAuditSink, FileAuditSink>()
            .TryAddEnumerableTransient<IAuditSink, ConsoleAuditSink>()
            .TryAddEnumerableKeyedScoped<IAuditSink, FileAuditSink>("orders")
            .TryAddEnumerableKeyedTransient<IAuditSink, ConsoleAuditSink>("orders");
        // end-snippet

        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        await using var scope = provider.CreateAsyncScope();
        var sinks = scope.ServiceProvider.GetServices<IAuditSink>();
        var keyedSinks = scope.ServiceProvider.GetKeyedServices<IAuditSink>("orders");
        var names = sinks.Select(sink => sink.Name);
        var keyedNames = keyedSinks.Select(sink => sink.Name);
        Assert.Equal(["file", "console"], names);
        Assert.Equal(["file", "console"], keyedNames);
    }

    [Fact]
    public async Task SiteWriteEnumerableKeyedSample_Runs()
    {
        // begin-snippet: SiteWriteEnumerableKeyed
        var services = new ServiceCollection();

        services
            .TryAddEnumerableKeyedSingleton<IAuditSink, FileAuditSink>("orders")
            .TryAddEnumerableKeyedSingleton<IAuditSink, ConsoleAuditSink>("orders");
        // end-snippet

        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var names = provider
            .GetKeyedServices<IAuditSink>("orders")
            .Select(sink => sink.Name);
        Assert.Equal(["file", "console"], names);
    }

    #endregion

    #region Register Several Instances Of One Service Samples

    [Fact]
    public async Task SiteWriteEnumerableInstanceSample_Runs()
    {
        // begin-snippet: SiteWriteEnumerableInstance
        var services = new ServiceCollection();
        var file = new AuditSink("file");
        var console = new AuditSink("console");

        services.TryAddEnumerableInstance<IAuditSink>(file);
        services.TryAddEnumerableInstance<IAuditSink>(console);
        services.TryAddEnumerableInstance<IAuditSink>(file); // already registered

        // services.Count == 2
        // end-snippet

        Assert.Equal(2, services.Count);
        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var names = provider.GetServices<IAuditSink>().Select(sink => sink.Name);
        Assert.Equal(["file", "console"], names);
    }

    [Fact]
    public async Task SiteWriteEnumerableInstancesSample_Runs()
    {
        // begin-snippet: SiteWriteEnumerableInstances
        var services = new ServiceCollection();
        AuditSink[] sinks = [new("file"), new("console")];

        services.TryAddEnumerableInstances<IAuditSink>(sinks);
        // end-snippet

        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var names = provider.GetServices<IAuditSink>().Select(sink => sink.Name);
        Assert.Equal(["file", "console"], names);
    }

    #endregion

    #region Derive A Composition Root Builder Samples

    [Fact]
    public void SiteWriteCompositionRootSample_Runs()
    {
        // begin-snippet: SiteWriteCompositionRootHost
        var services = new ServiceCollection();

        var server = services.AddReportingServer();
        var cache = server.CacheBuilder; // extend the cache library through it
        // end-snippet

        var serverRegistered = services.IsRegistered<ReportingServer>();
        var cacheRegistered = services.IsRegistered<CacheLibrary>();
        Assert.True(serverRegistered);
        Assert.True(cacheRegistered);
        Assert.Same(services, cache.ServiceCollection);
    }

    [Fact]
    public void SiteWriteGetBuilderSample_Runs()
    {
        // begin-snippet: SiteWriteGetBuilder
        var services = new ServiceCollection();
        services.AddReportingServer();

        var cache = services.GetBuilder<CacheLibrary>(); // the server registered it
        // end-snippet

        var markers = services.GetRegistrationMarkers();
        Assert.Same(services, cache.ServiceCollection);
        Assert.Equal([typeof(CacheLibrary), typeof(ReportingServer)], markers);
    }

    [Fact]
    public async Task SiteWriteGroupBuilderSample_Runs()
    {
        // begin-snippet: SiteWriteGroupBuilderHost
        var services = new ServiceCollection();
        var server = services.AddReportingServer();

        var daily = new ReportGroupBuilder(server, "daily");
        daily.AddReport("sales");

        IServiceBuilder builder = daily; // NewBuilder is the interface's default
        var export = builder.NewBuilder<ExportLibrary>();
        // end-snippet

        var exportRegistered = services.IsRegistered<ExportLibrary>();
        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var report = provider.GetRequiredKeyedService<Report>("daily");
        Assert.True(exportRegistered);
        Assert.Same(services, export.ServiceCollection);
        Assert.Equal("sales", report.Name);
    }

    #endregion

    #region Pitfalls Samples

    [Fact]
    public void SiteWriteTwiceSample_Runs()
    {
        Assert.Throws<InvalidOperationException>(Sample);

        static void Sample()
        {
            // begin-snippet: SiteWriteTwice
            var services = new ServiceCollection();
            services.AddCacheLibrary();
            services.AddCacheLibrary(); // throws InvalidOperationException
            // end-snippet
        }
    }

    #endregion
}
