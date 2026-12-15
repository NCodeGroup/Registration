// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Reports NCR0006, a call to <c>IsRegistered&lt;TMarker&gt;()</c> or <c>GetBuilder&lt;TMarker&gt;()</c> on an
/// <c>IServiceCollection</c> in a method that returns an <c>IServiceBuilder&lt;T&gt;</c>, or in a lambda or local
/// function inside such a method, in a compilation that references NCode.Registration.
/// </summary>
// See ADR-1004, ADR-1012 and ADR-1026.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class RunTimePrerequisiteCheckAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The name of the <c>ServiceCollectionExtensions</c> method that asks whether a library is registered.
    /// </summary>
    private const string IsRegisteredName = "IsRegistered";

    /// <summary>
    /// The name of the <c>ServiceCollectionExtensions</c> method that recovers a registered library's builder.
    /// </summary>
    private const string GetBuilderName = "GetBuilder";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [DiagnosticDescriptors.RunTimePrerequisiteCheck];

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
    /// Reports NCR0006 at the whole call when it invokes <c>IsRegistered</c> or <c>GetBuilder</c> of
    /// <c>ServiceCollectionExtensions</c> in a method whose return type is or implements an
    /// <c>IServiceBuilder&lt;T&gt;</c>, or in a lambda or local function inside such a method.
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
        if (
            !symbols.IsExtension(method, IsRegisteredName)
            && !symbols.IsExtension(method, GetBuilderName)
        )
            return;

        // ContainingSymbol is the member whose body holds the operation, never a lambda or a local function inside it,
        // so a call in either reads the return type of the method that declares it.
        if (context.ContainingSymbol is not IMethodSymbol { ReturnType: var returnType })
            return;

        var builderMarkers = symbols.FindBuilderMarkers(returnType);
        if (!builderMarkers.Any())
            return;

        var location = invocation.Syntax.GetLocation();
        var marker = method.TypeArguments[0];
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.RunTimePrerequisiteCheck,
            location,
            method.Name,
            marker.Name
        );
        context.ReportDiagnostic(diagnostic);
    }
}
