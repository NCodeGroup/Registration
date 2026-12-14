// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A value type, which the configuration binder creates without reading a key, with a property of an interface type,
/// for a property of a test's options, nullable or not.
/// </summary>
internal struct ShapeStruct
{
    /// <summary>
    /// Gets or sets the shape, which holds no value until one is set.
    /// </summary>
    public IShape? Shape { get; set; }
}
