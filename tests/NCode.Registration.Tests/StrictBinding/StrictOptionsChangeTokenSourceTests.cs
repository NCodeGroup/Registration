// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using NCode.Registration.Logging;
using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class StrictOptionsChangeTokenSourceTests
{
    private const string OptionsName = "orders";

    #region GetChangeToken Tests

    [Fact]
    public void GetChangeToken_WhenTheReloadBinds_SignalsAChange()
    {
        var configuration = CreateConfiguration();
        var logger = new FakeLogger();
        using var source = CreateSource(configuration, logger);
        var changeToken = source.GetChangeToken();

        configuration["Sample:Name"] = "changed";
        configuration.Reload();

        var records = logger.Collector.GetSnapshot();
        var nextToken = source.GetChangeToken();
        Assert.True(changeToken.HasChanged, "A reload that binds signals no change");
        Assert.False(nextToken.HasChanged, "The token after a signal starts signalled");
        Assert.Empty(records);
    }

    [Fact]
    public void GetChangeToken_WhenTheReloadDoesNotBind_LogsTheFailureAndSignalsNothing()
    {
        var configuration = CreateConfiguration();
        var logger = new FakeLogger();
        using var source = CreateSource(configuration, logger);
        var changeToken = source.GetChangeToken();

        configuration["Sample:Nmae"] = "changed";
        configuration.Reload();

        var records = logger.Collector.GetSnapshot();
        Assert.False(changeToken.HasChanged, "A reload that doesn't bind signals a change");
        var record = Assert.Single(records);
        Assert.Equal(LogLevel.Error, record.Level);
        Assert.Equal(EventIds.StrictOptionsReloadFailed, record.Id.Id);
        var exception = Assert.IsType<InvalidOperationException>(record.Exception);
        Assert.Contains(
            "- 'Sample:Nmae': no property of SampleOptions takes this key",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void GetChangeToken_WhenTheReloadFailsAValidator_LogsTheFailureAndSignalsNothing()
    {
        var configuration = CreateConfiguration();
        var logger = new FakeLogger();
        using var source = CreateSource(configuration, logger);
        var changeToken = source.GetChangeToken();

        configuration["Sample:Name"] = "";
        configuration.Reload();

        var records = logger.Collector.GetSnapshot();
        Assert.False(changeToken.HasChanged, "A reload that fails a validator signals a change");
        var record = Assert.Single(records);
        Assert.IsType<OptionsValidationException>(record.Exception);
    }

    #endregion

    #region Dispose Tests

    [Fact]
    public void Dispose_WhenCalled_StopsListeningForReloads()
    {
        var configuration = CreateConfiguration();
        var source = CreateSource(configuration, NullLogger.Instance);
        var changeToken = source.GetChangeToken();

        source.Dispose();
        configuration.Reload();

        Assert.False(changeToken.HasChanged, "A disposed source signals a change");
    }

    #endregion

    private static IConfigurationRoot CreateConfiguration()
    {
        var data = new Dictionary<string, string?> { ["Sample:Name"] = "initial" };
        return new ConfigurationBuilder().AddInMemoryCollection(data).Build();
    }

    private static StrictOptionsChangeTokenSource<SampleOptions> CreateSource(
        IConfigurationRoot configuration,
        ILogger logger
    )
    {
        var section = configuration.GetSection("Sample");
        var configureOptions = new ConfigureNamedOptions<SampleOptions>(OptionsName, options =>
            section.BindStrictly(options)
        );
        var validateOptions = new ValidateOptions<SampleOptions>(
            OptionsName,
            options => options.Name.Length > 0,
            "Name is required."
        );
        var optionsFactory = new OptionsFactory<SampleOptions>(
            [configureOptions],
            [],
            [validateOptions]
        );
        return new StrictOptionsChangeTokenSource<SampleOptions>(
            OptionsName,
            section,
            optionsFactory,
            logger
        );
    }

    private sealed class SampleOptions
    {
        public string Name { get; set; } = "";
    }
}
