// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Reports NCR0002, a call to <c>OptionsBuilder&lt;TOptions&gt;.Configure</c> with a delegate that calls
/// <c>BindStrictly</c>, in a compilation that references NCode.Registration.
/// </summary>
// See ADR-1010 and ADR-1026.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class ConfigureWithBindStrictlyAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The name every <c>Configure</c> overload of <c>OptionsBuilder&lt;TOptions&gt;</c> shares.
    /// </summary>
    private const string ConfigureName = "Configure";

    /// <summary>
    /// The metadata name of <c>OptionsBuilder&lt;TOptions&gt;</c>, whose constructed types must declare the invoked
    /// method, so a <c>Configure</c> method of any other type is not reported.
    /// </summary>
    private const string OptionsBuilderTypeName = "Microsoft.Extensions.Options.OptionsBuilder`1";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [DiagnosticDescriptors.ConfigureInsteadOfAddStrictOptions];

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
        var compilation = context.Compilation;
        var methods = StrictBindingMethods.Find(compilation);
        if (methods is null)
            return;

        var optionsBuilderType = compilation.GetTypeByMetadataName(OptionsBuilderTypeName);
        context.RegisterOperationAction(
            operationContext => AnalyzeInvocation(operationContext, optionsBuilderType, methods),
            OperationKind.Invocation
        );
    }

    /// <summary>
    /// Reports NCR0002 at the whole call when the invoked method is a <c>Configure</c> of
    /// <c>OptionsBuilder&lt;TOptions&gt;</c> and one of its arguments is a lambda that calls <c>BindStrictly</c>.
    /// </summary>
    /// <param name="context">The context of the invocation, through which the diagnostic is reported.</param>
    /// <param name="optionsBuilderType">
    /// The compilation's <c>OptionsBuilder&lt;TOptions&gt;</c> type, or <see langword="null"/> when the compilation
    /// doesn't resolve it, so that no invoked method's containing type matches it and nothing is reported.
    /// </param>
    /// <param name="methods">The compilation's strict binding methods.</param>
    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        INamedTypeSymbol? optionsBuilderType,
        StrictBindingMethods methods
    )
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;
        if (
            method.Name != ConfigureName
            || !SymbolEqualityComparer.Default.Equals(
                method.ContainingType.OriginalDefinition,
                optionsBuilderType
            )
        )
            return;

        if (!invocation.Arguments.Any(argument => CallsBindStrictly(argument.Value, methods)))
            return;

        var location = invocation.Syntax.GetLocation();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.ConfigureInsteadOfAddStrictOptions,
            location
        );
        context.ReportDiagnostic(diagnostic);
    }

    /// <summary>
    /// Returns whether <paramref name="value"/> is a lambda whose body calls <c>BindStrictly</c>.
    /// </summary>
    /// <param name="value">The value of an argument of the <c>Configure</c> call.</param>
    /// <param name="methods">The compilation's strict binding methods.</param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="value"/> creates a delegate from a lambda whose body calls
    /// NCode.Registration's <c>BindStrictly</c>; otherwise, <see langword="false"/>, as for a method group.
    /// </returns>
    /// <remarks>
    /// A method group's body belongs to another member, which this rule doesn't follow.
    /// </remarks>
    private static bool CallsBindStrictly(IOperation value, StrictBindingMethods methods)
    {
        if (value is not IDelegateCreationOperation { Target: IAnonymousFunctionOperation lambda })
            return false;

        var calls = lambda.Body.Descendants().OfType<IInvocationOperation>();
        return calls.Any(call => methods.IsBindStrictly(call.TargetMethod));
    }
}
