// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace NCode.Registration.Tests;

public sealed class ServiceBuilderTests
{
    private readonly struct FirstMarker : IRegistrationMarker<FirstMarker>;

    private readonly struct SecondMarker : IRegistrationMarker<SecondMarker>;

    /// <summary>
    /// The marker of the builder a test creates from a derived builder.
    /// </summary>
    private readonly struct ThirdMarker : IRegistrationMarker<ThirdMarker>;

    /// <summary>
    /// A composition root's builder: it derives from <see cref="ServiceBuilder{TMarker}"/> and adds the builder of its
    /// prerequisite as a member of its own.
    /// </summary>
    private sealed class CompositionRootBuilder : ServiceBuilder<FirstMarker>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CompositionRootBuilder"/> class: the base constructor registers
        /// the <see cref="FirstMarker"/> marker, then this one registers the prerequisite.
        /// </summary>
        /// <param name="serviceCollection">The collection the builder configures.</param>
        public CompositionRootBuilder(IServiceCollection serviceCollection)
            : base(serviceCollection)
        {
            PrerequisiteBuilder = NewBuilder<SecondMarker>();
        }

        /// <summary>
        /// Gets the builder of the prerequisite the constructor registers.
        /// </summary>
        public IServiceBuilder<SecondMarker> PrerequisiteBuilder { get; }
    }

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

    [Fact]
    public void Constructor_WhenCalledFromADerivedBuilder_RegistersTheMarkerOnce()
    {
        var serviceCollection = new ServiceCollection();

        // The base constructor registers the marker, which the assertion below counts.
        _ = new CompositionRootBuilder(serviceCollection);

        Assert.Single(serviceCollection, descriptor =>
            descriptor.ServiceType == typeof(IRegistrationMarker<FirstMarker>)
        );
    }

    [Fact]
    public void Constructor_WhenADerivedBuilderCreatesAPrerequisite_SharesTheCollection()
    {
        var serviceCollection = new ServiceCollection();

        var builder = new CompositionRootBuilder(serviceCollection);

        var prerequisiteCollection = builder.PrerequisiteBuilder.ServiceCollection;
        Assert.Same(serviceCollection, prerequisiteCollection);
        var registered = serviceCollection.IsRegistered<SecondMarker>();
        Assert.True(registered);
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

    [Fact]
    public void NewBuilder_WhenCalledOnADerivedBuilder_ReturnsABuilderOverTheSameCollection()
    {
        var serviceCollection = new ServiceCollection();
        var builder = new CompositionRootBuilder(serviceCollection);

        var newBuilder = builder.NewBuilder<ThirdMarker>();

        Assert.Same(serviceCollection, newBuilder.ServiceCollection);
        var registered = serviceCollection.IsRegistered<ThirdMarker>();
        Assert.True(registered);
    }

    #endregion
}
