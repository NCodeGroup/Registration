// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using NCode.Registration.Logging;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Signals a change to <see cref="IOptionsMonitor{TOptions}"/> only when the reloaded configuration binds and
/// validates, so the monitor keeps its previous options when a reload doesn't.
/// </summary>
/// <typeparam name="TOptions">The type of the options.</typeparam>
// See ADR-1013 decision 7.
internal class StrictOptionsChangeTokenSource<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
        TOptions
> : IOptionsChangeTokenSource<TOptions>, IDisposable
    where TOptions : class
{
    /// <summary>
    /// The token that signals the next change to the options, swapped atomically once a reload binds and validates.
    /// </summary>
    private ConfigurationReloadToken _changeToken = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="StrictOptionsChangeTokenSource{TOptions}"/> class.
    /// </summary>
    /// <param name="name">The name of the options.</param>
    /// <param name="configuration">The configuration whose reloads this source follows.</param>
    /// <param name="optionsFactory">The factory that binds and validates the options.</param>
    /// <param name="logger">The logger that records a reload that doesn't bind or validate.</param>
    public StrictOptionsChangeTokenSource(
        string name,
        IConfiguration configuration,
        IOptionsFactory<TOptions> optionsFactory,
        ILogger logger
    )
    {
        Name = name;
        OptionsFactory = optionsFactory;
        Logger = logger;
        Registration = ChangeToken.OnChange(configuration.GetReloadToken, OnReload);
    }

    /// <summary>
    /// Gets the name of the options.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the factory that binds and validates the options.
    /// </summary>
    private IOptionsFactory<TOptions> OptionsFactory { get; }

    /// <summary>
    /// Gets the logger that records a reload that doesn't bind or validate.
    /// </summary>
    private ILogger Logger { get; }

    /// <summary>
    /// Gets the registration for the configuration's reload token, which <see cref="Dispose"/> drops.
    /// </summary>
    private IDisposable Registration { get; }

    /// <summary>
    /// Gets the token that signals the next change to the options.
    /// </summary>
    /// <returns>The current change token.</returns>
    public IChangeToken GetChangeToken() => Volatile.Read(ref _changeToken);

    /// <summary>
    /// Stops following the configuration's reloads.
    /// </summary>
    public void Dispose()
    {
        Registration.Dispose();
    }

    /// <summary>
    /// Creates the options from the reloaded configuration, then signals a change when that succeeds, or logs the
    /// failure and signals nothing when it doesn't.
    /// </summary>
    private void OnReload()
    {
        try
        {
            // Created only to bind strictly and run every validator, which throw when the options don't bind or
            // validate; the monitor creates its own options after the signal, so this instance is dropped.
            _ = OptionsFactory.Create(Name);
        }
        catch (Exception exception)
        {
            Logger.StrictOptionsReloadFailed(exception, typeof(TOptions), Name);
            return;
        }

        var nextToken = new ConfigurationReloadToken();
        var previousToken = Interlocked.Exchange(ref _changeToken, nextToken);
        previousToken.OnReload();
    }
}
