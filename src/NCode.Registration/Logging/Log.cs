// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Logging;

namespace NCode.Registration.Logging;

/// <summary>
/// Holds the source-generated log messages of this package as extension methods on <see cref="ILogger"/>.
/// </summary>
internal static partial class Log
{
    /// <summary>
    /// The logger category of the messages about strictly bound options.
    /// </summary>
    public const string StrictOptionsCategory = "NCode.Registration.StrictOptions";

    /// <summary>
    /// Logs that a reloaded configuration doesn't bind or validate, so the options keep their previous values.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The exception that the bind or the validation threw.</param>
    /// <param name="optionsType">The type of the options.</param>
    /// <param name="optionsName">The name of the options.</param>
    [LoggerMessage(
        EventId = EventIds.StrictOptionsReloadFailed,
        Level = LogLevel.Error,
        Message = "The reloaded configuration doesn't bind or validate as {OptionsType} named '{OptionsName}', so the options keep their previous values."
    )]
    public static partial void StrictOptionsReloadFailed(
        this ILogger logger,
        Exception exception,
        Type optionsType,
        string optionsName
    );
}
