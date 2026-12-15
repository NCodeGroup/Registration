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
    private const string BindName = "Bind";
    private const string BinderTypeName = "Microsoft.Extensions.Configuration.ConfigurationBinder";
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
