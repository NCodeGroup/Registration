// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.CodeAnalysis;
using Xunit;

namespace NCode.Registration.Analyzers.Tests;

public sealed class StrictBindingSuppressionAnalyzerTests
{
    private const string SuppressedSource = """
        using System.Diagnostics.CodeAnalysis;
        using Microsoft.Extensions.Configuration;
        using NCode.Registration;

        public static class MailBinding
        {
            [UnconditionalSuppressMessage("Trimming", "IL2026")]
            public static void Bind(IConfigurationSection section, object options) =>
                section.BindStrictly(options);
        }
        """;

    #region SupportedDiagnostics Property Tests

    [Fact]
    public void SupportedDiagnostics_WhenRead_IsNcr0010AsAWarningWithItsHelpLink()
    {
        const string helpLink = "https://registration.ncode.io/reference/analyzers/#ncr0010";
        var analyzer = new StrictBindingSuppressionAnalyzer();

        var descriptor = Assert.Single(analyzer.SupportedDiagnostics);

        Assert.Equal("NCR0010", descriptor.Id);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(helpLink, descriptor.HelpLinkUri);
    }

    #endregion

    #region Initialize Tests

    [Fact]
    public async Task Initialize_WhenAMemberThatCallsBindStrictlySuppressesIl2026_ReportsNcr0010OnTheAttribute()
    {
        const string expected = "UnconditionalSuppressMessage(\"Trimming\", \"IL2026\")";
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(
            analyzer,
            SuppressedSource,
            cancellationToken
        );

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0010", diagnostic.Id);
        var span = diagnostic.Location.SourceSpan;
        var reported = SuppressedSource[span.Start..span.End];
        Assert.Equal(expected, reported);
    }

    #endregion
}
