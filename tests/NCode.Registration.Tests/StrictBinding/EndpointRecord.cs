// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A record that the configuration binder binds through its constructor, with a port setter that throws for a port
/// that isn't positive, a shape from its initializer, a shape it holds none of, and a shape every endpoint shares.
/// </summary>
/// <param name="Host">The host, which a configuration key can name.</param>
internal sealed record EndpointRecord(string Host)
{
    /// <summary>
    /// Gets the shape that every endpoint holds in <see cref="Shared" />.
    /// </summary>
    private static CircleShape SharedShape { get; } = new();

    /// <summary>
    /// Gets or sets the port, which must be positive.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The port set isn't positive.</exception>
    public int Port
    {
        get;
        set => field = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 1;

    /// <summary>
    /// Gets the shape, a <see cref="CircleShape" /> from its initializer.
    /// </summary>
    public CircleShape Shape { get; } = new();

    /// <summary>
    /// Gets or sets the missing shape, which holds no value until one is set.
    /// </summary>
    public CircleShape? Missing { get; set; }

    /// <summary>
    /// Gets the shared shape, the one <see cref="CircleShape" /> that every endpoint holds from its initializer.
    /// </summary>
    public CircleShape Shared { get; } = SharedShape;
}
