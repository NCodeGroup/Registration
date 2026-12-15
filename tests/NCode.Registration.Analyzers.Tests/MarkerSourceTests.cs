// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Xunit;

namespace NCode.Registration.Analyzers.Tests;

public sealed class MarkerSourceTests
{
    #region Build Tests

    [Fact]
    public void Build_WhenGivenDeclarations_CompilesThemBesideTheMarkers()
    {
        var source = MarkerSource.Build(
            "public static class Probe { public static bool Has(IServiceCollection services) => services.IsRegistered<AuditLibrary>(); }"
        );
        var cancellationToken = TestContext.Current.CancellationToken;

        var exception = Record.Exception(Compile);

        Assert.Null(exception);

        void Compile() => AnalyzerRunner.Compile(source, cancellationToken);
    }

    #endregion

    #region WithoutRegistration Field Tests

    [Fact]
    public async Task WithoutRegistration_WhenCompiledWithoutNCodeRegistration_Compiles()
    {
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeWithoutRegistrationAsync(
            analyzer,
            MarkerSource.WithoutRegistration,
            cancellationToken
        );

        Assert.Empty(diagnostics);
    }

    #endregion
}
