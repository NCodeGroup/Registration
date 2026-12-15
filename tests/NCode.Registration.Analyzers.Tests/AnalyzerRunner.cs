// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace NCode.Registration.Analyzers.Tests;

/// <summary>
/// Compiles a test's C# source against the assemblies the test host loaded and runs one analyzer over it, or none, so
/// each rule's tests build a compilation that references NCode.Registration, or one that doesn't, the same way.
/// </summary>
internal static class AnalyzerRunner
{
    private const string RegistrationAssemblyName = "NCode.Registration";

    private static ImmutableArray<string> ReferencePaths { get; } = ReadReferencePaths();

    private static ImmutableArray<MetadataReference> AllReferences { get; } =
    [.. ReferencePaths.Select(path => MetadataReference.CreateFromFile(path))];

    private static ImmutableArray<MetadataReference> ReferencesWithoutRegistration { get; } =
    [
        .. ReferencePaths
            .Where(path => !IsRegistration(path))
            .Select(path => MetadataReference.CreateFromFile(path)),
    ];

    /// <summary>
    /// Returns the diagnostics <paramref name="analyzer"/> reports in <paramref name="source"/>, compiled with a
    /// reference to NCode.Registration.
    /// </summary>
    /// <exception cref="InvalidOperationException">The source doesn't compile.</exception>
    public static ValueTask<ImmutableArray<Diagnostic>> AnalyzeAsync(
        DiagnosticAnalyzer analyzer,
        string source,
        CancellationToken cancellationToken
    ) => RunAsync(analyzer, source, AllReferences, cancellationToken);

    /// <summary>
    /// Returns the diagnostics <paramref name="analyzer"/> reports in <paramref name="source"/>, compiled without a
    /// reference to NCode.Registration.
    /// </summary>
    /// <exception cref="InvalidOperationException">The source doesn't compile.</exception>
    public static ValueTask<ImmutableArray<Diagnostic>> AnalyzeWithoutRegistrationAsync(
        DiagnosticAnalyzer analyzer,
        string source,
        CancellationToken cancellationToken
    ) => RunAsync(analyzer, source, ReferencesWithoutRegistration, cancellationToken);

    /// <summary>
    /// Compiles <paramref name="source"/> with a reference to NCode.Registration, and runs no analyzer over it.
    /// </summary>
    /// <exception cref="InvalidOperationException">The source doesn't compile.</exception>
    public static void Compile(string source, CancellationToken cancellationToken) =>
        CreateCompilation(source, AllReferences, cancellationToken);

    private static async ValueTask<ImmutableArray<Diagnostic>> RunAsync(
        DiagnosticAnalyzer analyzer,
        string source,
        ImmutableArray<MetadataReference> references,
        CancellationToken cancellationToken
    )
    {
        var compilation = CreateCompilation(source, references, cancellationToken);
        var withAnalyzers = compilation.WithAnalyzers([analyzer]);
        return await withAnalyzers.GetAnalyzerDiagnosticsAsync(cancellationToken);
    }

    private static CSharpCompilation CreateCompilation(
        string source,
        ImmutableArray<MetadataReference> references,
        CancellationToken cancellationToken
    )
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken);
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        var compilation = CSharpCompilation.Create(
            "AnalyzerTest",
            [syntaxTree],
            references,
            options
        );
        ThrowOnErrors(compilation, cancellationToken);
        return compilation;
    }

    // A source that doesn't compile would report nothing for a reason other than the rule under test.
    private static void ThrowOnErrors(Compilation compilation, CancellationToken cancellationToken)
    {
        var errors = compilation
            .GetDiagnostics(cancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.ToString())
            .ToList();
        if (errors.Count == 0)
            return;

        var lines = string.Join(Environment.NewLine, errors);
        throw new InvalidOperationException(
            $"The test's source doesn't compile:{Environment.NewLine}{lines}"
        );
    }

    private static ImmutableArray<string> ReadReferencePaths()
    {
        var paths =
            AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string
            ?? throw new InvalidOperationException(
                "The test host lists no trusted platform assemblies."
            );
        return [.. paths.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)];
    }

    private static bool IsRegistration(string path) =>
        Path.GetFileNameWithoutExtension(path) == RegistrationAssemblyName;
}
