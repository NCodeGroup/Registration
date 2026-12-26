// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace NCode.Registration.Testing;

/// <summary>
/// Provides extension methods that test a library's registration in any test framework: a provider that validates
/// every registration as it builds, a check of the options as a host starts, and a reader of the configuration keys
/// that strict binding rejects.
/// </summary>
/// <seealso href="/guides/test-a-library-registration/"/>
// One class holds every receiver, as ADR-1027 names it. CA1708 reports the extension blocks of one class, at the
// class's name, as names that differ only by case, though no caller names a block.
#pragma warning disable CA1708
public static partial class RegistrationTestingExtensions
#pragma warning restore CA1708
{
    /// <summary>
    /// Provides extension methods for <see cref="IServiceCollection"/> to build the provider a test resolves from.
    /// </summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection"/> to extend.</param>
    extension(IServiceCollection serviceCollection)
    {
        /// <summary>
        /// Builds a <see cref="ServiceProvider"/> with <see cref="ServiceProviderOptions.ValidateOnBuild"/> and
        /// <see cref="ServiceProviderOptions.ValidateScopes"/> set, so a service whose dependency no registration adds
        /// fails as the provider builds, and a scoped service resolved from the root provider fails as it resolves.
        /// </summary>
        /// <returns>The <see cref="ServiceProvider"/>, which the caller disposes.</returns>
        /// <exception cref="AggregateException">A registered service can't be created.</exception>
        public ServiceProvider BuildValidatedProvider()
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            var providerOptions = new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true,
            };
            return serviceCollection.BuildServiceProvider(providerOptions);
        }
    }

    /// <summary>
    /// Provides extension methods for <see cref="IServiceProvider"/> to check the options as a host starts.
    /// </summary>
    /// <param name="serviceProvider">The <see cref="IServiceProvider"/> to extend.</param>
    extension(IServiceProvider serviceProvider)
    {
        /// <summary>
        /// Binds and validates every option registered with <c>ValidateOnStart()</c>, as a host does when it starts,
        /// by calling <see cref="IStartupValidator.Validate"/>. Validates nothing when the provider resolves no
        /// <see cref="IStartupValidator"/>, since no option was registered with <c>ValidateOnStart()</c>.
        /// </summary>
        /// <exception cref="InvalidOperationException">Strict binding rejected a configuration key.</exception>
        /// <exception cref="OptionsValidationException">An option failed its validation.</exception>
        public void ValidateStartup()
        {
            ArgumentNullException.ThrowIfNull(serviceProvider);

            var startupValidator = serviceProvider.GetService<IStartupValidator>();
            startupValidator?.Validate();
        }
    }

    /// <summary>
    /// Provides extension methods for <see cref="Exception"/> to read the configuration keys strict binding rejected.
    /// </summary>
    /// <param name="exception">The <see cref="Exception"/> to extend.</param>
    extension(Exception exception)
    {
        /// <summary>
        /// Reads each configuration key that strict binding rejected from the lines of the exception's message, or
        /// of the message of each exception an <see cref="AggregateException"/> holds, in their order: a line
        /// <c>- '&lt;full key path&gt;': &lt;reason&gt;</c> or <c>- '&lt;full key path&gt;'</c>.
        /// </summary>
        /// <returns>The rejected keys, one for each such line.</returns>
        /// <exception cref="ArgumentException">The message lists no rejected key.</exception>
        public IReadOnlyList<RejectedKey> GetRejectedKeys()
        {
            ArgumentNullException.ThrowIfNull(exception);

            var messages = ReadMessages(exception);
            RejectedKey[] rejectedKeys = [.. messages.SelectMany(ReadRejectedKeys)];
            if (rejectedKeys.Length == 0)
            {
                throw new ArgumentException(
                    "The exception's message lists no configuration key that strict binding rejected.",
                    nameof(exception)
                );
            }

            return rejectedKeys;
        }
    }

    /// <summary>
    /// Reads the messages to search for rejected keys: the exception's own message, or the message of each exception
    /// an <see cref="AggregateException"/> holds once it is flattened, in their order.
    /// </summary>
    /// <param name="exception">The exception whose messages are read.</param>
    /// <returns>The messages, in the order the exceptions hold them.</returns>
    private static IEnumerable<string> ReadMessages(Exception exception)
    {
        if (exception is not AggregateException aggregateException)
        {
            return [exception.Message];
        }

        var flattened = aggregateException.Flatten();
        return flattened.InnerExceptions.Select(innerException => innerException.Message);
    }

    /// <summary>
    /// Reads a <see cref="RejectedKey"/> from each line of a message that lists one, in the message's order, and skips
    /// every other line.
    /// </summary>
    /// <param name="message">The message to read, whose lines may end with any line break.</param>
    /// <returns>The rejected keys, one for each line that lists one, or none when no line does.</returns>
    private static IEnumerable<RejectedKey> ReadRejectedKeys(string message)
    {
        var normalized = message.ReplaceLineEndings("\n");
        var lines = normalized.Split('\n');
        foreach (var line in lines)
        {
            var match = RejectedKeyLine().Match(line);
            if (!match.Success)
            {
                continue;
            }

            var path = match.Groups["path"].Value;
            var reasonGroup = match.Groups["reason"];
            var reason = reasonGroup.Success ? reasonGroup.Value : null;
            yield return new RejectedKey(path, reason);
        }
    }

    /// <summary>
    /// Gets the regular expression that matches a line that lists a rejected key, capturing the key's path in the group
    /// <c>path</c> and, when the line gives one, its reason in the group <c>reason</c>.
    /// </summary>
    /// <returns>The regular expression.</returns>
    // The lines strict binding writes for each key it rejects, which every 1.x release keeps (ADR-1013, ADR-1027): the
    // path is the shortest quoted text that the rest of the line can follow, so a path that holds a quote reads whole.
    [GeneratedRegex(@"^- '(?<path>.*?)'(?:: (?<reason>.+))?\z", RegexOptions.CultureInvariant)]
    private static partial Regex RejectedKeyLine();
}
