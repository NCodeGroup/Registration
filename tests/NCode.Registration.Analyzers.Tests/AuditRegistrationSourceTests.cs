// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Xunit;

namespace NCode.Registration.Analyzers.Tests;

public sealed class AuditRegistrationSourceTests
{
    #region Build Tests

    [Fact]
    public async Task Build_WhenGivenStatements_CompilesThemInTheRegistrationMethod()
    {
        var source = AuditRegistrationSource.Build(
            "var descriptor = ServiceDescriptor.Singleton<IAuditSink, FileAuditSink>(); services.TryAdd(descriptor)"
        );
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Build_WhenRegistrationUsingIsPrefixed_CompilesACallOfNCodeRegistration()
    {
        var source =
            AuditRegistrationSource.RegistrationUsing
            + AuditRegistrationSource.Build(
                "services.TryAddEnumerableSingleton<IAuditSink, FileAuditSink>()"
            );
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken);

        Assert.Empty(diagnostics);
    }

    #endregion
}
