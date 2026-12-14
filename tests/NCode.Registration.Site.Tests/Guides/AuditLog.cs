// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace SiteSamples.Guides;

public sealed class AuditLog(TimeProvider clock)
{
    public DateTimeOffset Stamp() => clock.GetUtcNow();
}
