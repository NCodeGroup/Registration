// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Reports NCR0009, a parameter whose type implements <c>IRegistrationMarker&lt;T&gt;</c>, in a compilation that
/// references NCode.Registration.
/// </summary>
// See ADR-1004 and ADR-1026.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class MarkerParameterAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [DiagnosticDescriptors.MarkerParameter];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    /// <summary>
    /// Registers <see cref="AnalyzeParameter"/> for every parameter of a compilation that references
    /// NCode.Registration, and registers nothing in any other compilation.
    /// </summary>
    /// <param name="context">The context of the compilation, through which the action is registered.</param>
    private static void OnCompilationStart(CompilationStartAnalysisContext context)
    {
        var symbols = RegistrationSymbols.Find(context.Compilation);
        if (symbols is null)
            return;

        context.RegisterSyntaxNodeAction(
            nodeContext => AnalyzeParameter(nodeContext, symbols),
            SyntaxKind.Parameter
        );
    }

    /// <summary>
    /// Reports NCR0009 at the whole parameter when it writes a type that implements
    /// <c>IRegistrationMarker&lt;T&gt;</c>.
    /// </summary>
    /// <param name="context">The context of the parameter, through which the diagnostic is reported.</param>
    /// <param name="symbols">The compilation's registration symbols.</param>
    private static void AnalyzeParameter(
        SyntaxNodeAnalysisContext context,
        RegistrationSymbols symbols
    )
    {
        // An implicitly typed lambda parameter takes its type from the delegate, which the parameter doesn't write.
        var syntax = (ParameterSyntax)context.Node;
        if (syntax.Type is null)
            return;

        var parameter = context.SemanticModel.GetDeclaredSymbol(syntax, context.CancellationToken);
        if (parameter is null || !symbols.IsMarker(parameter.Type))
            return;

        var location = syntax.GetLocation();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.MarkerParameter,
            location,
            parameter.Type.Name
        );
        context.ReportDiagnostic(diagnostic);
    }
}
