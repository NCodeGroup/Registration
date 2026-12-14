// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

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
}
