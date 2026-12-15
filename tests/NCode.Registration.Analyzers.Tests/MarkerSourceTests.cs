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
}
