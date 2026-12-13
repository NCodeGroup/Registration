// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.StrictBinding;

/// <summary>
/// A configuration key whose value or child keys the bound type can't take.
/// </summary>
/// <param name="Path">The key's full configuration path, such as <c>Greeting:Items:0:Bad</c>.</param>
/// <param name="Reason">Why the bound type can't take the key, such as <c>no property of Item takes this key</c>.</param>
internal readonly record struct ConfigurationMismatch(string Path, string Reason);
