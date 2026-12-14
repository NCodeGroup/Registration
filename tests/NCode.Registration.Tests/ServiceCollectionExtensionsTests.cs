// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NCode.Registration.Logging;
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

    #region AddStrictOptions Tests

    [Fact]
    public void AddStrictOptions_WhenServiceCollectionIsNull_Throws()
    {
        var section = CreateOptionsConfiguration([]).GetSection("Strict");

        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.AddStrictOptions<StrictOptions>(null!, section)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    [Fact]
    public void AddStrictOptions_WhenNamedAndServiceCollectionIsNull_Throws()
    {
        var section = CreateOptionsConfiguration([]).GetSection("Strict");

        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.AddStrictOptions<StrictOptions>(null!, "orders", section)
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    [Fact]
    public void AddStrictOptions_WhenNameIsNull_Throws()
    {
        var serviceCollection = new ServiceCollection();
        var section = CreateOptionsConfiguration([]).GetSection("Strict");

        var exception = Assert.Throws<ArgumentNullException>(() =>
            serviceCollection.AddStrictOptions<StrictOptions>(null!, section)
        );

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void AddStrictOptions_WhenSectionIsNull_Throws()
    {
        var serviceCollection = new ServiceCollection();

        var exception = Assert.Throws<ArgumentNullException>(() =>
            serviceCollection.AddStrictOptions<StrictOptions>("orders", null!)
        );

        Assert.Equal("section", exception.ParamName);
    }

    [Fact]
    public async Task AddStrictOptions_WhenAKeyMapsToNothing_StopsTheHostAtStart()
    {
        var settings = new HostApplicationBuilderSettings();
        var builder = Host.CreateEmptyApplicationBuilder(settings);
        var data = new Dictionary<string, string?> { ["Strict:Nmae"] = "acme" };
        builder.Configuration.AddInMemoryCollection(data);
        var section = builder.Configuration.GetSection("Strict");
        builder.Services.AddStrictOptions<StrictOptions>(section);
        using var host = builder.Build();
        var cancellationToken = TestContext.Current.CancellationToken;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            host.StartAsync(cancellationToken)
        );

        Assert.Contains(
            "- 'Strict:Nmae': no property of StrictOptions takes this key",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public async Task AddStrictOptions_WhenAValueCannotBeConverted_StopsTheHostWithoutTheValue()
    {
        var settings = new HostApplicationBuilderSettings();
        var builder = Host.CreateEmptyApplicationBuilder(settings);
        var data = new Dictionary<string, string?> { ["Strict:Port"] = "secret-port" };
        builder.Configuration.AddInMemoryCollection(data);
        var section = builder.Configuration.GetSection("Strict");
        builder.Services.AddStrictOptions<StrictOptions>(section);
        using var host = builder.Build();
        var cancellationToken = TestContext.Current.CancellationToken;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            host.StartAsync(cancellationToken)
        );

        var text = exception.ToString();
        Assert.DoesNotContain("secret-port", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AddStrictOptions_WhenTheReloadBinds_ReachesTheOptionsMonitor()
    {
        var configuration = CreateOptionsConfiguration(new() { ["Strict:Name"] = "acme" });
        var section = configuration.GetSection("Strict");
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddStrictOptions<StrictOptions>(section);
        await using var serviceProvider = BuildServiceProvider(serviceCollection);
        var monitor = serviceProvider.GetRequiredService<IOptionsMonitor<StrictOptions>>();
        var before = monitor.CurrentValue;

        configuration["Strict:Name"] = "contoso";
        configuration.Reload();

        var after = monitor.CurrentValue;
        Assert.Equal("acme", before.Name);
        Assert.Equal("contoso", after.Name);
    }

    [Fact]
    public async Task AddStrictOptions_WhenTheReloadDoesNotBind_LogsTheFailureAtError()
    {
        var configuration = CreateOptionsConfiguration(new() { ["Strict:Name"] = "acme" });
        var section = configuration.GetSection("Strict");
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddLogging(logging => logging.AddFakeLogging());
        serviceCollection.AddStrictOptions<StrictOptions>(section);
        await using var serviceProvider = BuildServiceProvider(serviceCollection);
        // Resolving the monitor creates the change token source, which follows the configuration's reloads.
        _ = serviceProvider.GetRequiredService<IOptionsMonitor<StrictOptions>>();
        var collector = serviceProvider.GetFakeLogCollector();

        configuration["Strict:Nmae"] = "contoso";
        configuration.Reload();

        var records = collector.GetSnapshot();
        var record = Assert.Single(records);
        Assert.Equal(LogLevel.Error, record.Level);
        Assert.Equal("NCode.Registration.StrictOptions", record.Category);
        Assert.Equal(EventIds.StrictOptionsReloadFailed, record.Id.Id);
        Assert.IsType<InvalidOperationException>(record.Exception);
    }

    [Fact]
    public async Task AddStrictOptions_WhenTheReloadedValueCannotBeConverted_LogsTheFailureWithoutTheValue()
    {
        var configuration = CreateOptionsConfiguration(new() { ["Strict:Name"] = "acme" });
        var section = configuration.GetSection("Strict");
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddLogging(logging => logging.AddFakeLogging());
        serviceCollection.AddStrictOptions<StrictOptions>(section);
        await using var serviceProvider = BuildServiceProvider(serviceCollection);
        // Resolving the monitor creates the change token source, which follows the configuration's reloads.
        _ = serviceProvider.GetRequiredService<IOptionsMonitor<StrictOptions>>();
        var collector = serviceProvider.GetFakeLogCollector();

        configuration["Strict:Port"] = "secret-port";
        configuration.Reload();

        var records = collector.GetSnapshot();
        var record = Assert.Single(records);
        Assert.Equal(LogLevel.Error, record.Level);
        Assert.Equal(EventIds.StrictOptionsReloadFailed, record.Id.Id);
        var exception = Assert.IsType<InvalidOperationException>(record.Exception);
        var text = exception.ToString();
        Assert.DoesNotContain("secret-port", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AddStrictOptions_WhenTheReloadDoesNotBindWithoutLogging_KeepsThePreviousValues()
    {
        var configuration = CreateOptionsConfiguration(new() { ["Strict:Name"] = "acme" });
        var section = configuration.GetSection("Strict");
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddStrictOptions<StrictOptions>(section);
        await using var serviceProvider = BuildServiceProvider(serviceCollection);
        var monitor = serviceProvider.GetRequiredService<IOptionsMonitor<StrictOptions>>();
        var before = monitor.CurrentValue;
        var loggerFactory = serviceProvider.GetService<ILoggerFactory>();
        Assert.Null(loggerFactory);

        configuration["Strict:Nmae"] = "contoso";
        configuration.Reload();

        var after = monitor.CurrentValue;
        Assert.Same(before, after);
    }

    [Fact]
    public async Task AddStrictOptions_WhenTheReloadFailsAValidator_KeepsThePreviousValues()
    {
        var configuration = CreateOptionsConfiguration(new() { ["Strict:Name"] = "acme" });
        var section = configuration.GetSection("Strict");
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddStrictOptions<StrictOptions>(section);
        serviceCollection.AddOptionsValidator<StrictOptions, StrictOptionsValidator>();
        await using var serviceProvider = BuildServiceProvider(serviceCollection);
        var monitor = serviceProvider.GetRequiredService<IOptionsMonitor<StrictOptions>>();
        var before = monitor.CurrentValue;

        configuration["Strict:Name"] = "";
        configuration.Reload();

        var after = monitor.CurrentValue;
        Assert.Same(before, after);
    }

    [Fact]
    public void AddStrictOptions_WhenNamed_ReturnsTheBuilderForTheName()
    {
        var section = CreateOptionsConfiguration([]).GetSection("Strict");
        var serviceCollection = new ServiceCollection();

        var optionsBuilder = serviceCollection.AddStrictOptions<StrictOptions>("orders", section);

        Assert.Equal("orders", optionsBuilder.Name);
    }

    [Fact]
    public async Task AddStrictOptions_WhenNamed_BindsTheNamedOptions()
    {
        var configuration = CreateOptionsConfiguration(new() { ["Strict:Name"] = "acme" });
        var section = configuration.GetSection("Strict");
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddStrictOptions<StrictOptions>("orders", section);
        await using var serviceProvider = BuildServiceProvider(serviceCollection);
        var monitor = serviceProvider.GetRequiredService<IOptionsMonitor<StrictOptions>>();

        var options = monitor.Get("orders");

        Assert.Equal("acme", options.Name);
    }

    [Fact]
    public async Task AddStrictOptions_WhenNamed_LeavesTheDefaultNameUnbound()
    {
        var configuration = CreateOptionsConfiguration(new() { ["Strict:Name"] = "acme" });
        var section = configuration.GetSection("Strict");
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddStrictOptions<StrictOptions>("orders", section);
        await using var serviceProvider = BuildServiceProvider(serviceCollection);
        var monitor = serviceProvider.GetRequiredService<IOptionsMonitor<StrictOptions>>();

        var options = monitor.Get(Options.DefaultName);

        Assert.Equal("", options.Name);
    }

    [Fact]
    public async Task AddStrictOptions_WhenNamed_ReloadsTheNamedOptions()
    {
        var configuration = CreateOptionsConfiguration(new() { ["Strict:Name"] = "acme" });
        var section = configuration.GetSection("Strict");
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddStrictOptions<StrictOptions>("orders", section);
        await using var serviceProvider = BuildServiceProvider(serviceCollection);
        var monitor = serviceProvider.GetRequiredService<IOptionsMonitor<StrictOptions>>();
        // Caches the named options, so only a reload that reaches the monitor changes them.
        _ = monitor.Get("orders");

        configuration["Strict:Name"] = "contoso";
        configuration.Reload();

        var after = monitor.Get("orders");
        Assert.Equal("contoso", after.Name);
    }

    #endregion

    #region AddOptionsValidator Tests

    [Fact]
    public void AddOptionsValidator_WhenServiceCollectionIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            ServiceCollectionExtensions.AddOptionsValidator<StrictOptions, StrictOptionsValidator>(
                null!
            )
        );

        Assert.Equal("serviceCollection", exception.ParamName);
    }

    [Fact]
    public void AddOptionsValidator_WhenCalledTwice_RegistersTheValidatorOnce()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddOptionsValidator<StrictOptions, StrictOptionsValidator>();
        serviceCollection.AddOptionsValidator<StrictOptions, StrictOptionsValidator>();

        var descriptor = Assert.Single(serviceCollection);
        Assert.Equal(typeof(IValidateOptions<StrictOptions>), descriptor.ServiceType);
        Assert.Equal(typeof(StrictOptionsValidator), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public async Task AddOptionsValidator_WhenTheOptionsFailTheValidator_FailsTheStartupValidation()
    {
        var section = CreateOptionsConfiguration([]).GetSection("Strict");
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddStrictOptions<StrictOptions>(section);
        serviceCollection.AddOptionsValidator<StrictOptions, StrictOptionsValidator>();
        await using var serviceProvider = BuildServiceProvider(serviceCollection);
        var validator = serviceProvider.GetRequiredService<IStartupValidator>();

        var exception = Assert.Throws<OptionsValidationException>(validator.Validate);

        Assert.Equal(["Name is required."], exception.Failures);
    }

    #endregion

    private static IConfigurationRoot CreateOptionsConfiguration(
        Dictionary<string, string?> data
    ) => new ConfigurationBuilder().AddInMemoryCollection(data).Build();

    private static ServiceProvider BuildServiceProvider(IServiceCollection serviceCollection)
    {
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };
        return serviceCollection.BuildServiceProvider(options);
    }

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

    private sealed class StrictOptions
    {
        public string Name { get; set; } = "";

        public int Port { get; set; }
    }

    private sealed class StrictOptionsValidator : IValidateOptions<StrictOptions>
    {
        public ValidateOptionsResult Validate(string? name, StrictOptions options) =>
            options.Name.Length > 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail("Name is required.");
    }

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
