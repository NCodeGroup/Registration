// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace NCode.Registration.Tests;

public sealed class ServiceProviderExtensionsTests
{
    #region IsRegistered Tests

    [Fact]
    public void IsRegistered_WhenServiceProviderIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceProviderExtensions.IsRegistered<PresentMarker>(null!)
        );

        Assert.Equal("serviceProvider", exception.ParamName);
    }

    [Fact]
    public async Task IsRegistered_WhenTheMarkerIsRegistered_ReturnsTrue()
    {
        var serviceCollection = new ServiceCollection();
        // Registers the marker the test asks for.
        _ = serviceCollection.AddRegistrationMarker<PresentMarker>();
        await using var serviceProvider = serviceCollection.BuildServiceProvider();

        var isRegistered = serviceProvider.IsRegistered<PresentMarker>();

        Assert.True(isRegistered, "IsRegistered misses a registered marker");
    }

    [Fact]
    public async Task IsRegistered_WhenTheMarkerIsAbsent_ReturnsFalse()
    {
        var serviceCollection = new ServiceCollection();
        // Registers a marker other than the one the test asks for.
        _ = serviceCollection.AddRegistrationMarker<PresentMarker>();
        await using var serviceProvider = serviceCollection.BuildServiceProvider();

        var isRegistered = serviceProvider.IsRegistered<AbsentMarker>();

        Assert.False(isRegistered, "IsRegistered counts a marker no one registered");
    }

    [Fact]
    public async Task IsRegistered_WhenTheMarkerIsRegisteredKeyed_ReturnsFalse()
    {
        const string serviceKey = "key";
        var serviceCollection = new ServiceCollection();
        var marker = new PresentMarker();
        // Registers the marker under a key only.
        _ = serviceCollection.AddKeyedSingleton<IRegistrationMarker<PresentMarker>>(
            serviceKey,
            marker
        );
        await using var serviceProvider = serviceCollection.BuildServiceProvider();

        var isRegistered = serviceProvider.IsRegistered<PresentMarker>();

        Assert.False(isRegistered, "IsRegistered counts a keyed registration marker");
    }

    [Fact]
    public async Task IsRegistered_WhenTheMarkerIsShared_ReturnsTrue()
    {
        var serviceCollection = new ServiceCollection();
        // The first call registers the shared marker, and the second shares it.
        _ = serviceCollection.GetOrAddBuilder<PresentMarker>();
        _ = serviceCollection.GetOrAddBuilder<PresentMarker>();
        await using var serviceProvider = serviceCollection.BuildServiceProvider();

        var isRegistered = serviceProvider.IsRegistered<PresentMarker>();

        Assert.True(isRegistered, "IsRegistered misses a shared marker");
    }

    #endregion

    /// <summary>
    /// The marker the tests register and ask for.
    /// </summary>
    private readonly struct PresentMarker : IRegistrationMarker<PresentMarker>;

    /// <summary>
    /// The marker the tests ask for without registering it.
    /// </summary>
    private readonly struct AbsentMarker : IRegistrationMarker<AbsentMarker>;
}
