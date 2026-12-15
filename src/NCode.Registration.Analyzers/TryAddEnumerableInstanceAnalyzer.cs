// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Reports NCR0004, <c>TryAddEnumerable</c> of a descriptor that <c>ServiceDescriptor.Singleton</c> makes from an
/// instance, in a compilation that references NCode.Registration.
/// </summary>
// See ADR-1026 and the Pitfalls of Write a library registration.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class TryAddEnumerableInstanceAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [DiagnosticDescriptors.InstanceDescriptorInsteadOfTryAddEnumerableInstance];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    /// <summary>
    /// Registers <see cref="AnalyzeInvocation"/> for every invocation of a compilation that references
    /// NCode.Registration, with the compilation's <see cref="DescriptorFactoryFinder"/>, and registers nothing in any
    /// other compilation.
    /// </summary>
    /// <param name="context">
    /// The context of the compilation, whose types the finder reads and on which the invocation action is registered.
    /// </param>
    private static void OnCompilationStart(CompilationStartAnalysisContext context)
    {
        var finder = DescriptorFactoryFinder.Create(context.Compilation);
        if (finder is null)
            return;

        context.RegisterOperationAction(
            operationContext => AnalyzeInvocation(operationContext, finder),
            OperationKind.Invocation
        );
    }

    /// <summary>
    /// Reports NCR0004 at the whole call when the invocation is <c>TryAddEnumerable</c> of a descriptor that a
    /// <c>ServiceDescriptor</c> method makes from one instance.
    /// </summary>
    /// <param name="context">The context of the invocation, through which the diagnostic is reported.</param>
    /// <param name="finder">The finder of the descriptor's <c>ServiceDescriptor</c> method.</param>
    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        DescriptorFactoryFinder finder
    )
    {
        var invocation = (IInvocationOperation)context.Operation;
        var factory = finder.FindFactory(invocation);
        if (factory is null || !TakesOneInstance(factory))
            return;

        var location = invocation.Syntax.GetLocation();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.InstanceDescriptorInsteadOfTryAddEnumerableInstance,
            location
        );
        context.ReportDiagnostic(diagnostic);
    }

    /// <summary>
    /// Returns whether <paramref name="factory"/> takes one parameter whose type is its own type parameter, as
    /// <c>ServiceDescriptor.Singleton&lt;TService&gt;(TService)</c> does, so that a method that takes a factory
    /// delegate, or a key before the instance, doesn't count: <c>TryAddEnumerableInstance</c> takes neither.
    /// </summary>
    /// <param name="factory">The <c>ServiceDescriptor</c> method whose call is the descriptor.</param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="factory"/> takes one parameter whose type is its own type parameter;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    private static bool TakesOneInstance(IMethodSymbol factory)
    {
        var parameters = factory.OriginalDefinition.Parameters;
        return parameters.Length == 1 && parameters[0].Type.TypeKind == TypeKind.TypeParameter;
    }
}
