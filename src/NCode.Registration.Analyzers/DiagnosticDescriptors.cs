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
    /// Describes NCR0003, a warning on <c>TryAddEnumerable</c> of a descriptor that a <c>ServiceDescriptor</c> method
    /// makes from a service type and an implementation type, with a help link to the advice to call the
    /// <c>TryAddEnumerable…</c> method of the descriptor's lifetime and key, which builds the same descriptor. Its
    /// message takes the name of the <c>ServiceDescriptor</c> method, such as <c>KeyedScoped</c>.
    /// </summary>
    public static readonly DiagnosticDescriptor TypeDescriptorInsteadOfTryAddEnumerableLifetime =
        new(
            id: "NCR0003",
            title: "Call the TryAddEnumerable method of the lifetime instead of passing TryAddEnumerable a descriptor",
            messageFormat: "Call TryAddEnumerable{0}, which builds the same descriptor and registers it, instead of TryAddEnumerable with ServiceDescriptor.{0}",
            category: "Usage",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "TryAddEnumerable with a descriptor that ServiceDescriptor makes from a service type and an implementation type builds by hand what one call of NCode.Registration builds. TryAddEnumerableSingleton, TryAddEnumerableScoped, TryAddEnumerableTransient and their keyed forms build the descriptor of their lifetime and key and pass it to TryAddEnumerable.",
            helpLinkUri: HelpLinkBase + "ncr0003"
        );

    /// <summary>
    /// Describes NCR0004, a warning on <c>TryAddEnumerable</c> of a descriptor that <c>ServiceDescriptor.Singleton</c>
    /// makes from an instance, which drops another instance of the same type, with a help link to the advice to call
    /// <c>TryAddEnumerableInstance</c>, which keeps each instance.
    /// </summary>
    public static readonly DiagnosticDescriptor InstanceDescriptorInsteadOfTryAddEnumerableInstance =
        new(
            id: "NCR0004",
            title: "Call TryAddEnumerableInstance instead of passing TryAddEnumerable an instance's descriptor",
            messageFormat: "TryAddEnumerable keeps one registration per implementation type, so it drops another instance of the same type: call TryAddEnumerableInstance, which keeps each instance",
            category: "Usage",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "TryAddEnumerable skips a descriptor whose implementation type is already registered for its service, so a second instance of the same type is dropped without an error. TryAddEnumerableInstance skips only the same instance.",
            helpLinkUri: HelpLinkBase + "ncr0004"
        );

    /// <summary>
    /// Describes NCR0005, a warning on a <c>TryAddEnumerable…</c> call of NCode.Registration whose implementation type
    /// is its service type, which throws <c>ArgumentException</c>, with a help link to the advice to register the
    /// service its callers resolve. Its message takes the name of the method and of the type.
    /// </summary>
    public static readonly DiagnosticDescriptor ImplementationTypeAsServiceType = new(
        id: "NCR0005",
        title: "Register an implementation as the service its callers resolve, not as its own type",
        messageFormat: "{0} throws ArgumentException when the implementation type is the service type: register {1} as the service its callers resolve",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "TryAddEnumerable can't tell one implementation of a service from another when the implementation type is the service type, so the call throws ArgumentException. Give TService the service the callers resolve, such as an interface the implementation implements.",
        helpLinkUri: HelpLinkBase + "ncr0005"
    );
}
