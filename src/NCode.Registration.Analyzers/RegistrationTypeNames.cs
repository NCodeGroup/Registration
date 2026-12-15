// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Analyzers;

/// <summary>
/// Holds the metadata names of the NCode.Registration types that more than one rule resolves, so that each rule reads
/// one name.
/// </summary>
internal static class RegistrationTypeNames
{
    /// <summary>
    /// The metadata name of NCode.Registration's <c>ServiceCollectionExtensions</c>, which declares the
    /// <c>TryAddEnumerable…</c> methods: NCR0003, NCR0004 and NCR0005 report only in a compilation that resolves it.
    /// </summary>
    public const string ServiceCollectionExtensions =
        "NCode.Registration.ServiceCollectionExtensions";
}
