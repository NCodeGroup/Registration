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

    [Fact]
    public async Task Initialize_WhenAMemberThatCallsBindStrictlyKeepsTheWarning_ReportsNothing()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public static class MailBinding
            {
                [RequiresUnreferencedCode("Binds the options' members through reflection.")]
                [RequiresDynamicCode("Binds the options' members through reflection.")]
                public static void Bind(IConfigurationSection section, object options) =>
                    section.BindStrictly(options);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenNCodeRegistrationIsNotReferenced_ReportsNothing()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;

            public static class StrictBinding
            {
                public static void BindStrictly(this IConfigurationSection section, object instance) { }
            }

            public static class MailBinding
            {
                [UnconditionalSuppressMessage("Trimming", "IL2026")]
                public static void Bind(IConfigurationSection section, object options) =>
                    section.BindStrictly(options);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeWithoutRegistrationAsync(
            analyzer,
            source,
            cancellationToken
        );

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenAMemberThatCallsAddStrictOptionsSuppressesIl3050_ReportsNcr0010()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            using NCode.Registration;

            public sealed class MailOptions;

            public static class MailRegistration
            {
                [UnconditionalSuppressMessage("AOT", "IL3050")]
                public static void Add(IServiceCollection services, IConfigurationSection section) =>
                    services.AddStrictOptions<MailOptions>(section);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0010", diagnostic.Id);
    }

    [Fact]
    public async Task Initialize_WhenTheCheckIdHasAJustification_ReportsNcr0010()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public static class MailBinding
            {
                [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode")]
                public static void Bind(IConfigurationSection section, object options) =>
                    section.BindStrictly(options);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0010", diagnostic.Id);
    }

    [Fact]
    public async Task Initialize_WhenAPropertyWhoseGetterCallsBindStrictlySuppressesIl2026_ReportsNcr0010()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public sealed class MailOptions;

            public sealed class MailSettings(IConfigurationSection section)
            {
                [UnconditionalSuppressMessage("Trimming", "IL2026")]
                public MailOptions Options
                {
                    get
                    {
                        var options = new MailOptions();
                        section.BindStrictly(options);
                        return options;
                    }
                }
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0010", diagnostic.Id);
    }

    [Fact]
    public async Task Initialize_WhenAMemberThatCallsBindStrictlySuppressesAnotherWarning_ReportsNothing()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public static class MailBinding
            {
                [UnconditionalSuppressMessage("Trimming", "IL2072")]
                public static void Bind(IConfigurationSection section, object options) =>
                    section.BindStrictly(options);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenAMemberThatCallsBindStrictlyHasSuppressMessage_ReportsNothing()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public static class MailBinding
            {
                [SuppressMessage("Trimming", "IL2026")]
                public static void Bind(IConfigurationSection section, object options) =>
                    section.BindStrictly(options);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenASuppressingMemberCallsAnotherStrictBindingMethod_ReportsNothing()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public static class MailBinding
            {
                [UnconditionalSuppressMessage("Trimming", "IL2026")]
                public static void Check(IConfigurationSection section) =>
                    section.ThrowOnUnknownChildren(["Host"]);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenTheCheckIdIsNull_ReportsNothing()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public static class MailBinding
            {
                [UnconditionalSuppressMessage("Trimming", null)]
                public static void Bind(IConfigurationSection section, object options) =>
                    section.BindStrictly(options);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenTheSuppressionIsInGeneratedCode_ReportsNothing()
    {
        const string source = "// <auto-generated/>\n" + SuppressedSource;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenAPropertyWithTwoAccessorsCallsBindStrictly_ReportsNcr0010Once()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public sealed class MailOptions;

            public sealed class MailSettings(IConfigurationSection section)
            {
                [UnconditionalSuppressMessage("Trimming", "IL2026")]
                public MailOptions Options
                {
                    get
                    {
                        var options = new MailOptions();
                        section.BindStrictly(options);
                        return options;
                    }
                    set => section.BindStrictly(value);
                }
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0010", diagnostic.Id);
    }

    [Fact]
    public async Task Initialize_WhenAnEventWithTwoAccessorsCallsBindStrictly_ReportsNcr0010Once()
    {
        const string source = """
            using System;
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public sealed class MailSettings(IConfigurationSection section)
            {
                [UnconditionalSuppressMessage("Trimming", "IL2026")]
                public event EventHandler? Changed
                {
                    add => section.BindStrictly(value);
                    remove => section.BindStrictly(value);
                }
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0010", diagnostic.Id);
    }

    [Fact]
    public async Task Initialize_WhenAPropertyInitializerCallsAddStrictOptions_ReportsNcr0010Once()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            using Microsoft.Extensions.Options;
            using NCode.Registration;

            public sealed class MailOptions;

            public sealed class MailRegistration(IServiceCollection services, IConfigurationSection section)
            {
                [UnconditionalSuppressMessage("AOT", "IL3050")]
                public OptionsBuilder<MailOptions> Builder { get; } =
                    services.AddStrictOptions<MailOptions>(section);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0010", diagnostic.Id);
    }

    [Fact]
    public async Task Initialize_WhenAnEventInitializerCallsBindStrictly_ReportsNcr0010Once()
    {
        const string source = """
            using System;
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public sealed class MailSettings(IConfigurationSection section)
            {
                [UnconditionalSuppressMessage("Trimming", "IL2026")]
                public event Action<object>? Changed = options => section.BindStrictly(options);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0010", diagnostic.Id);
    }

    [Fact]
    public async Task Initialize_WhenAMemberCallsAnotherTypesBindStrictly_ReportsNothing()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;

            public static class StrictBinding
            {
                public static void BindStrictly(this IConfigurationSection section, object instance) { }
            }

            public static class MailBinding
            {
                [UnconditionalSuppressMessage("Trimming", "IL2026")]
                public static void Bind(IConfigurationSection section, object options) =>
                    section.BindStrictly(options);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenASuppressingPropertyCallsAnotherStrictBindingMethod_ReportsNothing()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using NCode.Registration;

            public sealed class MailSettings(IConfigurationSection section)
            {
                [UnconditionalSuppressMessage("Trimming", "IL2026")]
                public IConfigurationSection Section
                {
                    get
                    {
                        section.ThrowOnUnknownChildren(["Host"]);
                        return section;
                    }
                }
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Initialize_WhenAMemberCallsAddStrictOptionsThroughItsClass_ReportsNcr0010()
    {
        const string source = """
            using System.Diagnostics.CodeAnalysis;
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            using NCode.Registration;

            public sealed class MailOptions;

            public static class MailRegistration
            {
                [UnconditionalSuppressMessage("AOT", "IL3050")]
                public static void Add(IServiceCollection services, IConfigurationSection section) =>
                    ServiceCollectionExtensions.AddStrictOptions<MailOptions>(services, section);
            }
            """;
        var analyzer = new StrictBindingSuppressionAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("NCR0010", diagnostic.Id);
    }

    #endregion
}
