// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Reports NCR0001, a call to a <c>Bind</c> overload of <c>ConfigurationBinder</c>, in a compilation that references
/// NCode.Registration.
/// </summary>
// See ADR-1005 and ADR-1026.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class BindStrictlyAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The name every <c>Bind</c> overload of <c>ConfigurationBinder</c> shares, which the invoked method must have.
    /// </summary>
    private const string BindName = "Bind";

    /// <summary>
    /// The metadata name of <c>ConfigurationBinder</c>, the type that must declare the invoked method, so a <c>Bind</c>
    /// method of any other type is not reported.
    /// </summary>
    private const string BinderTypeName = "Microsoft.Extensions.Configuration.ConfigurationBinder";

    /// <summary>
    /// The metadata name of the NCode.Registration type that declares <c>BindStrictly</c>: the rule reports only in a
    /// compilation that resolves it, since only there can the call it suggests be made.
    /// </summary>
    private const string RegistrationTypeName =
        "NCode.Registration.StrictConfigurationBindingExtensions";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [DiagnosticDescriptors.BindInsteadOfBindStrictly];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    /// <summary>
    /// Registers <see cref="AnalyzeInvocation"/> for every invocation of a compilation that references
    /// NCode.Registration, with the compilation's <c>ConfigurationBinder</c> type, and registers nothing in any other
    /// compilation.
    /// </summary>
    private static void OnCompilationStart(CompilationStartAnalysisContext context)
    {
        var compilation = context.Compilation;
        if (compilation.GetTypeByMetadataName(RegistrationTypeName) is null)
            return;

        var binderType = compilation.GetTypeByMetadataName(BinderTypeName);
        context.RegisterOperationAction(
            operationContext => AnalyzeInvocation(operationContext, binderType),
            OperationKind.Invocation
        );
    }

    /// <summary>
    /// Reports NCR0001 at the whole call when the invoked method is named <c>Bind</c> and <c>ConfigurationBinder</c>
    /// declares it.
    /// </summary>
    /// <param name="context">The context of the invocation, through which the diagnostic is reported.</param>
    /// <param name="binderType">
    /// The compilation's <c>ConfigurationBinder</c> type, or <see langword="null"/> when the compilation doesn't
    /// resolve it, so that no invoked method's containing type matches it and nothing is reported.
    /// </param>
    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        INamedTypeSymbol? binderType
    )
    {
        var method = ((IInvocationOperation)context.Operation).TargetMethod;
        if (
            method.Name != BindName
            || !SymbolEqualityComparer.Default.Equals(method.ContainingType, binderType)
        )
            return;

        var location = context.Operation.Syntax.GetLocation();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.BindInsteadOfBindStrictly,
            location
        );
        context.ReportDiagnostic(diagnostic);
    }
}
