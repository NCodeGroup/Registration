// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Microsoft.CodeAnalysis;
using Xunit;

namespace NCode.Registration.Analyzers.Tests;

public sealed class MarkerRegisteredByDerivedBuilderAnalyzerTests
{
    private const string Smell =
        "public sealed class AuditBuilder : ServiceBuilder<AuditLibrary> { public AuditBuilder(IServiceCollection services) : base(services) => services.AddRegistrationMarker<AuditLibrary>(); }";

    #region SupportedDiagnostics Property Tests

    [Fact]
    public void SupportedDiagnostics_WhenRead_IsNcr0008AsAWarningWithItsHelpLink()
    {
        const string helpLink = "https://registration.ncode.io/reference/analyzers/#ncr0008";
        var analyzer = new MarkerRegisteredByDerivedBuilderAnalyzer();

        var descriptor = Assert.Single(analyzer.SupportedDiagnostics);

        Assert.Equal("NCR0008", descriptor.Id);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(helpLink, descriptor.HelpLinkUri);
    }

    #endregion

    #region Initialize Tests

    [Theory]
    [InlineData(Smell, "services.AddRegistrationMarker<AuditLibrary>()")]
    // A property's initializer.
    [InlineData(
        "public sealed class AuditBuilder(IServiceCollection services) : ServiceBuilder<AuditLibrary>(services) { public IServiceCollection Services { get; } = services.AddRegistrationMarker<AuditLibrary>(); }",
        "services.AddRegistrationMarker<AuditLibrary>()"
    )]
    // A field's initializer.
    [InlineData(
        "public sealed class AuditBuilder(IServiceCollection services) : ServiceBuilder<AuditLibrary>(services) { public readonly IServiceCollection Services = services.AddRegistrationMarker<AuditLibrary>(); }",
        "services.AddRegistrationMarker<AuditLibrary>()"
    )]
    // A class derived from a class derived from ServiceBuilder<TMarker>.
    [InlineData(
        "public class AuditBuilder(IServiceCollection services) : ServiceBuilder<AuditLibrary>(services); public sealed class FileAuditBuilder : AuditBuilder { public FileAuditBuilder(IServiceCollection services) : base(services) => services.AddRegistrationMarker<AuditLibrary>(); }",
        "services.AddRegistrationMarker<AuditLibrary>()"
    )]
    // A call through the static class, which no extension block contains.
    [InlineData(
        "public sealed class AuditBuilder : ServiceBuilder<AuditLibrary> { public AuditBuilder(IServiceCollection services) : base(services) => ServiceCollectionExtensions.AddRegistrationMarker<AuditLibrary>(services); }",
        "ServiceCollectionExtensions.AddRegistrationMarker<AuditLibrary>(services)"
    )]
    public async Task Initialize_WhenADerivedBuilderRegistersItsMarker_ReportsNcr0008OnTheCall(
        string declarations,
        string expected
    )
    {
        var source = MarkerSource.Build(declarations);
        var analyzer = new MarkerRegisteredByDerivedBuilderAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0008", diagnostic.Id);
        var span = diagnostic.Location.SourceSpan;
        var reported = source[span.Start..span.End];
        Assert.Equal(expected, reported);
        var message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
        Assert.Contains(
            "the ServiceBuilder<AuditLibrary> constructor",
            message,
            StringComparison.Ordinal
        );
    }

    [Theory]
    // What to write instead: nothing, since the base constructor registers the marker.
    [InlineData(
        "public sealed class AuditBuilder(IServiceCollection services) : ServiceBuilder<AuditLibrary>(services);"
    )]
    // A method of the derived builder.
    [InlineData(
        "public sealed class AuditBuilder(IServiceCollection services) : ServiceBuilder<AuditLibrary>(services) { public void Register() => ServiceCollection.AddRegistrationMarker<AuditLibrary>(); }"
    )]
    // Another marker than the builder's own.
    [InlineData(
        "public sealed class AuditBuilder : ServiceBuilder<AuditLibrary> { public AuditBuilder(IServiceCollection services) : base(services) => services.AddRegistrationMarker<ClockLibrary>(); }"
    )]
    // A class not derived from ServiceBuilder<TMarker>.
    [InlineData(
        "public sealed class AuditSetup { public AuditSetup(IServiceCollection services) => services.AddRegistrationMarker<AuditLibrary>(); }"
    )]
    public async Task Initialize_WhenNoDerivedBuilderRegistersItsMarker_ReportsNothing(
        string declarations
    )
    {
        var source = MarkerSource.Build(declarations);
        var analyzer = new MarkerRegisteredByDerivedBuilderAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenNCodeRegistrationIsNotReferenced_ReportsNothing()
    {
        var analyzer = new MarkerRegisteredByDerivedBuilderAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeWithoutRegistrationAsync(
            analyzer,
            MarkerSource.WithoutRegistration,
            cancellationToken
        );

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenTheSmellIsInGeneratedCode_ReportsNothing()
    {
        var source = "// <auto-generated/>\n" + MarkerSource.Build(Smell);
        var analyzer = new MarkerRegisteredByDerivedBuilderAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    #endregion
}
