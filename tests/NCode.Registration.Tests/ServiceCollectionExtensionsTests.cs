// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace NCode.Registration.Tests;

public sealed partial class ServiceCollectionExtensionsTests
{
    #region IsRegistered Tests

    [Fact]
    public void IsRegistered_WhenServiceCollectionIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.IsRegistered<SharedMarker>(null!)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    // AddSingleton<object> boxes the marker: the descriptor holds its instance under another service type.
    [Fact]
    public void IsRegistered_WhenAnotherServiceTypeHoldsTheMarkerInstance_ReturnsFalse()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddSingleton<object>(new SharedMarker());

        var isRegistered = serviceCollection.IsRegistered<SharedMarker>();

        Assert.False(
            isRegistered,
            "IsRegistered counts another service type holding the marker instance"
        );
    }

    [Fact]
    public void IsRegistered_WhenTheMarkerIsRegisteredKeyed_ReturnsFalse()
    {
        const string serviceKey = "key";
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddKeyedSingleton<IRegistrationMarker<SharedMarker>>(
            serviceKey,
            new SharedMarker()
        );

        var isRegistered = serviceCollection.IsRegistered<SharedMarker>();

        Assert.False(isRegistered, "IsRegistered counts a keyed registration marker");
    }

    [Fact]
    public void IsRegistered_WhenTheMarkerIsRegistered_ReturnsTrue()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddRegistrationMarker<SharedMarker>();

        var isRegistered = serviceCollection.IsRegistered<SharedMarker>();

        Assert.True(isRegistered, "IsRegistered misses a registered marker");
    }

    #endregion

    #region AddRegistrationMarker Tests

    [Fact]
    public void AddRegistrationMarker_WhenServiceCollectionIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.AddRegistrationMarker<SharedMarker>(null!)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    #endregion

    #region TryAddEnumerableInstance Tests

    [Fact]
    public void TryAddEnumerableInstance_WhenTheSameInstanceIsAddedTwice_RegistersItOnce()
    {
        var serviceCollection = new ServiceCollection();
        var instance = new Sample("a");

        serviceCollection.TryAddEnumerableInstance(instance);
        serviceCollection.TryAddEnumerableInstance(instance);

        var descriptor = Assert.Single(serviceCollection);
        Assert.Same(instance, descriptor.ImplementationInstance);
    }

    // TryAddEnumerable keeps one registration per implementation type, which would drop the second instance.
    [Fact]
    public async Task TryAddEnumerableInstance_WhenAnotherInstanceOfTheTypeIsAdded_KeepsBoth()
    {
        var serviceCollection = new ServiceCollection();
        var first = new Sample("a");
        var second = new Sample("b");
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        serviceCollection.TryAddEnumerableInstance(first);
        serviceCollection.TryAddEnumerableInstance(second);
        await using var serviceProvider = serviceCollection.BuildServiceProvider(options);
        var services = serviceProvider.GetServices<Sample>();

        Assert.Equal([first, second], services);
    }

    [Fact]
    public void TryAddEnumerableInstance_WhenTheInstanceIsRegisteredAsAnotherService_AddsIt()
    {
        var serviceCollection = new ServiceCollection();
        var instance = new Sample("a");
        serviceCollection.AddSingleton<object>(instance);

        serviceCollection.TryAddEnumerableInstance(instance);

        Assert.Equal(2, serviceCollection.Count);
        var descriptor = serviceCollection[1];
        Assert.Equal(typeof(Sample), descriptor.ServiceType);
        Assert.Same(instance, descriptor.ImplementationInstance);
    }

    [Fact]
    public void TryAddEnumerableInstance_WhenTheInstanceIsRegisteredAsAKeyedService_AddsIt()
    {
        const string serviceKey = "key";
        var serviceCollection = new ServiceCollection();
        var instance = new Sample("a");
        serviceCollection.AddKeyedSingleton(serviceKey, instance);

        serviceCollection.TryAddEnumerableInstance(instance);

        Assert.Equal(2, serviceCollection.Count);
        var descriptor = serviceCollection[1];
        Assert.False(descriptor.IsKeyedService);
        Assert.Same(instance, descriptor.ImplementationInstance);
    }

    [Fact]
    public void TryAddEnumerableInstance_WhenServiceCollectionIsNull_Throws()
    {
        var instance = new Sample("a");

        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.TryAddEnumerableInstance(null!, instance)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    [Fact]
    public void TryAddEnumerableInstance_WhenInstanceIsNull_Throws()
    {
        var serviceCollection = new ServiceCollection();

        var exception = Assert.Throws<ArgumentNullException>(() =>
            serviceCollection.TryAddEnumerableInstance<Sample>(null!)
        );

        Assert.Equal("instance", exception.ParamName);
    }

    #endregion

    #region TryAddEnumerableInstances Tests

    [Fact]
    public async Task TryAddEnumerableInstances_WhenCalled_RegistersEachInstanceInOrder()
    {
        var serviceCollection = new ServiceCollection();
        var first = new Sample("a");
        var second = new Sample("b");
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        var result = serviceCollection.TryAddEnumerableInstances([first, second]);
        await using var serviceProvider = serviceCollection.BuildServiceProvider(options);
        var services = serviceProvider.GetServices<Sample>();

        Assert.Same(serviceCollection, result);
        Assert.Equal([first, second], services);
    }

    [Fact]
    public void TryAddEnumerableInstances_WhenAnInstanceIsAlreadyRegistered_RegistersItOnce()
    {
        var serviceCollection = new ServiceCollection();
        var first = new Sample("a");
        var second = new Sample("b");
        serviceCollection.TryAddEnumerableInstance(first);

        serviceCollection.TryAddEnumerableInstances([first, second, second]);

        Assert.Equal(2, serviceCollection.Count);
        Assert.Same(second, serviceCollection[1].ImplementationInstance);
    }

    [Fact]
    public void TryAddEnumerableInstances_WhenAnElementIsNull_ThrowsBeforeRegisteringAny()
    {
        var serviceCollection = new ServiceCollection();
        var first = new Sample("a");

        var exception = Assert.Throws<ArgumentException>(() =>
            serviceCollection.TryAddEnumerableInstances<Sample>([first, null!])
        );

        Assert.Equal("instances", exception.ParamName);
        Assert.Empty(serviceCollection);
    }

    [Fact]
    public void TryAddEnumerableInstances_WhenServiceCollectionIsNull_Throws()
    {
        var instance = new Sample("a");

        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.TryAddEnumerableInstances(null!, [instance])
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    [Fact]
    public void TryAddEnumerableInstances_WhenInstancesIsNull_Throws()
    {
        var serviceCollection = new ServiceCollection();

        var exception = Assert.Throws<ArgumentNullException>(() =>
            serviceCollection.TryAddEnumerableInstances<Sample>(null!)
        );

        Assert.Equal("instances", exception.ParamName);
    }

    #endregion

    #region TryAddEnumerableSingleton, TryAddEnumerableScoped and TryAddEnumerableTransient Tests

    // TryAddEnumerableOfLifetime stands in for the three members the region names.

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void TryAddEnumerableOfLifetime_WhenCalled_RegistersTheImplementationWithTheLifetime(
        ServiceLifetime lifetime
    )
    {
        var serviceCollection = new ServiceCollection();

        var result = TryAddEnumerableOfLifetime<IService, FirstService>(
            serviceCollection,
            lifetime
        );

        Assert.Same(serviceCollection, result);
        var descriptor = Assert.Single(serviceCollection);
        Assert.Equal(typeof(IService), descriptor.ServiceType);
        Assert.Equal(typeof(FirstService), descriptor.ImplementationType);
        Assert.Equal(lifetime, descriptor.Lifetime);
        Assert.False(descriptor.IsKeyedService);
    }

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void TryAddEnumerableOfLifetime_WhenCalledTwice_RegistersOnce(ServiceLifetime lifetime)
    {
        var serviceCollection = new ServiceCollection();

        TryAddEnumerableOfLifetime<IService, FirstService>(serviceCollection, lifetime);
        TryAddEnumerableOfLifetime<IService, FirstService>(serviceCollection, lifetime);

        Assert.Single(serviceCollection);
    }

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public async Task TryAddEnumerableOfLifetime_WhenAnotherImplementationIsAdded_ResolvesBoth(
        ServiceLifetime lifetime
    )
    {
        var serviceCollection = new ServiceCollection();
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        TryAddEnumerableOfLifetime<IService, FirstService>(serviceCollection, lifetime);
        TryAddEnumerableOfLifetime<IService, SecondService>(serviceCollection, lifetime);
        await using var serviceProvider = serviceCollection.BuildServiceProvider(options);
        await using var scope = serviceProvider.CreateAsyncScope();
        var services = scope.ServiceProvider.GetServices<IService>();
        var names = services.Select(service => service.Name);

        Assert.Equal(["first", "second"], names);
    }

    // TryAddEnumerable refuses a descriptor whose implementation type is its service type.
    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void TryAddEnumerableOfLifetime_WhenTheImplementationIsTheService_Throws(
        ServiceLifetime lifetime
    )
    {
        var serviceCollection = new ServiceCollection();

        var exception = Assert.Throws<ArgumentException>(() =>
            TryAddEnumerableOfLifetime<FirstService, FirstService>(serviceCollection, lifetime)
        );

        Assert.Equal("descriptor", exception.ParamName);
    }

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void TryAddEnumerableOfLifetime_WhenServiceCollectionIsNull_Throws(
        ServiceLifetime lifetime
    )
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            TryAddEnumerableOfLifetime<IService, FirstService>(null!, lifetime)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    #endregion

    #region TryAddEnumerableKeyedSingleton, TryAddEnumerableKeyedScoped and TryAddEnumerableKeyedTransient Tests

    // TryAddEnumerableKeyedOfLifetime stands in for the three members the region names.

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void TryAddEnumerableKeyedOfLifetime_WhenCalled_RegistersTheImplementationUnderTheKey(
        ServiceLifetime lifetime
    )
    {
        const string serviceKey = "key";
        var serviceCollection = new ServiceCollection();

        var result = TryAddEnumerableKeyedOfLifetime<IService, FirstService>(
            serviceCollection,
            serviceKey,
            lifetime
        );

        Assert.Same(serviceCollection, result);
        var descriptor = Assert.Single(serviceCollection);
        Assert.Equal(typeof(IService), descriptor.ServiceType);
        Assert.Equal(serviceKey, descriptor.ServiceKey);
        Assert.Equal(typeof(FirstService), descriptor.KeyedImplementationType);
        Assert.Equal(lifetime, descriptor.Lifetime);
    }

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void TryAddEnumerableKeyedOfLifetime_WhenCalledTwiceWithTheKey_RegistersOnce(
        ServiceLifetime lifetime
    )
    {
        const string serviceKey = "key";
        var serviceCollection = new ServiceCollection();

        TryAddEnumerableKeyedOfLifetime<IService, FirstService>(
            serviceCollection,
            serviceKey,
            lifetime
        );
        TryAddEnumerableKeyedOfLifetime<IService, FirstService>(
            serviceCollection,
            serviceKey,
            lifetime
        );

        Assert.Single(serviceCollection);
    }

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void TryAddEnumerableKeyedOfLifetime_WhenTheImplementationIsRegisteredUnkeyed_AddsIt(
        ServiceLifetime lifetime
    )
    {
        const string serviceKey = "key";
        var serviceCollection = new ServiceCollection();
        TryAddEnumerableOfLifetime<IService, FirstService>(serviceCollection, lifetime);

        TryAddEnumerableKeyedOfLifetime<IService, FirstService>(
            serviceCollection,
            serviceKey,
            lifetime
        );

        Assert.Equal(2, serviceCollection.Count);
        Assert.Equal(serviceKey, serviceCollection[1].ServiceKey);
    }

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public async Task TryAddEnumerableKeyedOfLifetime_WhenAnotherImplementationIsAdded_ResolvesBoth(
        ServiceLifetime lifetime
    )
    {
        const string serviceKey = "key";
        var serviceCollection = new ServiceCollection();
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        TryAddEnumerableKeyedOfLifetime<IService, FirstService>(
            serviceCollection,
            serviceKey,
            lifetime
        );
        TryAddEnumerableKeyedOfLifetime<IService, SecondService>(
            serviceCollection,
            serviceKey,
            lifetime
        );
        await using var serviceProvider = serviceCollection.BuildServiceProvider(options);
        await using var scope = serviceProvider.CreateAsyncScope();
        var services = scope.ServiceProvider.GetKeyedServices<IService>(serviceKey);
        var names = services.Select(service => service.Name);

        Assert.Equal(["first", "second"], names);
    }

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void TryAddEnumerableKeyedOfLifetime_WhenTheKeyIsNull_RegistersUnkeyed(
        ServiceLifetime lifetime
    )
    {
        var serviceCollection = new ServiceCollection();

        TryAddEnumerableKeyedOfLifetime<IService, FirstService>(serviceCollection, null, lifetime);

        var descriptor = Assert.Single(serviceCollection);
        Assert.False(descriptor.IsKeyedService);
        Assert.Equal(typeof(FirstService), descriptor.ImplementationType);
        Assert.Equal(lifetime, descriptor.Lifetime);
    }

    // TryAddEnumerable refuses a descriptor whose implementation type is its service type.
    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void TryAddEnumerableKeyedOfLifetime_WhenTheImplementationIsTheService_Throws(
        ServiceLifetime lifetime
    )
    {
        const string serviceKey = "key";
        var serviceCollection = new ServiceCollection();

        var exception = Assert.Throws<ArgumentException>(() =>
            TryAddEnumerableKeyedOfLifetime<FirstService, FirstService>(
                serviceCollection,
                serviceKey,
                lifetime
            )
        );

        Assert.Equal("descriptor", exception.ParamName);
    }

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void TryAddEnumerableKeyedOfLifetime_WhenServiceCollectionIsNull_Throws(
        ServiceLifetime lifetime
    )
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            TryAddEnumerableKeyedOfLifetime<IService, FirstService>(null!, "key", lifetime)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    #endregion

    #region NewBuilder Tests

    [Fact]
    public void NewBuilder_WhenServiceCollectionIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.NewBuilder<SharedMarker>(null!)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    [Fact]
    public void NewBuilder_WhenAfterGetOrAddBuilder_Throws()
    {
        var serviceCollection = new ServiceCollection();
        // Registers the marker, so NewBuilder finds it already registered.
        serviceCollection.GetOrAddBuilder<SharedMarker>();

        Assert.Throws<InvalidOperationException>(() =>
            serviceCollection.NewBuilder<SharedMarker>()
        );
    }

    #endregion

    #region GetOrAddBuilder Tests

    [Fact]
    public void GetOrAddBuilder_WhenServiceCollectionIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.GetOrAddBuilder<SharedMarker>(null!)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    [Fact]
    public void GetOrAddBuilder_WhenFirstCall_RegistersTheMarkerOnce()
    {
        var serviceCollection = new ServiceCollection();

        var builder = serviceCollection.GetOrAddBuilder<SharedMarker>();

        Assert.Same(serviceCollection, builder.ServiceCollection);
        Assert.Single(serviceCollection);
        Assert.True(serviceCollection.IsRegistered<SharedMarker>());
    }

    [Fact]
    public void GetOrAddBuilder_WhenSecondCall_DoesNotThrowAndKeepsOneMarker()
    {
        var serviceCollection = new ServiceCollection();
        // Registers the marker, so the second call finds it already registered.
        serviceCollection.GetOrAddBuilder<SharedMarker>();

        var builder = serviceCollection.GetOrAddBuilder<SharedMarker>();

        Assert.Same(serviceCollection, builder.ServiceCollection);
        Assert.Single(serviceCollection);
    }

    #endregion

    private static IServiceCollection TryAddEnumerableOfLifetime<TService, TImplementation>(
        IServiceCollection serviceCollection,
        ServiceLifetime lifetime
    )
        where TService : class
        where TImplementation : class, TService =>
        lifetime switch
        {
            ServiceLifetime.Singleton => serviceCollection.TryAddEnumerableSingleton<
                TService,
                TImplementation
            >(),
            ServiceLifetime.Scoped => serviceCollection.TryAddEnumerableScoped<
                TService,
                TImplementation
            >(),
            ServiceLifetime.Transient => serviceCollection.TryAddEnumerableTransient<
                TService,
                TImplementation
            >(),
            _ => throw new ArgumentOutOfRangeException(nameof(lifetime), lifetime, null),
        };

    private static IServiceCollection TryAddEnumerableKeyedOfLifetime<TService, TImplementation>(
        IServiceCollection serviceCollection,
        object? serviceKey,
        ServiceLifetime lifetime
    )
        where TService : class
        where TImplementation : class, TService =>
        lifetime switch
        {
            ServiceLifetime.Singleton => serviceCollection.TryAddEnumerableKeyedSingleton<
                TService,
                TImplementation
            >(serviceKey),
            ServiceLifetime.Scoped => serviceCollection.TryAddEnumerableKeyedScoped<
                TService,
                TImplementation
            >(serviceKey),
            ServiceLifetime.Transient => serviceCollection.TryAddEnumerableKeyedTransient<
                TService,
                TImplementation
            >(serviceKey),
            _ => throw new ArgumentOutOfRangeException(nameof(lifetime), lifetime, null),
        };

    private readonly struct SharedMarker : IRegistrationMarker<SharedMarker>;

    private sealed record Sample(string Name);

    private interface IService
    {
        string Name { get; }
    }

    private sealed class FirstService : IService
    {
        public string Name => "first";
    }

    private sealed class SecondService : IService
    {
        public string Name => "second";
    }
}
