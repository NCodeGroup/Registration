// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Reports NCR0003, <c>TryAddEnumerable</c> of a descriptor that a <c>ServiceDescriptor</c> method makes from a service
/// type and an implementation type, in a compilation that references NCode.Registration.
/// </summary>
// See ADR-1009 and ADR-1026.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class TryAddEnumerableLifetimeAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The number of type arguments of a <c>ServiceDescriptor</c> method that makes a descriptor from a service type
    /// and an implementation type, which the method whose call is the descriptor must have.
    /// </summary>
    private const int TypePairCount = 2;

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [DiagnosticDescriptors.TypeDescriptorInsteadOfTryAddEnumerableLifetime];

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
    /// Reports NCR0003 at the whole call when the invocation is <c>TryAddEnumerable</c> of a descriptor that a
    /// <c>ServiceDescriptor</c> method makes from two type arguments and, for a keyed descriptor, a key.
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
        if (
            factory is null
            || factory.TypeArguments.Length != TypePairCount
            || !TakesOnlyKeys(factory)
        )
            return;

        var location = invocation.Syntax.GetLocation();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.TypeDescriptorInsteadOfTryAddEnumerableLifetime,
            location,
            factory.Name
        );
        context.ReportDiagnostic(diagnostic);
    }

    /// <summary>
    /// Returns whether every parameter of <paramref name="factory"/> is an <see cref="object"/>, the key of a keyed
    /// descriptor, so that a method that also takes a factory delegate doesn't count: no <c>TryAddEnumerable…</c>
    /// method of NCode.Registration takes one.
    /// </summary>
    /// <param name="factory">The <c>ServiceDescriptor</c> method whose call is the descriptor.</param>
    /// <returns>
    /// <see langword="true"/> when every parameter of <paramref name="factory"/> is an <see cref="object"/>, or it has
    /// none; otherwise, <see langword="false"/>.
    /// </returns>
    private static bool TakesOnlyKeys(IMethodSymbol factory)
    {
        foreach (var parameter in factory.Parameters)
        {
            if (parameter.Type.SpecialType != SpecialType.System_Object)
                return false;
        }

        return true;
    }
}
