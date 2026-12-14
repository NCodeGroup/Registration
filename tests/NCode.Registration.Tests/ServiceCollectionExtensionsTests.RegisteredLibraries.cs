// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace NCode.Registration.Tests;

// The tests of the members that tell which libraries a collection registers (ADR-1012).
public sealed partial class ServiceCollectionExtensionsTests
{
    #region GetRegistrationMarkers Tests

    [Fact]
    public void GetRegistrationMarkers_WhenServiceCollectionIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.GetRegistrationMarkers(null!)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    [Fact]
    public void GetRegistrationMarkers_WhenMarkersAreRegistered_ListsThemInTheOrderTheyWereRegistered()
    {
        var serviceCollection = new ServiceCollection();
        // Registers OtherMarker first, so the order isn't the alphabetical one.
        _ = serviceCollection.AddRegistrationMarker<OtherMarker>();
        _ = serviceCollection.AddRegistrationMarker<SharedMarker>();

        var markerTypes = serviceCollection.GetRegistrationMarkers();

        Assert.Equal([typeof(OtherMarker), typeof(SharedMarker)], markerTypes);
    }

    [Fact]
    public void GetRegistrationMarkers_WhenTheMarkerIsShared_ListsIt()
    {
        var serviceCollection = new ServiceCollection();
        // The first call registers the shared marker, and the second shares it.
        _ = serviceCollection.GetOrAddBuilder<SharedMarker>();
        _ = serviceCollection.GetOrAddBuilder<SharedMarker>();

        var markerTypes = serviceCollection.GetRegistrationMarkers();

        Assert.Equal([typeof(SharedMarker)], markerTypes);
    }

    [Fact]
    public void GetRegistrationMarkers_WhenTheMarkerIsRegisteredTwice_ListsItOnce()
    {
        var serviceCollection = new ServiceCollection();
        var marker = new SharedMarker();
        // Registers the marker twice by hand, which AddRegistrationMarker refuses.
        _ = serviceCollection.AddSingleton<IRegistrationMarker<SharedMarker>>(marker);
        _ = serviceCollection.AddSingleton<IRegistrationMarker<SharedMarker>>(marker);

        var markerTypes = serviceCollection.GetRegistrationMarkers();

        Assert.Equal([typeof(SharedMarker)], markerTypes);
    }

    [Fact]
    public void GetRegistrationMarkers_WhenNoMarkerIsRegistered_ReturnsAnEmptyList()
    {
        var serviceCollection = new ServiceCollection();

        var markerTypes = serviceCollection.GetRegistrationMarkers();

        Assert.Empty(markerTypes);
    }

    [Fact]
    public void GetRegistrationMarkers_WhenAnotherServiceTypeHoldsTheMarkerInstance_ReturnsAnEmptyList()
    {
        var serviceCollection = new ServiceCollection();
        var marker = new SharedMarker();
        // Registers the marker instance as an object, not as its marker interface.
        _ = serviceCollection.AddSingleton<object>(marker);

        var markerTypes = serviceCollection.GetRegistrationMarkers();

        Assert.Empty(markerTypes);
    }

    [Fact]
    public void GetRegistrationMarkers_WhenAnotherGenericServiceTypeIsRegistered_ReturnsAnEmptyList()
    {
        const string text = "text";
        var serviceCollection = new ServiceCollection();
        // Registers a generic service type whose definition isn't the marker interface.
        _ = serviceCollection.AddSingleton<IEquatable<string>>(text);

        var markerTypes = serviceCollection.GetRegistrationMarkers();

        Assert.Empty(markerTypes);
    }

    [Fact]
    public void GetRegistrationMarkers_WhenTheMarkerIsRegisteredKeyed_ReturnsAnEmptyList()
    {
        const string serviceKey = "key";
        var serviceCollection = new ServiceCollection();
        var marker = new SharedMarker();
        // Registers the marker under a key only.
        _ = serviceCollection.AddKeyedSingleton<IRegistrationMarker<SharedMarker>>(
            serviceKey,
            marker
        );

        var markerTypes = serviceCollection.GetRegistrationMarkers();

        Assert.Empty(markerTypes);
    }

    [Fact]
    public void GetRegistrationMarkers_WhenTheMarkerInterfaceIsRegisteredOpen_ReturnsAnEmptyList()
    {
        IServiceCollection serviceCollection = new ServiceCollection();
        var descriptor = new ServiceDescriptor(
            typeof(IRegistrationMarker<>),
            typeof(OpenMarker<>),
            ServiceLifetime.Singleton
        );
        // Registers the open marker interface, which has no type argument to list.
        serviceCollection.Add(descriptor);

        var markerTypes = serviceCollection.GetRegistrationMarkers();

        Assert.Empty(markerTypes);
    }

    #endregion

    #region GetBuilder Tests

    [Fact]
    public void GetBuilder_WhenServiceCollectionIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.GetBuilder<SharedMarker>(null!)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    [Fact]
    public void GetBuilder_WhenTheMarkerIsRegistered_ReturnsABuilderOverTheCollection()
    {
        var serviceCollection = new ServiceCollection();
        // Registers the marker the test asks for.
        _ = serviceCollection.NewBuilder<SharedMarker>();

        var builder = serviceCollection.GetBuilder<SharedMarker>();

        Assert.Same(serviceCollection, builder.ServiceCollection);
    }

    [Fact]
    public void GetBuilder_WhenTheMarkerIsRegistered_KeepsOneMarker()
    {
        var serviceCollection = new ServiceCollection();
        // Registers the marker the test asks for.
        _ = serviceCollection.NewBuilder<SharedMarker>();

        // Only what the call does to the collection matters here, not the builder it returns.
        _ = serviceCollection.GetBuilder<SharedMarker>();

        Assert.Single(serviceCollection);
    }

    [Fact]
    public void GetBuilder_WhenTheMarkerIsShared_ReturnsABuilderOverTheCollection()
    {
        var serviceCollection = new ServiceCollection();
        // Registers the shared marker.
        _ = serviceCollection.GetOrAddBuilder<SharedMarker>();

        var builder = serviceCollection.GetBuilder<SharedMarker>();

        Assert.Same(serviceCollection, builder.ServiceCollection);
    }

    [Fact]
    public void GetBuilder_WhenTheMarkerIsAbsent_ThrowsNamingTheMarker()
    {
        const string expected =
            "Services for 'NCode.Registration.Tests.ServiceCollectionExtensionsTests+AbsentMarker' have not been registered.";
        var serviceCollection = new ServiceCollection();
        // Registers a marker other than the one the test asks for.
        _ = serviceCollection.NewBuilder<SharedMarker>();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            serviceCollection.GetBuilder<AbsentMarker>()
        );

        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void GetBuilder_WhenTheMarkerIsRegisteredKeyed_ThrowsInvalidOperationException()
    {
        const string serviceKey = "key";
        var serviceCollection = new ServiceCollection();
        var marker = new SharedMarker();
        // Registers the marker under a key only.
        _ = serviceCollection.AddKeyedSingleton<IRegistrationMarker<SharedMarker>>(
            serviceKey,
            marker
        );

        Assert.Throws<InvalidOperationException>(() =>
            serviceCollection.GetBuilder<SharedMarker>()
        );
    }

    #endregion

    /// <summary>
    /// The marker the tests ask for without registering it.
    /// </summary>
    private readonly struct AbsentMarker : IRegistrationMarker<AbsentMarker>;

    /// <summary>
    /// A marker the tests register besides <see cref="SharedMarker"/>.
    /// </summary>
    private readonly struct OtherMarker : IRegistrationMarker<OtherMarker>;

    /// <summary>
    /// A generic marker whose open form the test registers as the marker interface's service type.
    /// </summary>
    private readonly struct OpenMarker<T> : IRegistrationMarker<OpenMarker<T>>;
}
