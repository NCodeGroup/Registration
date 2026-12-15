// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Finds the <c>ServiceDescriptor</c> method whose call a <c>TryAddEnumerable</c> call takes as its descriptor.
/// </summary>
/// <param name="descriptorExtensionsType">
/// The compilation's <c>ServiceCollectionDescriptorExtensions</c>, or <see langword="null"/>, so that no call matches.
/// </param>
/// <param name="descriptorType">
/// The compilation's <c>ServiceDescriptor</c>, or <see langword="null"/>, so that no argument matches.
/// </param>
// NCR0003 and NCR0004 use it; see ADR-1009 and ADR-1026.
internal sealed class DescriptorFactoryFinder(
    INamedTypeSymbol? descriptorExtensionsType,
    INamedTypeSymbol? descriptorType
)
{
    /// <summary>
    /// The name the invoked method must have.
    /// </summary>
    private const string TryAddEnumerableName = "TryAddEnumerable";

    /// <summary>
    /// The metadata name of the type that must declare the invoked method.
    /// </summary>
    private const string DescriptorExtensionsTypeName =
        "Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions";

    /// <summary>
    /// The metadata name of the type that must declare the method whose call is the descriptor.
    /// </summary>
    private const string DescriptorTypeName =
        "Microsoft.Extensions.DependencyInjection.ServiceDescriptor";

    /// <summary>
    /// Gets the compilation's <c>ServiceCollectionDescriptorExtensions</c>, which must declare the invoked method, or
    /// <see langword="null"/> when the compilation doesn't resolve it, so that no call matches.
    /// </summary>
    private INamedTypeSymbol? DescriptorExtensionsType { get; } = descriptorExtensionsType;

    /// <summary>
    /// Gets the compilation's <c>ServiceDescriptor</c>, which must declare the method whose call is the descriptor, or
    /// <see langword="null"/> when the compilation doesn't resolve it, so that no argument matches.
    /// </summary>
    private INamedTypeSymbol? DescriptorType { get; } = descriptorType;

    /// <summary>
    /// Creates a finder over the types of <paramref name="compilation"/>.
    /// </summary>
    /// <param name="compilation">The compilation whose calls the finder reads.</param>
    /// <returns>
    /// The finder, or <see langword="null"/> when <paramref name="compilation"/> doesn't reference NCode.Registration.
    /// </returns>
    public static DescriptorFactoryFinder? Create(Compilation compilation)
    {
        var registrationType = compilation.GetTypeByMetadataName(
            RegistrationTypeNames.ServiceCollectionExtensions
        );
        if (registrationType is null)
            return null;

        var descriptorExtensionsType = compilation.GetTypeByMetadataName(
            DescriptorExtensionsTypeName
        );
        var descriptorType = compilation.GetTypeByMetadataName(DescriptorTypeName);
        return new DescriptorFactoryFinder(descriptorExtensionsType, descriptorType);
    }

    /// <summary>
    /// Returns the <c>ServiceDescriptor</c> method whose call <paramref name="invocation"/> passes straight as the
    /// descriptor of <c>ServiceCollectionDescriptorExtensions.TryAddEnumerable</c>; a descriptor held in a variable
    /// first isn't followed.
    /// </summary>
    /// <param name="invocation">The call to read.</param>
    /// <returns>The <c>ServiceDescriptor</c> method, or <see langword="null"/> when there is none.</returns>
    public IMethodSymbol? FindFactory(IInvocationOperation invocation)
    {
        var method = invocation.TargetMethod;
        if (
            method.Name != TryAddEnumerableName
            || !SymbolEqualityComparer.Default.Equals(
                method.ContainingType,
                DescriptorExtensionsType
            )
        )
            return null;

        foreach (var argument in invocation.Arguments)
        {
            if (
                argument.Value is IInvocationOperation { TargetMethod: var factory }
                && SymbolEqualityComparer.Default.Equals(factory.ContainingType, DescriptorType)
            )
                return factory;
        }

        return null;
    }
}
