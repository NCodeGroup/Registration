// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Holds the messages of the trim and AOT requirements that strict binding places on its callers.
/// </summary>
// See ADR-1014 decision 2.
internal static class StrictBindingRequirements
{
    /// <summary>
    /// The message of <c>RequiresUnreferencedCode</c> on a member that binds strictly.
    /// </summary>
    public const string UnreferencedCodeMessage =
        "Strict binding uses the reflection-based configuration binder, so members of the bound type can be trimmed away.";

    /// <summary>
    /// The message of <c>RequiresDynamicCode</c> on a member that binds strictly.
    /// </summary>
    public const string DynamicCodeMessage =
        "Strict binding uses the reflection-based configuration binder, which can need code generated at run time.";
}
