// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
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
    public async Task BuildValidatedProvider_WhenTheRootResolvesAScopedService_Throws()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddScoped<Dependency>();

        await using var serviceProvider = serviceCollection.BuildValidatedProvider();

        Assert.Throws<InvalidOperationException>(serviceProvider.GetRequiredService<Dependency>);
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

    #region BuildServiceProvider Tests

    // Controls for the BuildValidatedProvider tests: without validation, the same registrations build and the scoped
    // service resolves from the root, so each failure those tests assert comes from the validation alone.
    [Fact]
    public async Task BuildServiceProvider_WhenADependencyIsMissing_ThrowsOnlyWhenResolved()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddSingleton<Consumer>();

        await using var serviceProvider = serviceCollection.BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(serviceProvider.GetRequiredService<Consumer>);
    }

    [Fact]
    public async Task BuildServiceProvider_WhenTheRootResolvesAScopedService_Resolves()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddScoped<Dependency>();

        await using var serviceProvider = serviceCollection.BuildServiceProvider();

        var exception = Record.Exception(serviceProvider.GetRequiredService<Dependency>);

        Assert.Null(exception);
    }

    #endregion

    #region ValidateStartup Tests

    [Fact]
    public async Task ValidateStartup_WhenStrictBindingRejectsAKey_Throws()
    {
        var serviceCollection = new ServiceCollection();
        var data = new Dictionary<string, string?> { ["Queue:Capcity"] = "500" };
        var section = CreateQueueSection(data);
        serviceCollection.AddStrictOptions<QueueOptions>(section);

        await using var serviceProvider = serviceCollection.BuildValidatedProvider();

        var exception = Assert.Throws<InvalidOperationException>(serviceProvider.ValidateStartup);
        Assert.Contains("- 'Queue:Capcity': ", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ValidateStartup_WhenAnOptionFailsItsValidator_Throws()
    {
        const string failureMessage = "Capacity must be positive.";
        var serviceCollection = new ServiceCollection();
        serviceCollection
            .AddOptions<QueueOptions>()
            .Validate(options => options.Capacity > 0, failureMessage)
            .ValidateOnStart();

        await using var serviceProvider = serviceCollection.BuildValidatedProvider();

        var exception = Assert.Throws<OptionsValidationException>(serviceProvider.ValidateStartup);
        var failure = Assert.Single(exception.Failures);
        Assert.Equal(failureMessage, failure);
    }

    [Fact]
    public async Task ValidateStartup_WhenEveryKeyBinds_DoesNotThrow()
    {
        var serviceCollection = new ServiceCollection();
        var data = new Dictionary<string, string?> { ["Queue:Capacity"] = "500" };
        var section = CreateQueueSection(data);
        serviceCollection.AddStrictOptions<QueueOptions>(section);

        await using var serviceProvider = serviceCollection.BuildValidatedProvider();
        serviceProvider.ValidateStartup();

        var options = serviceProvider.GetRequiredService<IOptions<QueueOptions>>();
        Assert.Equal(500, options.Value.Capacity);
    }

    [Fact]
    public async Task ValidateStartup_WhenNoOptionValidatesOnStart_DoesNothing()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddOptions<QueueOptions>();

        await using var serviceProvider = serviceCollection.BuildValidatedProvider();
        var startupValidator = serviceProvider.GetService<IStartupValidator>();
        Assert.Null(startupValidator);

        serviceProvider.ValidateStartup();
    }

    [Fact]
    public void ValidateStartup_WhenServiceProviderIsNull_Throws()
    {
        IServiceProvider serviceProvider = null!;

        var exception = Assert.Throws<ArgumentNullException>(serviceProvider.ValidateStartup);

        Assert.Equal("serviceProvider", exception.ParamName);
    }

    #endregion

    #region GetRejectedKeys Tests

    [Fact]
    public async Task GetRejectedKeys_WhenAFailedStartListsTwoKeys_ReturnsBoth()
    {
        var serviceCollection = new ServiceCollection();
        var data = new Dictionary<string, string?>
        {
            ["Queue:Size"] = "500",
            ["Queue:Capcity"] = "10",
        };
        var section = CreateQueueSection(data);
        serviceCollection.AddStrictOptions<QueueOptions>(section);
        await using var serviceProvider = serviceCollection.BuildValidatedProvider();
        var exception = Assert.Throws<InvalidOperationException>(serviceProvider.ValidateStartup);

        var rejectedKeys = exception.GetRejectedKeys();

        RejectedKey[] expected =
        [
            new("Queue:Capcity", "no property of QueueOptions takes this key"),
            new("Queue:Size", "no property of QueueOptions takes this key"),
        ];
        Assert.Equal(expected, rejectedKeys);
    }

    [Fact]
    public void GetRejectedKeys_WhenUnknownChildrenAreRejected_ReturnsNoReason()
    {
        var data = new Dictionary<string, string?>
        {
            ["Queue:Capacity"] = "500",
            ["Queue:Size"] = "10",
        };
        var section = CreateQueueSection(data);
        var exception = Assert.Throws<InvalidOperationException>(Act);

        var rejectedKeys = exception.GetRejectedKeys();

        var rejectedKey = Assert.Single(rejectedKeys);
        var expected = new RejectedKey("Queue:Size", null);
        Assert.Equal(expected, rejectedKey);

        void Act() => section.ThrowOnUnknownChildren(["Capacity"]);
    }

    [Fact]
    public void GetRejectedKeys_WhenAnAggregateHoldsExceptions_ReadsEachInOrder()
    {
        var first = new InvalidOperationException("Header:\n- 'B:Key'");
        var second = new InvalidOperationException("Header:\n- 'A:Key': no property of A");
        var exception = new AggregateException(first, second);

        var rejectedKeys = exception.GetRejectedKeys();

        RejectedKey[] expected = [new("B:Key", null), new("A:Key", "no property of A")];
        Assert.Equal(expected, rejectedKeys);
    }

    [Fact]
    public void GetRejectedKeys_WhenAnAggregateHoldsAnAggregate_ReadsItsExceptions()
    {
        var inner = new InvalidOperationException("Header:\n- 'A:Key'");
        var nested = new AggregateException(inner);
        var exception = new AggregateException(nested);

        var rejectedKeys = exception.GetRejectedKeys();

        var rejectedKey = Assert.Single(rejectedKeys);
        var expected = new RejectedKey("A:Key", null);
        Assert.Equal(expected, rejectedKey);
    }

    [Fact]
    public void GetRejectedKeys_WhenLinesEndWithCarriageReturns_ReadsEachLine()
    {
        var exception = new InvalidOperationException("Header:\r\n- 'A:Key': reason\r\n- 'B:Key'");

        var rejectedKeys = exception.GetRejectedKeys();

        RejectedKey[] expected = [new("A:Key", "reason"), new("B:Key", null)];
        Assert.Equal(expected, rejectedKeys);
    }

    [Fact]
    public void GetRejectedKeys_WhenAPathHoldsAQuote_ReadsTheWholePath()
    {
        var exception = new InvalidOperationException("Header:\n- 'It's': reason\n- 'O'Brien'");

        var rejectedKeys = exception.GetRejectedKeys();

        RejectedKey[] expected = [new("It's", "reason"), new("O'Brien", null)];
        Assert.Equal(expected, rejectedKeys);
    }

    [Fact]
    public void GetRejectedKeys_WhenAReasonHoldsAQuotedColon_ReadsTheShortestPath()
    {
        var exception = new InvalidOperationException("Header:\n- 'A:Key': one 'two': three");

        var rejectedKeys = exception.GetRejectedKeys();

        var rejectedKey = Assert.Single(rejectedKeys);
        var expected = new RejectedKey("A:Key", "one 'two': three");
        Assert.Equal(expected, rejectedKey);
    }

    [Fact]
    public void GetRejectedKeys_WhenTheMessageListsNoKey_Throws()
    {
        var exception = new InvalidOperationException("- Queue:Capcity: not quoted");

        var argumentException = Assert.Throws<ArgumentException>(exception.GetRejectedKeys);

        Assert.Equal("exception", argumentException.ParamName);
    }

    [Fact]
    public void GetRejectedKeys_WhenTheMessageListsNoKey_QuotesNothingFromIt()
    {
        var exception = new InvalidOperationException("- Queue:Capcity: not quoted");

        var argumentException = Assert.Throws<ArgumentException>(exception.GetRejectedKeys);

        Assert.DoesNotContain("Capcity", argumentException.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GetRejectedKeys_WhenOnlyAnInnerExceptionListsAKey_Throws()
    {
        var inner = new InvalidOperationException("Header:\n- 'A:Key'");
        var exception = new InvalidOperationException("Outer", inner);

        var argumentException = Assert.Throws<ArgumentException>(exception.GetRejectedKeys);

        Assert.Equal("exception", argumentException.ParamName);
    }

    [Fact]
    public void GetRejectedKeys_WhenExceptionIsNull_Throws()
    {
        Exception exception = null!;

        var argumentException = Assert.Throws<ArgumentNullException>(exception.GetRejectedKeys);

        Assert.Equal("exception", argumentException.ParamName);
    }

    #endregion

    private static IConfigurationSection CreateQueueSection(Dictionary<string, string?> data)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        return configuration.GetSection("Queue");
    }

    private sealed class QueueOptions
    {
        public int Capacity { get; set; }
    }

    private sealed class Dependency;

    private sealed class Consumer(Dependency dependency)
    {
        public Dependency Dependency { get; } = dependency;
    }
}
