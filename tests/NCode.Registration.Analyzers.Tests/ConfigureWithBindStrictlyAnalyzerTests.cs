// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.CodeAnalysis;
using Xunit;

namespace NCode.Registration.Analyzers.Tests;

public sealed class ConfigureWithBindStrictlyAnalyzerTests
{
    private const string ConfigureSource = """
        using Microsoft.Extensions.Configuration;
        using Microsoft.Extensions.DependencyInjection;
        using NCode.Registration;

        public sealed class MailOptions;

        public static class MailRegistration
        {
            public static void Add(IServiceCollection services, IConfigurationSection section) =>
                services.AddOptions<MailOptions>().Configure(options => section.BindStrictly(options));
        }
        """;

    #region SupportedDiagnostics Property Tests

    [Fact]
    public void SupportedDiagnostics_WhenRead_IsNcr0002AsAWarningWithItsHelpLink()
    {
        const string helpLink = "https://registration.ncode.io/reference/analyzers/#ncr0002";
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();

        var descriptor = Assert.Single(analyzer.SupportedDiagnostics);

        Assert.Equal("NCR0002", descriptor.Id);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(helpLink, descriptor.HelpLinkUri);
    }

    #endregion

    #region Initialize Tests

    [Fact]
    public async Task Initialize_WhenConfigureCallsBindStrictly_ReportsNcr0002OnTheCall()
    {
        const string expected =
            "services.AddOptions<MailOptions>().Configure(options => section.BindStrictly(options))";
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(
            analyzer,
            ConfigureSource,
            cancellationToken
        );

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0002", diagnostic.Id);
        var span = diagnostic.Location.SourceSpan;
        var reported = ConfigureSource[span.Start..span.End];
        Assert.Equal(expected, reported);
    }

    #endregion
}
