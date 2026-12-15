// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Microsoft.CodeAnalysis;
using Xunit;

namespace NCode.Registration.Analyzers.Tests;

public sealed class RunTimePrerequisiteCheckAnalyzerTests
{
    private const string Smell =
        "public static class Audit { public static IServiceBuilder<AuditLibrary> Add(IServiceCollection services) { _ = services.IsRegistered<ClockLibrary>(); return services.NewBuilder<AuditLibrary>(); } }";

    #region SupportedDiagnostics Property Tests

    [Fact]
    public void SupportedDiagnostics_WhenRead_IsNcr0006AsAWarningWithItsHelpLink()
    {
        const string helpLink = "https://registration.ncode.io/reference/analyzers/#ncr0006";
        var analyzer = new RunTimePrerequisiteCheckAnalyzer();

        var descriptor = Assert.Single(analyzer.SupportedDiagnostics);

        Assert.Equal("NCR0006", descriptor.Id);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(helpLink, descriptor.HelpLinkUri);
    }

    #endregion

    #region Initialize Tests

    [Theory]
    [InlineData(Smell, "services.IsRegistered<ClockLibrary>()")]
    [InlineData(
        "public static class Audit { public static IServiceBuilder<AuditLibrary> Add(IServiceCollection services) { _ = services.GetBuilder<ClockLibrary>(); return services.NewBuilder<AuditLibrary>(); } }",
        "services.GetBuilder<ClockLibrary>()"
    )]
    [InlineData(
        "public static class Audit { public static IServiceBuilder<AuditLibrary> Add(IServiceCollection services) { _ = ServiceCollectionExtensions.IsRegistered<ClockLibrary>(services); return services.NewBuilder<AuditLibrary>(); } }",
        "ServiceCollectionExtensions.IsRegistered<ClockLibrary>(services)"
    )]
    // A method whose return type implements IServiceBuilder<T>, such as a composition root's builder interface.
    [InlineData(
        "public interface IAuditBuilder : IServiceBuilder<AuditLibrary>; public static class Audit { public static IAuditBuilder Add(IServiceCollection services) { _ = services.IsRegistered<ClockLibrary>(); throw new NotSupportedException(); } }",
        "services.IsRegistered<ClockLibrary>()"
    )]
    // A lambda inside a method that returns an IServiceBuilder<T>.
    [InlineData(
        "public static class Audit { public static IServiceBuilder<AuditLibrary> Add(IServiceCollection services) { Func<bool> hasClock = () => services.IsRegistered<ClockLibrary>(); _ = hasClock(); return services.NewBuilder<AuditLibrary>(); } }",
        "services.IsRegistered<ClockLibrary>()"
    )]
    // A local function inside a method that returns an IServiceBuilder<T>.
    [InlineData(
        "public static class Audit { public static IServiceBuilder<AuditLibrary> Add(IServiceCollection services) { _ = HasClock(); return services.NewBuilder<AuditLibrary>(); bool HasClock() => services.IsRegistered<ClockLibrary>(); } }",
        "services.IsRegistered<ClockLibrary>()"
    )]
    public async Task Initialize_WhenARegistrationChecksAPrerequisite_ReportsNcr0006OnTheCall(
        string declarations,
        string expected
    )
    {
        var source = MarkerSource.Build(declarations);
        var analyzer = new RunTimePrerequisiteCheckAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0006", diagnostic.Id);
        var span = diagnostic.Location.SourceSpan;
        var reported = source[span.Start..span.End];
        Assert.Equal(expected, reported);
        var message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
        Assert.Contains("extend IServiceBuilder<ClockLibrary>", message, StringComparison.Ordinal);
    }

    [Theory]
    // What to write instead: extend the prerequisite's builder.
    [InlineData(
        "public static class Audit { public static IServiceBuilder<AuditLibrary> Add(IServiceBuilder<ClockLibrary> clock) => clock.NewBuilder<AuditLibrary>(); }"
    )]
    // A method that doesn't return an IServiceBuilder<T>.
    [InlineData(
        "public static class Startup { public static bool HasClock(IServiceCollection services) => services.IsRegistered<ClockLibrary>(); }"
    )]
    // A lambda that returns an IServiceBuilder<T>, inside a method that doesn't.
    [InlineData(
        "public static class Startup { public static void Configure(IServiceCollection services) { Func<IServiceBuilder<AuditLibrary>> add = () => { _ = services.IsRegistered<ClockLibrary>(); return services.NewBuilder<AuditLibrary>(); }; _ = add(); } }"
    )]
    // Another method of ServiceCollectionExtensions.
    [InlineData(
        "public static class Audit { public static IServiceBuilder<AuditLibrary> Add(IServiceCollection services) { _ = services.GetOrAddBuilder<ClockLibrary>(); return services.NewBuilder<AuditLibrary>(); } }"
    )]
    // Another type's IsRegistered.
    [InlineData(
        "public static class Audit { public static IServiceBuilder<AuditLibrary> Add(IServiceCollection services, IServiceProvider provider) { _ = provider.IsRegistered<ClockLibrary>(); return services.NewBuilder<AuditLibrary>(); } }"
    )]
    public async Task Initialize_WhenNoRegistrationChecksAPrerequisite_ReportsNothing(
        string declarations
    )
    {
        var source = MarkerSource.Build(declarations);
        var analyzer = new RunTimePrerequisiteCheckAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenNCodeRegistrationIsNotReferenced_ReportsNothing()
    {
        var analyzer = new RunTimePrerequisiteCheckAnalyzer();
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
        var analyzer = new RunTimePrerequisiteCheckAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    #endregion
}
