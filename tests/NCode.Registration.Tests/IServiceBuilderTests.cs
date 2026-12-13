// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace NCode.Registration.Tests;

/// <summary>
/// Tests the default body of <see cref="IServiceBuilder.NewBuilder{TNewMarker}"/>, through a builder that implements
/// only <see cref="IServiceBuilder.ServiceCollection"/>.
/// </summary>
public sealed class IServiceBuilderTests
{
    /// <summary>
    /// The marker of the builder the wrapper wraps.
    /// </summary>
    private readonly struct InnerMarker : IRegistrationMarker<InnerMarker>;

    /// <summary>
    /// The marker of the builder the default body creates.
    /// </summary>
    private readonly struct NewMarker : IRegistrationMarker<NewMarker>;

    /// <summary>
    /// A group builder that wraps another builder and implements only
    /// <see cref="IServiceBuilder.ServiceCollection"/>, so its <c>NewBuilder</c> is the interface's default body.
    /// </summary>
    /// <param name="inner">The builder this one wraps.</param>
    private sealed class WrappingBuilder(IServiceBuilder inner) : IServiceBuilder
    {
        /// <summary>
        /// Gets the collection of the wrapped builder.
        /// </summary>
        public IServiceCollection ServiceCollection { get; } = inner.ServiceCollection;
    }

    #region NewBuilder Tests

    [Fact]
    public void NewBuilder_WhenOnlyServiceCollectionIsImplemented_ReturnsABuilderOverTheSameCollection()
    {
        var serviceCollection = new ServiceCollection();
        var inner = new ServiceBuilder<InnerMarker>(serviceCollection);
        IServiceBuilder wrapper = new WrappingBuilder(inner);

        var newBuilder = wrapper.NewBuilder<NewMarker>();

        Assert.Same(serviceCollection, newBuilder.ServiceCollection);
    }

    [Fact]
    public void NewBuilder_WhenOnlyServiceCollectionIsImplemented_RegistersTheNewMarker()
    {
        var serviceCollection = new ServiceCollection();
        var inner = new ServiceBuilder<InnerMarker>(serviceCollection);
        IServiceBuilder wrapper = new WrappingBuilder(inner);

        // Registers the NewMarker marker, which the assertions below read.
        _ = wrapper.NewBuilder<NewMarker>();

        var registered = serviceCollection.IsRegistered<NewMarker>();
        Assert.True(registered);
        Assert.Equal(2, serviceCollection.Count);
    }

    [Fact]
    public void NewBuilder_WhenOnlyServiceCollectionIsImplementedAndTheMarkerIsRegistered_Throws()
    {
        var serviceCollection = new ServiceCollection();
        var inner = new ServiceBuilder<InnerMarker>(serviceCollection);
        IServiceBuilder wrapper = new WrappingBuilder(inner);

        // Registers the marker, so the second call finds it already registered.
        _ = wrapper.NewBuilder<NewMarker>();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            wrapper.NewBuilder<NewMarker>()
        );

        Assert.Equal(
            $"Services for '{typeof(NewMarker).FullName}' have already been registered.",
            exception.Message
        );
    }

    #endregion
}
