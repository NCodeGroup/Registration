// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options whose dictionary holds an <see cref="EndpointRecord" />, which the configuration binder binds onto without
/// calling its constructor, at depth and in a list.
/// </summary>
internal sealed class EndpointOptions
{
    /// <summary>
    /// Gets or sets the endpoints, a dictionary that holds an endpoint under the key a.
    /// </summary>
    public Dictionary<string, EndpointRecord> Endpoints { get; set; } = new() { ["a"] = new("h") };

    /// <summary>
    /// Gets or sets the nested options, which the binder creates when a key names one of their properties.
    /// </summary>
    public EndpointOptions? Nested { get; set; }

    /// <summary>
    /// Gets or sets the options in a list, each created by the binder.
    /// </summary>
    public List<EndpointOptions> Items { get; set; } = [];
}
