// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A record that the configuration binder binds through its constructor, whose guard parameter takes an object with a
/// port setter that throws for a port that isn't positive, so configuration keys can bind under a parameter's object.
/// </summary>
/// <param name="Host">The host, which a configuration key can name.</param>
/// <param name="Guard">The guard, under which configuration keys can bind.</param>
internal sealed record LinkRecord(string Host, GuardedOptions Guard);
