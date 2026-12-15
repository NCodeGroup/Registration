// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Reports NCR0008, a call to <c>AddRegistrationMarker&lt;TMarker&gt;()</c> in a constructor or member initializer of
/// a class derived from <c>ServiceBuilder&lt;TMarker&gt;</c>, in a compilation that references NCode.Registration.
/// </summary>
// See ADR-1011 and ADR-1026.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class MarkerRegisteredByDerivedBuilderAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The name of the <c>ServiceCollectionExtensions</c> method that registers a marker.
    /// </summary>
    private const string AddRegistrationMarkerName = "AddRegistrationMarker";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [DiagnosticDescriptors.MarkerRegisteredByDerivedBuilder];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    /// <summary>
    /// Registers <see cref="AnalyzeInvocation"/> for every invocation of a compilation that references
    /// NCode.Registration, and registers nothing in any other compilation.
    /// </summary>
    /// <param name="context">The context of the compilation, through which the action is registered.</param>
    private static void OnCompilationStart(CompilationStartAnalysisContext context)
    {
        var symbols = RegistrationSymbols.Find(context.Compilation);
        if (symbols is null)
            return;

        context.RegisterOperationAction(
            operationContext => AnalyzeInvocation(operationContext, symbols),
            OperationKind.Invocation
        );
    }

    /// <summary>
    /// Reports NCR0008 at the whole call when it invokes <c>AddRegistrationMarker</c> of
    /// <c>ServiceCollectionExtensions</c> in a constructor or member initializer of a class derived from the
    /// <c>ServiceBuilder&lt;TMarker&gt;</c> of the call's own type argument.
    /// </summary>
    /// <param name="context">The context of the invocation, through which the diagnostic is reported.</param>
    /// <param name="symbols">The compilation's registration symbols.</param>
    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        RegistrationSymbols symbols
    )
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;
        if (!symbols.IsExtension(method, AddRegistrationMarkerName))
            return;

        // The derived builder's constructor and its field and property initializers run with the base constructor.
        var owner = context.ContainingSymbol;
        if (
            owner
            is not (
                IMethodSymbol { MethodKind: MethodKind.Constructor }
                or IFieldSymbol
                or IPropertySymbol
            )
        )
            return;

        var marker = method.TypeArguments[0];
        if (!DerivesFromBuilderOf(owner.ContainingType, marker, symbols))
            return;

        var location = invocation.Syntax.GetLocation();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.MarkerRegisteredByDerivedBuilder,
            location,
            marker.Name
        );
        context.ReportDiagnostic(diagnostic);
    }

    /// <summary>
    /// Returns whether <paramref name="type"/> derives, at any depth, from the <c>ServiceBuilder&lt;TMarker&gt;</c> of
    /// <paramref name="marker"/>.
    /// </summary>
    /// <param name="type">The class that makes the call.</param>
    /// <param name="marker">The call's type argument.</param>
    /// <param name="symbols">The compilation's registration symbols.</param>
    /// <returns><see langword="true"/> when it does; otherwise, <see langword="false"/>.</returns>
    private static bool DerivesFromBuilderOf(
        INamedTypeSymbol type,
        ITypeSymbol marker,
        RegistrationSymbols symbols
    )
    {
        for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (
                SymbolEqualityComparer.Default.Equals(
                    baseType.OriginalDefinition,
                    symbols.ServiceBuilderType
                ) && SymbolEqualityComparer.Default.Equals(baseType.TypeArguments[0], marker)
            )
                return true;
        }

        return false;
    }
}
