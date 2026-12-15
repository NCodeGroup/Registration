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

    [Fact]
    public async Task Initialize_WhenAddStrictOptionsIsCalled_ReportsNothing()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            using NCode.Registration;

            public sealed class MailOptions;

            public static class MailRegistration
            {
                public static void Add(IServiceCollection services, IConfigurationSection section) =>
                    services.AddStrictOptions<MailOptions>(section);
            }
            """;
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenNCodeRegistrationIsNotReferenced_ReportsNothing()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;

            public sealed class MailOptions;

            public static class StrictBinding
            {
                public static void BindStrictly(this IConfigurationSection section, object instance) { }
            }

            public static class MailRegistration
            {
                public static void Add(IServiceCollection services, IConfigurationSection section) =>
                    services.AddOptions<MailOptions>().Configure(options => section.BindStrictly(options));
            }
            """;
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeWithoutRegistrationAsync(
            analyzer,
            source,
            cancellationToken
        );

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenConfigureCallsBindStrictlyThroughItsClass_ReportsNcr0002()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            using NCode.Registration;

            public sealed class MailOptions;

            public static class MailRegistration
            {
                public static void Add(IServiceCollection services, IConfigurationSection section) =>
                    services.AddOptions<MailOptions>().Configure(options =>
                        StrictConfigurationBindingExtensions.BindStrictly(section, options));
            }
            """;
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0002", diagnostic.Id);
    }

    [Fact]
    public async Task Initialize_WhenConfigureWithADependencyCallsBindStrictly_ReportsNcr0002()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            using NCode.Registration;

            public sealed class MailOptions;

            public static class MailRegistration
            {
                public static void Add(IServiceCollection services) =>
                    services.AddOptions<MailOptions>().Configure<IConfiguration>(
                        (options, configuration) => configuration.GetSection("Mail").BindStrictly(options));
            }
            """;
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0002", diagnostic.Id);
    }

    [Fact]
    public async Task Initialize_WhenPostConfigureCallsBindStrictly_ReportsNothing()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            using NCode.Registration;

            public sealed class MailOptions;

            public static class MailRegistration
            {
                public static void Add(IServiceCollection services, IConfigurationSection section) =>
                    services.AddOptions<MailOptions>().PostConfigure(options => section.BindStrictly(options));
            }
            """;
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenAnotherTypesConfigureCallsBindStrictly_ReportsNothing()
    {
        const string source = """
            using System;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public sealed class MailOptions;

            public sealed class MailBuilder
            {
                public MailBuilder Configure(Action<MailOptions> configure) => this;
            }

            public static class MailRegistration
            {
                public static void Add(MailBuilder builder, IConfigurationSection section) =>
                    builder.Configure(options => section.BindStrictly(options));
            }
            """;
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenConfigureTakesAMethodGroup_ReportsNothing()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            using NCode.Registration;

            public sealed class MailOptions;

            public sealed class MailRegistration(IConfigurationSection section)
            {
                public void Add(IServiceCollection services) =>
                    services.AddOptions<MailOptions>().Configure(Bind);

                private void Bind(MailOptions options) => section.BindStrictly(options);
            }
            """;
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenConfigureCallsAnotherStrictBindingMethod_ReportsNothing()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            using NCode.Registration;

            public sealed class MailOptions;

            public static class MailRegistration
            {
                public static void Add(IServiceCollection services, IConfigurationSection section) =>
                    services.AddOptions<MailOptions>().Configure(options =>
                        section.ThrowOnUnknownChildren(["Host"]));
            }
            """;
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenConfigureCallsAnotherTypesBindStrictly_ReportsNothing()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;

            public sealed class MailOptions;

            public static class StrictBinding
            {
                public static void BindStrictly(this IConfigurationSection section, object instance) { }
            }

            public static class MailRegistration
            {
                public static void Add(IServiceCollection services, IConfigurationSection section) =>
                    services.AddOptions<MailOptions>().Configure(options => section.BindStrictly(options));
            }
            """;
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenConfigureCallsBindStrictlyInGeneratedCode_ReportsNothing()
    {
        const string source = "// <auto-generated/>\n" + ConfigureSource;
        var analyzer = new ConfigureWithBindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    #endregion
}
