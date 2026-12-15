// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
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
    /// Registers <see cref="AnalyzeOperationBlock"/> for every member, and <see cref="OnTypeStart"/> for every type,
    /// of a compilation that references NCode.Registration, and registers nothing in any other compilation.
    /// </summary>
    /// <param name="context">The context of the compilation, through which the actions are registered.</param>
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
        context.RegisterSymbolStartAction(
            typeContext => OnTypeStart(typeContext, suppressionType, methods),
            SymbolKind.NamedType
        );
    }

    /// <summary>
    /// Reports NCR0010 at each suppression of <c>IL2026</c> or <c>IL3050</c> on the method or field whose body the
    /// context holds, when that body calls <c>BindStrictly</c> or <c>AddStrictOptions</c>.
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
        // A property's or event's suppressions are reported by OnTypeStart, once however many of its bodies call
        // BindStrictly or AddStrictOptions, so a body it owns itself, its initializer, reports nothing here.
        var owner = context.OwningSymbol;
        if (owner is IPropertySymbol or IEventSymbol)
            return;

        var suppressions = FindSuppressions(owner, suppressionType);
        if (suppressions.IsEmpty)
            return;

        if (!CallsStrictBinding(context, methods))
            return;

        var diagnostics = CreateDiagnostics(suppressions, context.CancellationToken);
        foreach (var diagnostic in diagnostics)
            context.ReportDiagnostic(diagnostic);
    }

    /// <summary>
    /// Registers, for one type, the recording of each of its properties and events that carries a suppression of
    /// <c>IL2026</c> or <c>IL3050</c> and has an accessor or initializer that calls <c>BindStrictly</c> or
    /// <c>AddStrictOptions</c>, and the reporting of NCR0010 at each such suppression once, at the type's end.
    /// </summary>
    /// <param name="context">The context of the type, through which its actions are registered.</param>
    /// <param name="suppressionType">
    /// The compilation's <c>UnconditionalSuppressMessageAttribute</c> type, or <see langword="null"/> when the
    /// compilation doesn't resolve it, so that no attribute matches it and nothing is reported.
    /// </param>
    /// <param name="methods">The compilation's strict binding methods.</param>
    private static void OnTypeStart(
        SymbolStartAnalysisContext context,
        INamedTypeSymbol? suppressionType,
        StrictBindingMethods methods
    )
    {
        // Keyed by the property or event, so its suppressions are reported once however many of its bodies call
        // BindStrictly or AddStrictOptions.
        var recorded = new ConcurrentDictionary<ISymbol, ImmutableArray<AttributeData>>(
            SymbolEqualityComparer.Default
        );
        context.RegisterOperationBlockAction(blockContext =>
        {
            var propertyOrEvent = FindPropertyOrEvent(blockContext.OwningSymbol);
            if (propertyOrEvent is null)
                return;

            var suppressions = FindSuppressions(propertyOrEvent, suppressionType);
            if (suppressions.IsEmpty)
                return;

            if (CallsStrictBinding(blockContext, methods))
                recorded.TryAdd(propertyOrEvent, suppressions);
        });
        context.RegisterSymbolEndAction(endContext =>
        {
            foreach (var suppressions in recorded.Values)
            {
                var diagnostics = CreateDiagnostics(suppressions, endContext.CancellationToken);
                foreach (var diagnostic in diagnostics)
                    endContext.ReportDiagnostic(diagnostic);
            }
        });
    }

    /// <summary>
    /// Returns <paramref name="owner"/> when it is a property or event, the property or event whose accessor it is,
    /// or <see langword="null"/> for any other member.
    /// </summary>
    /// <param name="owner">The member that owns an operation block.</param>
    /// <returns>
    /// The property or event that <paramref name="owner"/> is or whose accessor it is, or <see langword="null"/>
    /// when it is neither, such as a method or a field.
    /// </returns>
    private static ISymbol? FindPropertyOrEvent(ISymbol owner) =>
        owner switch
        {
            IPropertySymbol or IEventSymbol => owner,
            IMethodSymbol { AssociatedSymbol: { } associated } => associated,
            _ => null,
        };

    /// <summary>
    /// Returns whether the body the context holds calls <c>BindStrictly</c> or <c>AddStrictOptions</c>.
    /// </summary>
    /// <param name="context">The context of a member's body, whose operation blocks are searched.</param>
    /// <param name="methods">The compilation's strict binding methods.</param>
    /// <returns>
    /// <see langword="true"/> when an invocation in one of the context's operation blocks calls
    /// NCode.Registration's <c>BindStrictly</c> or <c>AddStrictOptions</c>; otherwise, <see langword="false"/>.
    /// </returns>
    private static bool CallsStrictBinding(
        OperationBlockAnalysisContext context,
        StrictBindingMethods methods
    )
    {
        var operations = context.OperationBlocks.SelectMany(block => block.DescendantsAndSelf());
        var calls = operations.OfType<IInvocationOperation>();
        return calls.Any(call => methods.IsBindStrictlyOrAddStrictOptions(call.TargetMethod));
    }

    /// <summary>
    /// Returns an NCR0010 diagnostic at each of <paramref name="suppressions"/>.
    /// </summary>
    /// <param name="suppressions">The suppressions of <c>IL2026</c> or <c>IL3050</c> to report.</param>
    /// <param name="cancellationToken">The token that cancels reading each suppression's syntax.</param>
    /// <returns>
    /// An NCR0010 diagnostic at each suppression's attribute in source, in the order of
    /// <paramref name="suppressions"/>, leaving out a suppression that has no syntax.
    /// </returns>
    private static IEnumerable<Diagnostic> CreateDiagnostics(
        ImmutableArray<AttributeData> suppressions,
        CancellationToken cancellationToken
    )
    {
        foreach (var suppression in suppressions)
        {
            var reference = suppression.ApplicationSyntaxReference;
            if (reference is null)
                continue;

            var syntax = reference.GetSyntax(cancellationToken);
            var location = syntax.GetLocation();
            yield return Diagnostic.Create(
                DiagnosticDescriptors.SuppressedStrictBindingWarning,
                location
            );
        }
    }

    /// <summary>
    /// Returns the suppressions of <c>IL2026</c> or <c>IL3050</c> that <paramref name="symbol"/> carries.
    /// </summary>
    /// <param name="symbol">The member whose attributes are read.</param>
    /// <param name="suppressionType">
    /// The compilation's <c>UnconditionalSuppressMessageAttribute</c> type, or <see langword="null"/> when the
    /// compilation doesn't resolve it, so that no attribute matches it.
    /// </param>
    /// <returns>
    /// The attributes of <paramref name="symbol"/> that suppress <c>IL2026</c> or <c>IL3050</c>, in the order it
    /// carries them, or an empty array when it carries none.
    /// </returns>
    private static ImmutableArray<AttributeData> FindSuppressions(
        ISymbol symbol,
        INamedTypeSymbol? suppressionType
    )
    {
        var attributes = symbol.GetAttributes();
        return [.. attributes.Where(attribute => IsSuppression(attribute, suppressionType))];
    }

    /// <summary>
    /// Returns whether <paramref name="attribute"/> is an <c>UnconditionalSuppressMessage</c> whose check ID, before
    /// an optional <c>:</c> and its justification, is <c>IL2026</c> or <c>IL3050</c>.
    /// </summary>
    /// <param name="attribute">An attribute a member carries.</param>
    /// <param name="suppressionType">
    /// The compilation's <c>UnconditionalSuppressMessageAttribute</c> type, or <see langword="null"/> when the
    /// compilation doesn't resolve it, so that no attribute matches it.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="attribute"/> is an <c>UnconditionalSuppressMessage</c> whose
    /// check ID is <c>IL2026</c> or <c>IL3050</c>, with or without a justification; otherwise,
    /// <see langword="false"/>.
    /// </returns>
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
