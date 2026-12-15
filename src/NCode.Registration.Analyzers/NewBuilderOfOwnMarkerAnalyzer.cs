// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Reports NCR0007, a call to <c>NewBuilder&lt;TMarker&gt;()</c> on a builder whose own marker is <c>TMarker</c>, in a
/// compilation that references NCode.Registration.
/// </summary>
// See ADR-1026 and the guide Require another library.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class NewBuilderOfOwnMarkerAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The name of the builder method that registers a marker and returns its builder.
    /// </summary>
    private const string NewBuilderName = "NewBuilder";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [DiagnosticDescriptors.NewBuilderOfOwnMarker];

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
    /// Reports NCR0007 at the whole call when it invokes the <c>NewBuilder</c> that <c>IServiceBuilder</c> or
    /// <c>ServiceBuilder&lt;TMarker&gt;</c> declares, on a receiver that is or implements the
    /// <c>IServiceBuilder&lt;T&gt;</c> of the call's own type argument.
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
        if (method.Name != NewBuilderName || !IsBuilderMethod(method, symbols))
            return;

        if (invocation.Instance?.Type is not { } receiverType)
            return;

        var marker = method.TypeArguments[0];
        var builderMarkers = symbols.FindBuilderMarkers(receiverType);
        if (!builderMarkers.Contains(marker, SymbolEqualityComparer.Default))
            return;

        var location = invocation.Syntax.GetLocation();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.NewBuilderOfOwnMarker,
            location,
            marker.Name
        );
        context.ReportDiagnostic(diagnostic);
    }

    /// <summary>
    /// Returns whether <c>IServiceBuilder</c> or <c>ServiceBuilder&lt;TMarker&gt;</c> declares
    /// <paramref name="method"/>.
    /// </summary>
    /// <param name="method">The method a call invokes.</param>
    /// <param name="symbols">The compilation's registration symbols.</param>
    /// <returns>
    /// <see langword="true"/> when it does; otherwise, <see langword="false"/>, as for another type's method.
    /// </returns>
    private static bool IsBuilderMethod(IMethodSymbol method, RegistrationSymbols symbols)
    {
        var declaringType = method.ContainingType.OriginalDefinition;
        return SymbolEqualityComparer.Default.Equals(declaringType, symbols.UntypedBuilderType)
            || SymbolEqualityComparer.Default.Equals(declaringType, symbols.ServiceBuilderType);
    }
}
