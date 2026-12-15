// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace NCode.Registration.Analyzers;

/// <summary>
/// Reports NCR0010, an <c>UnconditionalSuppressMessage</c> for <c>IL2026</c> or <c>IL3050</c> on a member that calls
/// <c>BindStrictly</c> or <c>AddStrictOptions</c>, in a compilation that references NCode.Registration.
/// </summary>
// See ADR-1014 and ADR-1026.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class StrictBindingSuppressionAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The metadata name of the attribute whose suppression the trimmer honors, so a <c>SuppressMessage</c>, which it
    /// ignores, is not reported.
    /// </summary>
    private const string SuppressionTypeName =
        "System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessageAttribute";

    /// <summary>
    /// The ID of the warning a call to a member that requires unreferenced code raises.
    /// </summary>
    private const string UnreferencedCodeWarningId = "IL2026";

    /// <summary>
    /// The ID of the warning a call to a member that requires dynamic code raises.
    /// </summary>
    private const string DynamicCodeWarningId = "IL3050";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [DiagnosticDescriptors.SuppressedStrictBindingWarning];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    /// <summary>
    /// Registers <see cref="AnalyzeOperationBlock"/> for every member of a compilation that references
    /// NCode.Registration, and registers nothing in any other compilation.
    /// </summary>
    private static void OnCompilationStart(CompilationStartAnalysisContext context)
    {
        var compilation = context.Compilation;
        var methods = StrictBindingMethods.Find(compilation);
        if (methods is null)
            return;

        var suppressionType = compilation.GetTypeByMetadataName(SuppressionTypeName);
        context.RegisterOperationBlockAction(blockContext =>
            AnalyzeOperationBlock(blockContext, suppressionType, methods)
        );
    }

    /// <summary>
    /// Reports NCR0010 at each suppression of <c>IL2026</c> or <c>IL3050</c> on the member whose body the context
    /// holds, or on the property or event whose accessor it is, when that body calls <c>BindStrictly</c> or
    /// <c>AddStrictOptions</c>.
    /// </summary>
    /// <param name="context">The context of the member's body, through which each diagnostic is reported.</param>
    /// <param name="suppressionType">
    /// The compilation's <c>UnconditionalSuppressMessageAttribute</c> type, or <see langword="null"/> when the
    /// compilation doesn't resolve it, so that no attribute matches it and nothing is reported.
    /// </param>
    /// <param name="methods">The compilation's strict binding methods.</param>
    private static void AnalyzeOperationBlock(
        OperationBlockAnalysisContext context,
        INamedTypeSymbol? suppressionType,
        StrictBindingMethods methods
    )
    {
        var suppressions = FindSuppressions(context.OwningSymbol, suppressionType);
        if (suppressions.IsEmpty)
            return;

        var operations = context.OperationBlocks.SelectMany(block => block.DescendantsAndSelf());
        var calls = operations.OfType<IInvocationOperation>();
        if (!calls.Any(call => methods.IsBindStrictlyOrAddStrictOptions(call.TargetMethod)))
            return;

        foreach (var suppression in suppressions)
        {
            var reference = suppression.ApplicationSyntaxReference;
            if (reference is null)
                continue;

            var syntax = reference.GetSyntax(context.CancellationToken);
            var location = syntax.GetLocation();
            var diagnostic = Diagnostic.Create(
                DiagnosticDescriptors.SuppressedStrictBindingWarning,
                location
            );
            context.ReportDiagnostic(diagnostic);
        }
    }

    /// <summary>
    /// Returns the suppressions of <c>IL2026</c> or <c>IL3050</c> that <paramref name="symbol"/> carries, and, for an
    /// accessor, that its property or event carries.
    /// </summary>
    private static ImmutableArray<AttributeData> FindSuppressions(
        ISymbol symbol,
        INamedTypeSymbol? suppressionType
    )
    {
        var attributes = symbol.GetAttributes();
        if (symbol is IMethodSymbol { AssociatedSymbol: { } associated })
        {
            var associatedAttributes = associated.GetAttributes();
            attributes = attributes.AddRange(associatedAttributes);
        }

        return [.. attributes.Where(attribute => IsSuppression(attribute, suppressionType))];
    }

    /// <summary>
    /// Returns whether <paramref name="attribute"/> is an <c>UnconditionalSuppressMessage</c> whose check ID, before
    /// an optional <c>:</c> and its justification, is <c>IL2026</c> or <c>IL3050</c>.
    /// </summary>
    private static bool IsSuppression(AttributeData attribute, INamedTypeSymbol? suppressionType)
    {
        if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, suppressionType))
            return false;

        // The check ID is the constructor's last argument, which an attribute that doesn't compile may lack.
        if (attribute.ConstructorArguments.LastOrDefault().Value is not string checkId)
            return false;

        var separator = checkId.IndexOf(':');
        var warningId = separator < 0 ? checkId : checkId.Substring(0, separator);
        return warningId is UnreferencedCodeWarningId or DynamicCodeWarningId;
    }
}
