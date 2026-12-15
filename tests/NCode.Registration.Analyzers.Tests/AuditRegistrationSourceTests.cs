// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Xunit;

namespace NCode.Registration.Analyzers.Tests;

public sealed class AuditRegistrationSourceTests
{
    #region Build Tests

    [Fact]
    public void Build_WhenGivenStatements_CompilesThemInTheRegistrationMethod()
    {
        var source = AuditRegistrationSource.Build(
            "var descriptor = ServiceDescriptor.Singleton<IAuditSink, FileAuditSink>(); services.TryAdd(descriptor)"
        );
        var cancellationToken = TestContext.Current.CancellationToken;

        var exception = Record.Exception(Compile);

        Assert.Null(exception);

        void Compile() => AnalyzerRunner.Compile(source, cancellationToken);
    }

    [Fact]
    public void Build_WhenRegistrationUsingIsPrefixed_CompilesACallOfNCodeRegistration()
    {
        var source =
            AuditRegistrationSource.RegistrationUsing
            + AuditRegistrationSource.Build(
                "services.TryAddEnumerableSingleton<IAuditSink, FileAuditSink>()"
            );
        var cancellationToken = TestContext.Current.CancellationToken;

        var exception = Record.Exception(Compile);

        Assert.Null(exception);

        void Compile() => AnalyzerRunner.Compile(source, cancellationToken);
    }

    #endregion
}
