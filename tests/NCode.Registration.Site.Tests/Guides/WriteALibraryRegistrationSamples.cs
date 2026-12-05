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

public interface ICache
{
    string? Find(string key);
}

public sealed class InMemoryCache : ICache
{
    public string? Find(string key) => null;
}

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

public sealed record Store(string Name);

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

public interface IAuditSink
{
    string Name { get; }
}

public sealed record AuditSink(string Name) : IAuditSink;

// The samples of docs/site/guides/write-a-library-registration.mdx. The site's build
// includes each begin-snippet region in the page by its key (ADR-1007).
public sealed class WriteALibraryRegistrationSamples
{
    [Fact]
    public void SiteWriteMarkerSample_Runs()
    {
        var services = new ServiceCollection();

        services.AddRegistrationMarker<CacheLibrary>();

        Assert.True(services.IsRegistered<CacheLibrary>());
    }

    [Fact]
    public void SiteWriteRegistrationSample_Runs()
    {
        var services = new ServiceCollection();

        var builder = services.AddCacheLibrary();

        Assert.Same(services, builder.ServiceCollection);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICache));
    }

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

    [Fact]
    public void SiteWriteSharedMarkerSample_Runs()
    {
        // begin-snippet: SiteWriteSharedMarkerHost
        var services = new ServiceCollection();

        services.AddStore("orders");
        services.AddStore("invoices"); // shares the StoreLibrary marker
        // end-snippet

        Assert.True(services.IsRegistered<StoreLibrary>());
        using var provider = services.BuildServiceProvider();
        Assert.Equal(
            "invoices",
            provider.GetRequiredKeyedService<Store>("invoices").Name
        );
    }

    [Fact]
    public void SiteWriteEnumerableInstanceSample_Runs()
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
        using var provider = services.BuildServiceProvider();
        Assert.Equal(
            ["file", "console"],
            provider.GetServices<IAuditSink>().Select(sink => sink.Name)
        );
    }
}
