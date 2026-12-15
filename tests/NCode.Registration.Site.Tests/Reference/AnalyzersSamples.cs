// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NCode.Registration;
using SiteSamples.Guides;
using Xunit;

namespace SiteSamples.Reference;

// The samples of docs/site/reference/analyzers.mdx. The site's build includes
// each begin-snippet region in the page by its key (ADR-1007).
public sealed class AnalyzersSamples
{
    #region NCR0001 Samples

    [Fact]
    public void SiteAnalyzersBindSample_Runs()
    {
        var configuration = BuildMisspelledConfiguration();

        // begin-snippet: SiteAnalyzersBind
        var options = new MailOptions();

        // warning NCR0001: Bind ignores a configuration key that no property takes:
        // call BindStrictly, which fails on it
        configuration.GetSection("Mail").Bind(options);

        // Mail:Hots is ignored, so options.Host == "localhost"
        // end-snippet

        Assert.Equal("localhost", options.Host);
    }

    [Fact]
    public void SiteAnalyzersBindStrictlySample_Runs()
    {
        var configuration = BuildMisspelledConfiguration();

        var exception = Assert.Throws<InvalidOperationException>(Sample);

        Assert.Contains(
            "- 'Mail:Hots': no property of MailOptions takes this key",
            exception.Message,
            StringComparison.Ordinal
        );

        void Sample()
        {
            // begin-snippet: SiteAnalyzersBindStrictly
            var options = new MailOptions();

            // Throws InvalidOperationException:
            // - 'Mail:Hots': no property of MailOptions takes this key
            configuration.GetSection("Mail").BindStrictly(options);
            // end-snippet
        }
    }

    #endregion

    #region NCR0002 Samples

    [Fact]
    public async Task SiteAnalyzersConfigureSample_Runs()
    {
        var configuration = BuildMisspelledConfiguration();
        var services = new ServiceCollection();

        // begin-snippet: SiteAnalyzersConfigure
        var mailSection = configuration.GetSection("Mail");

        // warning NCR0002: Configure with BindStrictly binds only when something first
        // reads the options: call AddStrictOptions, which also calls ValidateOnStart
        services
            .AddOptions<MailOptions>()
            .Configure(options => mailSection.BindStrictly(options));

        // The host starts, and the first read of the options throws
        // end-snippet

        await using var provider = services.BuildServiceProvider();
        var validator = provider.GetService<IStartupValidator>();
        Assert.Null(validator);
        var options = provider.GetRequiredService<IOptions<MailOptions>>();
        Assert.Throws<InvalidOperationException>(() => options.Value);
    }

    [Fact]
    public async Task SiteAnalyzersAddStrictOptionsSample_Runs()
    {
        var configuration = BuildMisspelledConfiguration();
        var services = new ServiceCollection();

        // begin-snippet: SiteAnalyzersAddStrictOptions
        var mailSection = configuration.GetSection("Mail");

        // The host stops as it starts:
        // - 'Mail:Hots': no property of MailOptions takes this key
        services.AddStrictOptions<MailOptions>(mailSection);
        // end-snippet

        await using var provider = services.BuildServiceProvider();
        var validator = provider.GetRequiredService<IStartupValidator>();
        var exception = Assert.Throws<InvalidOperationException>(validator.Validate);
        Assert.Contains(
            "- 'Mail:Hots': no property of MailOptions takes this key",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    #endregion

    #region NCR0010 Samples

    [Fact]
    public void SiteAnalyzersSuppressTrimWarningSample_Runs()
    {
        var configuration = BuildMisspelledConfiguration();
        var mailSection = configuration.GetSection("Mail");

        var exception = Assert.Throws<InvalidOperationException>(() =>
            BindMailQuietly(mailSection)
        );

        Assert.Contains("'Mail:Hots'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SiteAnalyzersKeepTrimWarningSample_Runs()
    {
        var configuration = BuildMisspelledConfiguration();
        var mailSection = configuration.GetSection("Mail");

        var exception = Assert.Throws<InvalidOperationException>(() =>
            BindMail(mailSection)
        );

        Assert.Contains("'Mail:Hots'", exception.Message, StringComparison.Ordinal);
    }

    // begin-snippet: SiteAnalyzersSuppressTrimWarning
    // warning NCR0010: This suppression hides that trimming can remove members of the
    // bound type: keep the warning
    [UnconditionalSuppressMessage("Trimming", "IL2026")]
    private static MailOptions BindMailQuietly(IConfigurationSection mailSection)
    {
        var options = new MailOptions();
        mailSection.BindStrictly(options);
        return options;
    }

    // end-snippet

    // begin-snippet: SiteAnalyzersKeepTrimWarning
    [RequiresUnreferencedCode("Binds MailOptions through reflection.")]
    [RequiresDynamicCode("Binds MailOptions through reflection.")]
    private static MailOptions BindMail(IConfigurationSection mailSection)
    {
        var options = new MailOptions();
        mailSection.BindStrictly(options);
        return options;
    }

    // end-snippet

    #endregion

    private static IConfigurationRoot BuildMisspelledConfiguration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?> { ["Mail:Hots"] = "smtp.example.com" }
            )
            .Build();
}
