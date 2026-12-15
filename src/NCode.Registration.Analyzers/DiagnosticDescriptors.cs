// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.CodeAnalysis;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Holds the descriptor of each rule this package reports, each with a help link to the rule's section of the site's
/// analyzers page.
/// </summary>
/// <remarks>
/// Each descriptor is a <c>static readonly</c> field, not a property: the release tracking analyzer (RS2002) sees only
/// a descriptor that a field's initializer creates.
/// </remarks>
// The rules ADR-1026 lists.
internal static class DiagnosticDescriptors
{
    /// <summary>
    /// The start of each rule's help link: the address of the site's analyzers page and the <c>#</c> that the anchor of
    /// the rule's section, its ID in lowercase, follows.
    /// </summary>
    private const string HelpLinkBase = "https://registration.ncode.io/reference/analyzers/#";

    /// <summary>
    /// Describes NCR0001, a warning on a call to a <c>Bind</c> overload of <c>ConfigurationBinder</c>, which ignores a
    /// configuration key that no property takes, with a help link to the advice to call <c>BindStrictly</c>, which
    /// fails on it.
    /// </summary>
    public static readonly DiagnosticDescriptor BindInsteadOfBindStrictly = new(
        id: "NCR0001",
        title: "Call BindStrictly instead of ConfigurationBinder.Bind",
        messageFormat: "Bind ignores a configuration key that no property takes: call BindStrictly, which fails on it",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "ConfigurationBinder.Bind skips a misspelled or misplaced key, so the host starts on its defaults. BindStrictly fails on each key that no property takes, by its full path.",
        helpLinkUri: HelpLinkBase + "ncr0001"
    );

    /// <summary>
    /// Describes NCR0002, a warning on a call to <c>OptionsBuilder&lt;TOptions&gt;.Configure</c> with a delegate that
    /// calls <c>BindStrictly</c>, which binds only when something first reads the options, with a help link to the
    /// advice to call <c>AddStrictOptions</c>, which also validates them as the host starts.
    /// </summary>
    public static readonly DiagnosticDescriptor ConfigureInsteadOfAddStrictOptions = new(
        id: "NCR0002",
        title: "Call AddStrictOptions instead of Configure with BindStrictly",
        messageFormat: "Configure with BindStrictly binds only when something first reads the options: call AddStrictOptions, which also calls ValidateOnStart",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A Configure delegate that calls BindStrictly fails on an unknown key only when something first reads the options, after the host has started. AddStrictOptions binds the section strictly and calls ValidateOnStart, so the host fails as it starts.",
        helpLinkUri: HelpLinkBase + "ncr0002"
    );

    /// <summary>
    /// Describes NCR0010, a warning on an <c>UnconditionalSuppressMessage</c> for <c>IL2026</c> or <c>IL3050</c> on a
    /// member that calls <c>BindStrictly</c> or <c>AddStrictOptions</c>, which hides that trimming can remove members
    /// of the bound type, with a help link to the advice to keep the warning.
    /// </summary>
    public static readonly DiagnosticDescriptor SuppressedStrictBindingWarning = new(
        id: "NCR0010",
        title: "Keep the trimming warning of BindStrictly and AddStrictOptions",
        messageFormat: "This suppression hides that trimming can remove members of the bound type: keep the warning",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "BindStrictly and AddStrictOptions require unreferenced and dynamic code, since they read the bound type's members through reflection. An UnconditionalSuppressMessage for IL2026 or IL3050 on a member that calls them hides that trimming or native AOT can remove those members.",
        helpLinkUri: HelpLinkBase + "ncr0010"
    );
}
