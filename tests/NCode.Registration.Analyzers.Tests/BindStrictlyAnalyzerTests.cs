// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.CodeAnalysis;
using Xunit;

namespace NCode.Registration.Analyzers.Tests;

public sealed class BindStrictlyAnalyzerTests
{
    private const string BindSource = """
        using Microsoft.Extensions.Configuration;

        public sealed class MailOptions
        {
            public string Host { get; set; } = "localhost";
        }

        public static class MailRegistration
        {
            public static void Configure(IConfiguration configuration)
            {
                var options = new MailOptions();
                configuration.GetSection("Mail").Bind(options);
            }
        }
        """;

    #region SupportedDiagnostics Property Tests

    [Fact]
    public void SupportedDiagnostics_WhenRead_IsNcr0001AsAWarningWithItsHelpLink()
    {
        const string helpLink = "https://registration.ncode.io/reference/analyzers/#ncr0001";
        var analyzer = new BindStrictlyAnalyzer();

        var descriptor = Assert.Single(analyzer.SupportedDiagnostics);

        Assert.Equal("NCR0001", descriptor.Id);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(helpLink, descriptor.HelpLinkUri);
    }

    #endregion

    #region Initialize Tests

    [Fact]
    public async Task Initialize_WhenBindIsCalled_ReportsNcr0001OnTheCall()
    {
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(
            analyzer,
            BindSource,
            cancellationToken
        );

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0001", diagnostic.Id);
        var span = diagnostic.Location.SourceSpan;
        var reported = BindSource[span.Start..span.End];
        Assert.Equal("configuration.GetSection(\"Mail\").Bind(options)", reported);
    }

    [Fact]
    public async Task Initialize_WhenBindStrictlyIsCalled_ReportsNothing()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public sealed class MailOptions
            {
                public string Host { get; set; } = "localhost";
            }

            public static class MailRegistration
            {
                public static void Configure(IConfiguration configuration)
                {
                    var options = new MailOptions();
                    configuration.GetSection("Mail").BindStrictly(options);
                }
            }
            """;
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenNCodeRegistrationIsNotReferenced_ReportsNothing()
    {
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeWithoutRegistrationAsync(
            analyzer,
            BindSource,
            cancellationToken
        );

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenAnotherConfigurationBinderMethodIsCalled_ReportsNothing()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;

            public static class MailRegistration
            {
                public static int ReadPort(IConfiguration configuration) =>
                    configuration.GetValue<int>("Mail:Port");
            }
            """;
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenAnotherTypesBindIsCalled_ReportsNothing()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;

            public static class SectionExtensions
            {
                public static void Bind(this IConfiguration configuration, object instance) { }
            }

            public static class MailRegistration
            {
                public static void Configure(IConfiguration configuration) =>
                    SectionExtensions.Bind(configuration.GetSection("Mail"), new object());
            }
            """;
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenBindIsCalledInGeneratedCode_ReportsNothing()
    {
        const string source = "// <auto-generated/>\n" + BindSource;
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    #endregion
}
