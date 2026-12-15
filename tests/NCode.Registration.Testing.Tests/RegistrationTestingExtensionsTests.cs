// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace NCode.Registration.Testing.Tests;

public sealed class RegistrationTestingExtensionsTests
{
    #region BuildValidatedProvider Tests

    [Fact]
    public void BuildValidatedProvider_WhenADependencyIsMissing_Throws()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddSingleton<Consumer>();

        Assert.Throws<AggregateException>(serviceCollection.BuildValidatedProvider);
    }

    [Fact]
    public async Task BuildServiceProvider_WhenADependencyIsMissing_Builds()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddSingleton<Consumer>();

        await using var serviceProvider = serviceCollection.BuildServiceProvider();

        Assert.NotNull(serviceProvider);
    }

    [Fact]
    public async Task BuildValidatedProvider_WhenTheRootResolvesAScopedService_Throws()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddScoped<Dependency>();

        await using var serviceProvider = serviceCollection.BuildValidatedProvider();

        Assert.Throws<InvalidOperationException>(serviceProvider.GetRequiredService<Dependency>);
    }

    [Fact]
    public async Task BuildServiceProvider_WhenTheRootResolvesAScopedService_Resolves()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddScoped<Dependency>();

        await using var serviceProvider = serviceCollection.BuildServiceProvider();
        var dependency = serviceProvider.GetRequiredService<Dependency>();

        Assert.NotNull(dependency);
    }

    [Fact]
    public async Task BuildValidatedProvider_WhenEveryDependencyIsRegistered_Resolves()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddSingleton<Dependency>();
        serviceCollection.AddSingleton<Consumer>();

        await using var serviceProvider = serviceCollection.BuildValidatedProvider();
        var consumer = serviceProvider.GetRequiredService<Consumer>();

        Assert.NotNull(consumer.Dependency);
    }

    [Fact]
    public void BuildValidatedProvider_WhenServiceCollectionIsNull_Throws()
    {
        IServiceCollection serviceCollection = null!;

        var exception = Assert.Throws<ArgumentNullException>(
            serviceCollection.BuildValidatedProvider
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    #endregion

    private sealed class Dependency;

    private sealed class Consumer(Dependency dependency)
    {
        public Dependency Dependency { get; } = dependency;
    }
}
