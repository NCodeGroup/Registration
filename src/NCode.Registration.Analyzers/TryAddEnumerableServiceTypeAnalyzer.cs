// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Reports NCR0005, a <c>TryAddEnumerable…</c> call of NCode.Registration whose two type arguments are one type, in a
/// compilation that references NCode.Registration.
/// </summary>
// See ADR-1009, ADR-1026 and the Pitfalls of Write a library registration.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class TryAddEnumerableServiceTypeAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// Gets the names of the <c>TryAddEnumerable…</c> methods of two type arguments, one of which the invoked method
    /// must have.
    /// </summary>
    private static ImmutableHashSet<string> MethodNames { get; } =
    [
        "TryAddEnumerableSingleton",
        "TryAddEnumerableScoped",
        "TryAddEnumerableTransient",
        "TryAddEnumerableKeyedSingleton",
        "TryAddEnumerableKeyedScoped",
        "TryAddEnumerableKeyedTransient",
    ];

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [DiagnosticDescriptors.ImplementationTypeAsServiceType];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    /// <summary>
    /// Registers <see cref="AnalyzeInvocation"/> for every invocation of a compilation that references
    /// NCode.Registration, with the compilation's <c>ServiceCollectionExtensions</c> type, and registers nothing in any
    /// other compilation.
    /// </summary>
    /// <param name="context">
    /// The context of the compilation, which resolves <c>ServiceCollectionExtensions</c> and on which the invocation
    /// action is registered.
    /// </param>
    private static void OnCompilationStart(CompilationStartAnalysisContext context)
    {
        var registrationType = context.Compilation.GetTypeByMetadataName(
            RegistrationTypeNames.ServiceCollectionExtensions
        );
        if (registrationType is null)
            return;

        context.RegisterOperationAction(
            operationContext => AnalyzeInvocation(operationContext, registrationType),
            OperationKind.Invocation
        );
    }

    /// <summary>
    /// Reports NCR0005 at the whole call when the invoked method is one of the <c>TryAddEnumerable…</c> methods of
    /// <c>ServiceCollectionExtensions</c> that take two type arguments, and both are one type.
    /// </summary>
    /// <param name="context">The context of the invocation, through which the diagnostic is reported.</param>
    /// <param name="registrationType">The compilation's <c>ServiceCollectionExtensions</c> type.</param>
    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        INamedTypeSymbol registrationType
    )
    {
        var method = ((IInvocationOperation)context.Operation).TargetMethod;
        if (!MethodNames.Contains(method.Name) || !IsDeclaredBy(method, registrationType))
            return;

        var serviceType = method.TypeArguments[0];
        if (!SymbolEqualityComparer.Default.Equals(serviceType, method.TypeArguments[1]))
            return;

        var location = context.Operation.Syntax.GetLocation();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.ImplementationTypeAsServiceType,
            location,
            method.Name,
            serviceType.Name
        );
        context.ReportDiagnostic(diagnostic);
    }

    /// <summary>
    /// Returns whether <paramref name="registrationType"/> declares <paramref name="method"/>, whose containing type is
    /// the class for a call through it, or the class's extension block for a call as an extension.
    /// </summary>
    /// <param name="method">The invoked method.</param>
    /// <param name="registrationType">The compilation's <c>ServiceCollectionExtensions</c> type.</param>
    /// <returns>
    /// <see langword="true"/> when the containing type of <paramref name="method"/>, or the type that contains it, is
    /// <paramref name="registrationType"/>; otherwise, <see langword="false"/>.
    /// </returns>
    private static bool IsDeclaredBy(IMethodSymbol method, INamedTypeSymbol registrationType)
    {
        var containingType = method.ContainingType;
        return SymbolEqualityComparer.Default.Equals(containingType, registrationType)
            || SymbolEqualityComparer.Default.Equals(
                containingType?.ContainingType,
                registrationType
            );
    }
}
