// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.CodeAnalysis;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Recognizes a call to <c>BindStrictly</c> or <c>AddStrictOptions</c> in one compilation that references
/// NCode.Registration, whether the call names the method as an extension member or through its static class.
/// </summary>
/// <param name="bindingType">The compilation's <c>StrictConfigurationBindingExtensions</c> type.</param>
/// <param name="serviceCollectionType">
/// The compilation's <c>ServiceCollectionExtensions</c> type, or <see langword="null"/> when the compilation doesn't
/// resolve it, so that no method matches <c>AddStrictOptions</c>.
/// </param>
internal sealed class StrictBindingMethods(
    INamedTypeSymbol bindingType,
    INamedTypeSymbol? serviceCollectionType
)
{
    /// <summary>
    /// The metadata name of the NCode.Registration type that declares <c>BindStrictly</c>: a rule reports only in a
    /// compilation that resolves it, since only there can the calls it checks be made.
    /// </summary>
    private const string BindingTypeName =
        "NCode.Registration.StrictConfigurationBindingExtensions";

    /// <summary>
    /// The metadata name of the NCode.Registration type that declares <c>AddStrictOptions</c>.
    /// </summary>
    private const string ServiceCollectionTypeName =
        "NCode.Registration.ServiceCollectionExtensions";

    /// <summary>
    /// The name of NCode.Registration's <c>BindStrictly</c>, which a method must have to match it.
    /// </summary>
    private const string BindStrictlyName = "BindStrictly";

    /// <summary>
    /// The name of NCode.Registration's <c>AddStrictOptions</c>, which a method must have to match it.
    /// </summary>
    private const string AddStrictOptionsName = "AddStrictOptions";

    /// <summary>
    /// Gets the compilation's <c>StrictConfigurationBindingExtensions</c> type, which must declare a method for it to
    /// match <c>BindStrictly</c>.
    /// </summary>
    private INamedTypeSymbol BindingType { get; } = bindingType;

    /// <summary>
    /// Gets the compilation's <c>ServiceCollectionExtensions</c> type, which must declare a method for it to match
    /// <c>AddStrictOptions</c>, or <see langword="null"/> when the compilation doesn't resolve it.
    /// </summary>
    private INamedTypeSymbol? ServiceCollectionType { get; } = serviceCollectionType;

    /// <summary>
    /// Returns the strict binding methods of <paramref name="compilation"/>, or <see langword="null"/> when it doesn't
    /// reference NCode.Registration.
    /// </summary>
    public static StrictBindingMethods? Find(Compilation compilation)
    {
        var bindingType = compilation.GetTypeByMetadataName(BindingTypeName);
        if (bindingType is null)
            return null;

        var serviceCollectionType = compilation.GetTypeByMetadataName(ServiceCollectionTypeName);
        return new StrictBindingMethods(bindingType, serviceCollectionType);
    }

    /// <summary>
    /// Returns whether <paramref name="method"/> is NCode.Registration's <c>BindStrictly</c>.
    /// </summary>
    public bool IsBindStrictly(IMethodSymbol method) =>
        IsDeclaredBy(method, BindStrictlyName, BindingType);

    /// <summary>
    /// Returns whether <paramref name="method"/> is NCode.Registration's <c>BindStrictly</c> or
    /// <c>AddStrictOptions</c>.
    /// </summary>
    public bool IsBindStrictlyOrAddStrictOptions(IMethodSymbol method) =>
        IsBindStrictly(method) || IsDeclaredBy(method, AddStrictOptionsName, ServiceCollectionType);

    /// <summary>
    /// Returns whether <paramref name="method"/> is named <paramref name="name"/> and <paramref name="type"/>
    /// declares it.
    /// </summary>
    private static bool IsDeclaredBy(IMethodSymbol method, string name, INamedTypeSymbol? type)
    {
        if (method.Name != name)
            return false;

        // A call that names an extension member, such as section.BindStrictly(options), invokes the member of the
        // extension block, which the static class contains; a call through the static class invokes its method.
        var containingType = method.ContainingType;
        var declaringType = containingType.IsExtension
            ? containingType.ContainingType
            : containingType;
        return SymbolEqualityComparer.Default.Equals(declaringType, type);
    }
}
