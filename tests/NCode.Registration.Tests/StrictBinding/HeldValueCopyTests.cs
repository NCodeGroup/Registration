// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class HeldValueCopyTests
{
    #region Create Tests

    [Fact]
    public void Create_WhenConstructorKeysCreateTheType_ReturnsTheCopyTheyCreate()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Host"] = "k" });
        var held = new EndpointRecord("h");

        var copy = HeldValueCopy.Create(section, held);

        var endpoint = Assert.IsType<EndpointRecord>(copy);
        Assert.Equal("k", endpoint.Host);
    }

    [Fact]
    public void Create_WhenConstructorKeysCannotCreateTheType_ReturnsACopyFromTheHeldValue()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Port"] = "5" });
        var held = new EndpointRecord("h");

        var copy = HeldValueCopy.Create(section, held);

        var endpoint = Assert.IsType<EndpointRecord>(copy);
        Assert.NotSame(held, endpoint);
        Assert.Equal("h", endpoint.Host);
    }

    [Fact]
    public void Create_WhenKeyBindsUnderAnObjectTheCopysInitializerCreates_ReturnsTheCopy()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Shape:Radius"] = "2" }
        );
        var held = new EndpointRecord("h");

        var copy = HeldValueCopy.Create(section, held);

        Assert.IsType<EndpointRecord>(copy);
    }

    [Fact]
    public void Create_WhenKeyBindsUnderAPropertyThatHoldsNoObject_ReturnsTheCopy()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Missing:Radius"] = "2" }
        );
        var held = new EndpointRecord("h");

        var copy = HeldValueCopy.Create(section, held);

        Assert.IsType<EndpointRecord>(copy);
    }

    [Fact]
    public void Create_WhenCopySharesAnObjectAKeyBindsUnder_ReturnsNull()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Shared:Radius"] = "2" }
        );
        var held = new EndpointRecord("h");

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenTypeHasNoSinglePublicConstructor_ReturnsNull()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Port"] = "5" });
        var held = new TwinEndpoint(1);

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenTypeHasNoPublicConstructor_ReturnsNull()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Port"] = "5" });
        var held = HiddenEndpoint.Create();

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenParameterNamesNoProperty_ReturnsNull()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Port"] = "5" });
        var held = new UnmatchedEndpoint(1);

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenParameterCannotTakeItsPropertyType_ReturnsNull()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Port"] = "5" });
        var held = new WidenedEndpoint(1);

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenPropertyOfParameterIsKeyedByAnotherName_ReturnsACopyFromTheHeldValue()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Port"] = "5" });
        var held = new KeyedEndpoint("h");

        var copy = HeldValueCopy.Create(section, held);

        var endpoint = Assert.IsType<KeyedEndpoint>(copy);
        Assert.Equal("h", endpoint.Host);
    }

    [Fact]
    public void Create_WhenConstructorThrows_ReturnsNull()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Port"] = "5" });
        // An instance whose constructor, which always throws, never ran.
        var held = RuntimeHelpers.GetUninitializedObject(typeof(ThrowingOptions));

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenPropertyOfParameterHasNoPublicGetter_ReturnsNull()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Port"] = "5" });
        var held = new WriteOnlyEndpoint(1);

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenParameterNamesAnIndexer_ReturnsNull()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Port"] = "5" });
        var held = new IndexedEndpoint(1);

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenKeyBindsUnderAParameterTheConstructorKeysCannotCreate_ReturnsACopyHoldingAnObjectOfItsOwn()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Box:Port"] = "5" });
        var box = new GuardedOptions();
        var held = new BoxedEndpoint("h", box);

        var copy = HeldValueCopy.Create(section, held);

        var endpoint = Assert.IsType<BoxedEndpoint>(copy);
        var copied = Assert.IsType<GuardedOptions>(endpoint.Box);
        Assert.NotSame(box, copied);
    }

    [Fact]
    public void Create_WhenKeyOfAParameterHasAValue_PassesItsValue()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Host"] = "k" });
        var held = new BoxedEndpoint("h", new GuardedOptions());

        var copy = HeldValueCopy.Create(section, held);

        var endpoint = Assert.IsType<BoxedEndpoint>(copy);
        Assert.Equal("k", endpoint.Host);
    }

    [Fact]
    public void Create_WhenKeyOfAParameterIsItsPropertysConfigurationKeyName_PassesItsValue()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:hostname"] = "k" });
        var held = new KeyedEndpoint("h");

        var copy = HeldValueCopy.Create(section, held);

        var endpoint = Assert.IsType<KeyedEndpoint>(copy);
        Assert.Equal("k", endpoint.Host);
    }

    [Fact]
    public void Create_WhenParameterNameDiffersFromItsPropertyNameInCase_ReturnsACopyFromTheHeldValue()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:IsOpen"] = "true" });
        var held = new ClosedEndpoint("h", new CircleShape()) { IsOpen = true };

        var copy = HeldValueCopy.Create(section, held);

        var endpoint = Assert.IsType<ClosedEndpoint>(copy);
        Assert.Equal("h", endpoint.Host);
    }

    [Fact]
    public void Create_WhenParameterWhoseKeyHasChildKeysHoldsNoObject_PassesNone()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Box:Port"] = "5" });
        var held = new BoxedEndpoint("h", null);

        var copy = HeldValueCopy.Create(section, held);

        var endpoint = Assert.IsType<BoxedEndpoint>(copy);
        Assert.Null(endpoint.Box);
    }

    [Fact]
    public void Create_WhenObjectOfAParameterCannotBeCreatedFromItsKey_ReturnsACopyHoldingACopyOfIt()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Box:Port"] = "5" });
        var box = new EndpointRecord("i");
        var held = new BoxedEndpoint("h", box);

        var copy = HeldValueCopy.Create(section, held);

        var endpoint = Assert.IsType<BoxedEndpoint>(copy);
        var copied = Assert.IsType<EndpointRecord>(endpoint.Box);
        Assert.NotSame(box, copied);
    }

    [Fact]
    public void Create_WhenObjectOfAParameterCannotBeCopied_ReturnsNull()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Box:Port"] = "5" });
        var held = new BoxedEndpoint("h", HiddenEndpoint.Create());

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenGetterOfAParameterWithNoSetterOrChildKeysThrows_ReturnsNull()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:IsOpen"] = "false" }
        );
        var held = new ClosedEndpoint("h", new CircleShape());

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenGetterOfAParameterWithAPrivateSetterThrows_ReturnsNull()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:IsOpen"] = "false" }
        );
        var held = new PrivateSetEndpoint("h", new CircleShape());

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenGetterOfAParameterWhoseKeyHasChildKeysThrows_ThrowsTargetInvocationExceptionAroundIt()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Shape:Radius"] = "2" }
        );
        var held = new ClosedEndpoint("h", new CircleShape());

        var exception = Assert.Throws<TargetInvocationException>(() =>
            HeldValueCopy.Create(section, held)
        );

        Assert.IsType<InvalidOperationException>(exception.InnerException);
    }

    [Fact]
    public void Create_WhenGetterOfAParameterWithASetterThrows_ThrowsTargetInvocationExceptionAroundIt()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:IsOpen"] = "false" }
        );
        var held = new LockedEndpoint("h", new CircleShape());

        var exception = Assert.Throws<TargetInvocationException>(() =>
            HeldValueCopy.Create(section, held)
        );

        Assert.IsType<InvalidOperationException>(exception.InnerException);
    }

    [Fact]
    public void Create_WhenTypeHasNoPublicConstructorAndAKeyBindsUnderItsObject_ReturnsNull()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Shape:Radius"] = "2" }
        );
        var held = HiddenEndpoint.Create();

        var copy = HeldValueCopy.Create(section, held);

        Assert.Null(copy);
    }

    [Fact]
    public void Create_WhenKeyBindsUnderAnArrayAParameterTakes_ReturnsACopy()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Hosts:0"] = "k" });
        var held = new HostedRecord("h", ["z"]);

        var copy = HeldValueCopy.Create(section, held);

        Assert.IsType<HostedRecord>(copy);
    }

    #endregion

    private static IConfigurationSection CreateSection(Dictionary<string, string?> data)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        return configuration.GetSection("Sample");
    }

    /// <summary>
    /// An endpoint with two public constructors, neither of them parameterless, which the binder can't create.
    /// </summary>
    private sealed class TwinEndpoint
    {
        /// <summary>
        /// Creates an endpoint with a port.
        /// </summary>
        /// <param name="port">The port.</param>
        public TwinEndpoint(int port) => Port = port;

        /// <summary>
        /// Creates an endpoint with a host.
        /// </summary>
        /// <param name="host">The host.</param>
        public TwinEndpoint(string host) => Host = host;

        /// <summary>
        /// Gets the host, which only the constructor sets.
        /// </summary>
        public string? Host { get; }

        /// <summary>
        /// Gets or sets the port.
        /// </summary>
        public int Port { get; set; }
    }

    /// <summary>
    /// An endpoint with no public constructor, which the binder can't create.
    /// </summary>
    private sealed class HiddenEndpoint
    {
        private HiddenEndpoint() { }

        /// <summary>
        /// Gets or sets the port.
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// Gets the shape, under which configuration keys can bind.
        /// </summary>
        public CircleShape Shape { get; } = new();

        /// <summary>
        /// Creates an endpoint.
        /// </summary>
        /// <returns>The endpoint.</returns>
        public static HiddenEndpoint Create() => new();
    }

    /// <summary>
    /// An endpoint whose constructor's parameter has no property of its name.
    /// </summary>
    private sealed class UnmatchedEndpoint
    {
        /// <summary>
        /// Creates an endpoint from a seed that no property holds.
        /// </summary>
        /// <param name="seed">The seed, which sets the port.</param>
        public UnmatchedEndpoint(int seed) => Port = seed;

        /// <summary>
        /// Gets or sets the port.
        /// </summary>
        public int Port { get; set; }
    }

    /// <summary>
    /// An endpoint whose constructor takes an integer that its property of the parameter's name holds as a long.
    /// </summary>
    /// <param name="size">The size, which the property holds as a long.</param>
    private sealed class WidenedEndpoint(int size)
    {
        /// <summary>
        /// Gets the size, which only the constructor sets.
        /// </summary>
        public long Size { get; } = size;
    }

    /// <summary>
    /// An endpoint whose host property is keyed by another name than its constructor's parameter.
    /// </summary>
    /// <param name="Host">The host, which the configuration key hostname names.</param>
    private sealed record KeyedEndpoint([property: ConfigurationKeyName("hostname")] string Host)
    {
        /// <summary>
        /// Gets or sets the port.
        /// </summary>
        public int Port { get; set; }
    }

    /// <summary>
    /// An endpoint whose constructor's parameter names a property with no public getter.
    /// </summary>
    /// <param name="size">The size, which the property sets.</param>
    private sealed class WriteOnlyEndpoint(int size)
    {
        /// <summary>
        /// Sets the size; its getter is private.
        /// </summary>
        public int Size { private get; set; } = size;

        /// <summary>
        /// Gets or sets the port.
        /// </summary>
        public int Port { get; set; }
    }

    /// <summary>
    /// An endpoint whose constructor's parameter is named as its indexer, which has no property of its own.
    /// </summary>
    /// <param name="item">The item, which the indexer adds to an index.</param>
    private sealed class IndexedEndpoint(int item)
    {
        /// <summary>
        /// Gets the item added to an index.
        /// </summary>
        /// <param name="index">The index to add the item to.</param>
        /// <returns>The sum.</returns>
        public int this[int index] => item + index;

        /// <summary>
        /// Gets or sets the port.
        /// </summary>
        public int Port { get; set; }
    }

    /// <summary>
    /// An endpoint whose constructor takes a box, an object of any type that configuration keys can bind under.
    /// </summary>
    /// <param name="Host">The host, which a configuration key can name.</param>
    /// <param name="Box">The box, which holds an object or none.</param>
    private sealed record BoxedEndpoint(string Host, object? Box);

    /// <summary>
    /// An endpoint whose shape getter throws while the endpoint is closed, as a getter that needs a resource can.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="shape">The shape, which the getter returns only while the endpoint is open.</param>
    private sealed class ClosedEndpoint(string host, CircleShape shape)
    {
        /// <summary>
        /// Gets the host.
        /// </summary>
        public string Host { get; } = host;

        /// <summary>
        /// Gets the shape.
        /// </summary>
        /// <exception cref="InvalidOperationException">The endpoint is closed.</exception>
        public CircleShape Shape =>
            IsOpen ? shape : throw new InvalidOperationException("The endpoint is closed.");

        /// <summary>
        /// Gets or sets a value indicating whether the endpoint is open, which it isn't until set.
        /// </summary>
        public bool IsOpen { get; set; }
    }

    /// <summary>
    /// An endpoint whose shape getter throws while the endpoint is closed, and whose setter is private, which the
    /// binder treats as no setter.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="shape">The shape, which the getter returns only while the endpoint is open.</param>
    private sealed class PrivateSetEndpoint(string host, CircleShape shape)
    {
        /// <summary>
        /// Gets the host.
        /// </summary>
        public string Host { get; } = host;

        /// <summary>
        /// Gets the shape, which only the constructor sets.
        /// </summary>
        /// <exception cref="InvalidOperationException">The shape is read while the endpoint is closed.</exception>
        public CircleShape Shape
        {
            get => IsOpen ? field : throw new InvalidOperationException("The endpoint is closed.");
            private set;
        } = shape;

        /// <summary>
        /// Gets or sets a value indicating whether the endpoint is open, which it isn't until set.
        /// </summary>
        public bool IsOpen { get; set; }
    }

    /// <summary>
    /// An endpoint whose shape getter throws while the endpoint is closed, though its setter sets the shape.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="shape">The shape, which the getter returns only while the endpoint is open.</param>
    private sealed class LockedEndpoint(string host, CircleShape shape)
    {
        /// <summary>
        /// Gets the host.
        /// </summary>
        public string Host { get; } = host;

        /// <summary>
        /// Gets or sets the shape.
        /// </summary>
        /// <exception cref="InvalidOperationException">The shape is read while the endpoint is closed.</exception>
        public CircleShape Shape
        {
            get => IsOpen ? field : throw new InvalidOperationException("The endpoint is closed.");
            set;
        } = shape;

        /// <summary>
        /// Gets or sets a value indicating whether the endpoint is open, which it isn't until set.
        /// </summary>
        public bool IsOpen { get; set; }
    }
}
