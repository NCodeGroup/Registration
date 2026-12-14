// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Logging;

/// <summary>
/// Holds the event IDs of the messages this package logs. The list is append-only: a shipped value is never
/// renumbered or reused.
/// </summary>
internal static class EventIds
{
    /// <summary>
    /// The first event ID of this package's band.
    /// </summary>
    private const int Base = 1000;

    /// <summary>
    /// The event ID of the message logged when a configuration reload doesn't bind or validate.
    /// </summary>
    public const int StrictOptionsReloadFailed = Base + 1;
}
