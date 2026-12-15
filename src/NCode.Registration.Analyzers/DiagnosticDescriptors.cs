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

    /// <summary>
    /// Describes NCR0006, a warning on <c>IsRegistered</c> or <c>GetBuilder</c> in a library's registration, whose
    /// help link advises extending the prerequisite's builder; its message takes the method's and the marker's names.
    /// </summary>
    public static readonly DiagnosticDescriptor RunTimePrerequisiteCheck = new(
        id: "NCR0006",
        title: "Extend the prerequisite's builder instead of checking for it when the registration runs",
        messageFormat: "{0}<{1}>() finds a missing prerequisite only when the registration runs: extend IServiceBuilder<{1}>, so a host without it fails to compile",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A library registration that calls IsRegistered or GetBuilder to find its prerequisite compiles in a host that leaves the prerequisite out. A registration that extends the prerequisite's IServiceBuilder<TMarker> doesn't.",
        helpLinkUri: HelpLinkBase + "ncr0006"
    );

    /// <summary>
    /// Describes NCR0007, a warning on <c>NewBuilder</c> of a builder's own marker, whose help link advises returning
    /// the builder; its message takes the marker's name.
    /// </summary>
    public static readonly DiagnosticDescriptor NewBuilderOfOwnMarker = new(
        id: "NCR0007",
        title: "Return the builder instead of making a new builder of its own marker",
        messageFormat: "NewBuilder<{0}>() on the builder of {0} throws InvalidOperationException, since {0} is registered: return the builder",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The registration that returned a builder registered its marker, so NewBuilder of that marker throws. A registration that adds to a library returns the builder it extends.",
        helpLinkUri: HelpLinkBase + "ncr0007"
    );

    /// <summary>
    /// Describes NCR0008, a warning on <c>AddRegistrationMarker</c> of a derived builder's own marker, whose help link
    /// advises removing the call; its message takes the marker's name.
    /// </summary>
    public static readonly DiagnosticDescriptor MarkerRegisteredByDerivedBuilder = new(
        id: "NCR0008",
        title: "Let the ServiceBuilder constructor register the marker",
        messageFormat: "AddRegistrationMarker<{0}>() throws InvalidOperationException, since the ServiceBuilder<{0}> constructor registers {0} too: remove the call",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The ServiceBuilder<TMarker> constructor registers its marker, so a derived builder that registers it in its constructor or a member initializer registers it twice.",
        helpLinkUri: HelpLinkBase + "ncr0008"
    );

    /// <summary>
    /// Describes NCR0009, a warning on a parameter of a marker's type, whose help link advises taking the library's
    /// builder; its message takes the marker's name.
    /// </summary>
    public static readonly DiagnosticDescriptor MarkerParameter = new(
        id: "NCR0009",
        title: "Take the library's builder instead of its marker",
        messageFormat: "A {0} parameter proves nothing, since any caller can pass default({0}): take IServiceBuilder<{0}>, which only its registration returns",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Any caller can create a registration marker, so a parameter of its type proves nothing. Only the library's registration returns its IServiceBuilder<TMarker>.",
        helpLinkUri: HelpLinkBase + "ncr0009"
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
