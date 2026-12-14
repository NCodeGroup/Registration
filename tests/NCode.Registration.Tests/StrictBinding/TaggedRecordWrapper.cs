// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A record that the configuration binder binds through its constructor, whose parameter is a
/// <see cref="TaggedRecord" /> that the binder creates through its own constructor.
/// </summary>
/// <param name="Inner">The tagged record, which the binder creates from the keys under the parameter's key.</param>
internal sealed record TaggedRecordWrapper(TaggedRecord Inner);
