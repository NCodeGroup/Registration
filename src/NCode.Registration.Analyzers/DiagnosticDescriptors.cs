// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.CodeAnalysis;

namespace NCode.Registration.Analyzers;

// The rules ADR-1026 lists, each with a help link to its section of the site's analyzers page. Each is a field, not a
// property: the release tracking analyzer (RS2002) sees only a descriptor that a field's initializer creates.
internal static class DiagnosticDescriptors
{
    private const string HelpLinkBase = "https://registration.ncode.io/reference/analyzers/#";

    public static readonly DiagnosticDescriptor BindInsteadOfBindStrictly = new(
        id: "NCR0001",
        title: "Call BindStrictly instead of ConfigurationBinder.Bind",
        messageFormat: "Bind ignores a configuration key that no property takes: call BindStrictly, which fails on it",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "ConfigurationBinder.Bind skips a misspelled or misplaced key, so the host starts on its defaults. BindStrictly fails on each key that no property takes, by its full path.",
        helpLinkUri: HelpLinkBase + "ncr0001"
    );
}
