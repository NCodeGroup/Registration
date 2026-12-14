// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A record that the configuration binder binds through its constructor, for a property or an element of a test's
/// options.
/// </summary>
/// <param name="X">The first coordinate, which a configuration key can name.</param>
/// <param name="Y">The second coordinate, which a configuration key can name.</param>
internal sealed record PointRecord(int X, int Y);
