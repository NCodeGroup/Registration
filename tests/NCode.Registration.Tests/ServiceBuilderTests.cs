// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace NCode.Registration.Tests;

public sealed class ServiceBuilderTests
{
    private readonly struct FirstMarker : IRegistrationMarker<FirstMarker>;

    private readonly struct SecondMarker : IRegistrationMarker<SecondMarker>;

    #region Constructor Tests

    [Fact]
    public void Constructor_WhenServiceCollectionIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            new ServiceBuilder<FirstMarker>(null!)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    [Fact]
    public void Constructor_WhenMarkerIsNotRegistered_RegistersTheMarker()
    {
        var serviceCollection = new ServiceCollection();

        var builder = new ServiceBuilder<FirstMarker>(serviceCollection);

        Assert.Same(serviceCollection, builder.ServiceCollection);
        var descriptor = Assert.Single(serviceCollection);
        Assert.Equal(typeof(IRegistrationMarker<FirstMarker>), descriptor.ServiceType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void Constructor_WhenMarkerIsAlreadyRegistered_Throws()
    {
        var serviceCollection = new ServiceCollection();
        // Registers the marker, so the second constructor call finds it already registered.
        _ = new ServiceBuilder<FirstMarker>(serviceCollection);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            new ServiceBuilder<FirstMarker>(serviceCollection)
        );

        Assert.Equal(
            $"Services for '{typeof(FirstMarker).FullName}' have already been registered.",
            exception.Message
        );
    }

    #endregion

    #region NewBuilder Tests

    [Fact]
    public void NewBuilder_WhenCalledOnABuilder_RegistersTheNewMarkerInTheSameCollection()
    {
        var serviceCollection = new ServiceCollection();
        var builder = new ServiceBuilder<FirstMarker>(serviceCollection);

        var newBuilder = builder.NewBuilder<SecondMarker>();

        Assert.Same(serviceCollection, newBuilder.ServiceCollection);
        Assert.True(serviceCollection.IsRegistered<FirstMarker>());
        Assert.True(serviceCollection.IsRegistered<SecondMarker>());
        Assert.Equal(2, serviceCollection.Count);
    }

    #endregion
}
