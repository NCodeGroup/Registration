// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.CodeAnalysis;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Resolves, in one compilation, the NCode.Registration types the builder rules check, and recognizes their methods,
/// builders and markers.
/// </summary>
/// <param name="compilation">The compilation in which the types are resolved.</param>
// NCR0006 to NCR0009 use it; see ADR-1026.
internal sealed class RegistrationSymbols(Compilation compilation)
{
    /// <summary>
    /// Gets the compilation's <c>ServiceCollectionExtensions</c> type, or <see langword="null"/>.
    /// </summary>
    private INamedTypeSymbol? ExtensionsType { get; } =
        compilation.GetTypeByMetadataName(RegistrationTypeNames.ServiceCollectionExtensions);

    /// <summary>
    /// Gets the compilation's <c>IServiceBuilder&lt;TMarker&gt;</c> type, or <see langword="null"/>.
    /// </summary>
    private INamedTypeSymbol? BuilderType { get; } =
        compilation.GetTypeByMetadataName(RegistrationTypeNames.IServiceBuilderOfTMarker);

    /// <summary>
    /// Gets the compilation's <c>IRegistrationMarker&lt;TMarker&gt;</c> type, or <see langword="null"/>.
    /// </summary>
    private INamedTypeSymbol? MarkerType { get; } =
        compilation.GetTypeByMetadataName(RegistrationTypeNames.IRegistrationMarkerOfTMarker);

    /// <summary>
    /// Gets the compilation's <c>IServiceBuilder</c> type, or <see langword="null"/>.
    /// </summary>
    public INamedTypeSymbol? UntypedBuilderType { get; } =
        compilation.GetTypeByMetadataName(RegistrationTypeNames.IServiceBuilder);

    /// <summary>
    /// Gets the compilation's <c>ServiceBuilder&lt;TMarker&gt;</c> type, or <see langword="null"/>.
    /// </summary>
    public INamedTypeSymbol? ServiceBuilderType { get; } =
        compilation.GetTypeByMetadataName(RegistrationTypeNames.ServiceBuilderOfTMarker);

    /// <summary>
    /// Returns the registration symbols of <paramref name="compilation"/>, or <see langword="null"/> when it doesn't
    /// reference NCode.Registration.
    /// </summary>
    /// <param name="compilation">The compilation in which the types are resolved.</param>
    /// <returns>The symbols, or <see langword="null"/> without <c>ServiceCollectionExtensions</c>.</returns>
    public static RegistrationSymbols? Find(Compilation compilation)
    {
        var symbols = new RegistrationSymbols(compilation);
        return symbols.ExtensionsType is null ? null : symbols;
    }

    /// <summary>
    /// Returns whether <paramref name="method"/> is the method of <c>ServiceCollectionExtensions</c> named
    /// <paramref name="name"/>.
    /// </summary>
    /// <param name="method">The method a call invokes.</param>
    /// <param name="name">The name the method must have.</param>
    /// <returns>
    /// <see langword="true"/> when <c>ServiceCollectionExtensions</c> or one of its extension blocks declares it;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public bool IsExtension(IMethodSymbol method, string name)
    {
        if (method.Name != name)
            return false;

        // A call that names an extension member, such as services.IsRegistered<TMarker>(), invokes the member of the
        // extension block, which the static class contains; a call through the static class invokes its method.
        var containingType = method.ContainingType;
        var declaringType = containingType.IsExtension
            ? containingType.ContainingType
            : containingType;
        return SymbolEqualityComparer.Default.Equals(declaringType, ExtensionsType);
    }

    /// <summary>
    /// Returns the marker of each <c>IServiceBuilder&lt;TMarker&gt;</c> that <paramref name="type"/> is or implements.
    /// </summary>
    /// <param name="type">The type to read, such as a method's return type or a call's receiver.</param>
    /// <returns>The markers, or an empty sequence when it is no builder of a marker.</returns>
    public IEnumerable<ITypeSymbol> FindBuilderMarkers(ITypeSymbol type)
    {
        var candidates = type.AllInterfaces.Prepend<ITypeSymbol>(type);
        foreach (var candidate in candidates)
        {
            if (
                candidate is INamedTypeSymbol named
                && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, BuilderType)
            )
                yield return named.TypeArguments[0];
        }
    }

    /// <summary>
    /// Returns whether <paramref name="type"/> implements <c>IRegistrationMarker&lt;TMarker&gt;</c>.
    /// </summary>
    /// <param name="type">The type to read, such as a parameter's type.</param>
    /// <returns><see langword="true"/> when it is a marker; otherwise, <see langword="false"/>.</returns>
    public bool IsMarker(ITypeSymbol type) =>
        type.AllInterfaces.Any(candidate =>
            SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, MarkerType)
        );
}
