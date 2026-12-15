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
    /// <c>TryAddEnumerable…</c> methods and the methods NCR0006 and NCR0008 check: NCR0003 to NCR0009 report only in a
    /// compilation that resolves it.
    /// </summary>
    public const string ServiceCollectionExtensions =
        "NCode.Registration.ServiceCollectionExtensions";

    /// <summary>
    /// The metadata name of NCode.Registration's <c>IServiceBuilder&lt;TMarker&gt;</c>, whose marker NCR0006 reads
    /// from a method's return type and NCR0007 from a call's receiver.
    /// </summary>
    public const string IServiceBuilderOfTMarker = "NCode.Registration.IServiceBuilder`1";

    /// <summary>
    /// The metadata name of NCode.Registration's <c>IRegistrationMarker&lt;TMarker&gt;</c>, which the type of each
    /// parameter NCR0009 reports implements.
    /// </summary>
    public const string IRegistrationMarkerOfTMarker = "NCode.Registration.IRegistrationMarker`1";

    /// <summary>
    /// The metadata name of NCode.Registration's <c>IServiceBuilder</c>, one of the two types whose <c>NewBuilder</c>
    /// NCR0007 checks.
    /// </summary>
    public const string IServiceBuilder = "NCode.Registration.IServiceBuilder";

    /// <summary>
    /// The metadata name of NCode.Registration's <c>ServiceBuilder&lt;TMarker&gt;</c>, the other type whose
    /// <c>NewBuilder</c> NCR0007 checks, and the base class of each builder NCR0008 checks.
    /// </summary>
    public const string ServiceBuilderOfTMarker = "NCode.Registration.ServiceBuilder`1";
}
