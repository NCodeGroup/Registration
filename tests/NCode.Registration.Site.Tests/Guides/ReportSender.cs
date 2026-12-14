// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace SiteSamples.Guides;

public sealed class ReportSender(AuditLog audit)
{
    public DateTimeOffset Send() => audit.Stamp();
}
