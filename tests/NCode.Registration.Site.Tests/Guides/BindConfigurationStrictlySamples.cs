// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NCode.Registration;
using Xunit;

namespace SiteSamples.Guides;

// begin-snippet: SiteBindOptions
public sealed class MailOptions
{
    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 25;
}

// end-snippet

// The samples of docs/site/guides/bind-configuration-strictly.mdx. The site's build
// includes each begin-snippet region in the page by its key (ADR-1007).
public sealed class BindConfigurationStrictlySamples
{
    #region Bind A Section Samples

    [Fact]
    public void SiteBindSectionSample_Runs()
    {
        // begin-snippet: SiteBindSection
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Mail:Host"] = "smtp.example.com",
                    ["Mail:Port"] = "587",
                }
            )
            .Build();

        var options = new MailOptions();
        configuration.GetSection("Mail").BindStrictly(options);

        // options.Host == "smtp.example.com", options.Port == 587
        // end-snippet

        Assert.Equal("smtp.example.com", options.Host);
        Assert.Equal(587, options.Port);
    }

    #endregion

    #region A Key No Property Takes Samples

    [Fact]
    public void SiteBindUnknownKeySample_Runs()
    {
        var exception = Assert.Throws<InvalidOperationException>(Sample);

        string[] expectedLines =
        [
            "The configuration section 'Mail' does not match MailOptions:",
            "- 'Mail:Hots': no property of MailOptions takes this key",
            "- 'Mail:Port': the value can't be converted to Int32",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);

        static void Sample()
        {
            // begin-snippet: SiteBindUnknownKey
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Mail:Hots"] = "smtp.example.com",
                        ["Mail:Port"] = "five",
                    }
                )
                .Build();

            // Throws InvalidOperationException:
            // The configuration section 'Mail' does not match MailOptions:
            // - 'Mail:Hots': no property of MailOptions takes this key
            // - 'Mail:Port': the value can't be converted to Int32
            configuration.GetSection("Mail").BindStrictly(new MailOptions());
            // end-snippet
        }
    }

    #endregion

    #region An Absent Section Samples

    [Fact]
    public void SiteBindAbsentSectionSample_Runs()
    {
        // begin-snippet: SiteBindAbsentSection
        var configuration = new ConfigurationBuilder().Build();

        var options = new MailOptions();
        configuration.GetSection("Mail").BindStrictly(options);

        // options.Host == "localhost", options.Port == 25
        // end-snippet

        Assert.Equal("localhost", options.Host);
        Assert.Equal(25, options.Port);
    }

    #endregion

    #region Stop The Host As It Starts Samples

    [Fact]
    public async Task SiteBindOnStartSample_Runs()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?> { ["Mail:Prot"] = "587" }
            )
            .Build();

        // begin-snippet: SiteBindOnStart
        var mailSection = configuration.GetSection("Mail");

        services
            .AddOptions<MailOptions>()
            .Configure(options => mailSection.BindStrictly(options))
            .ValidateOnStart();
        // end-snippet

        var providerOptions = new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };
        await using var provider = services.BuildServiceProvider(providerOptions);
        var validator = provider.GetRequiredService<IStartupValidator>();
        var exception = Assert.Throws<InvalidOperationException>(validator.Validate);
        Assert.Contains(
            "- 'Mail:Prot': no property of MailOptions takes this key",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    #endregion
}
