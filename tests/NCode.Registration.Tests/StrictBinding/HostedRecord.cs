// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A record that the configuration binder binds through its constructor, whose hosts parameter takes an array, so
/// configuration keys can bind under it onto a new array that the binder assigns.
/// </summary>
/// <param name="Host">The host, which a configuration key can name.</param>
/// <param name="Hosts">The hosts, under which configuration keys can bind.</param>
internal sealed record HostedRecord(string Host, string[] Hosts);
