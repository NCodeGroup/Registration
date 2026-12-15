// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Xunit;

namespace NCode.Registration.Analyzers.Tests;

public sealed class AnalyzerRunnerTests
{
    private const string RegistrationSource = """
        using NCode.Registration;

        public static class Names
        {
            public const string Binding = nameof(StrictConfigurationBindingExtensions);
        }
        """;

    #region AnalyzeAsync Tests

    [Fact]
    public async Task AnalyzeAsync_WhenSourceUsesNCodeRegistration_CompilesIt()
    {
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var diagnostics = await AnalyzerRunner.AnalyzeAsync(
            analyzer,
            RegistrationSource,
            cancellationToken
        );

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task AnalyzeAsync_WhenSourceDoesNotCompile_ThrowsWithTheCompilerError()
    {
        const string source = """
            public static class Mail
            {
                public static void Send() => Missing();
            }
            """;
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(AnalyzeAsync);

        Assert.Contains("error CS0103", exception.Message, StringComparison.Ordinal);

        Task AnalyzeAsync() =>
            AnalyzerRunner.AnalyzeAsync(analyzer, source, cancellationToken).AsTask();
    }

    #endregion

    #region AnalyzeWithoutRegistrationAsync Tests

    [Fact]
    public async Task AnalyzeWithoutRegistrationAsync_WhenSourceUsesNCodeRegistration_Throws()
    {
        var analyzer = new BindStrictlyAnalyzer();
        var cancellationToken = TestContext.Current.CancellationToken;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(AnalyzeAsync);

        Assert.Contains(
            "error CS0103: The name 'StrictConfigurationBindingExtensions' does not exist",
            exception.Message,
            StringComparison.Ordinal
        );

        Task AnalyzeAsync() =>
            AnalyzerRunner
                .AnalyzeWithoutRegistrationAsync(analyzer, RegistrationSource, cancellationToken)
                .AsTask();
    }

    #endregion

    #region Compile Tests

    [Fact]
    public void Compile_WhenSourceUsesNCodeRegistration_CompilesIt()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var exception = Record.Exception(Compile);

        Assert.Null(exception);

        void Compile() => AnalyzerRunner.Compile(RegistrationSource, cancellationToken);
    }

    [Fact]
    public void Compile_WhenSourceDoesNotCompile_ThrowsWithTheCompilerError()
    {
        const string source = """
            public static class Mail
            {
                public static void Send() => Missing();
            }
            """;
        var cancellationToken = TestContext.Current.CancellationToken;

        var exception = Assert.Throws<InvalidOperationException>(Compile);

        Assert.Contains("error CS0103", exception.Message, StringComparison.Ordinal);

        void Compile() => AnalyzerRunner.Compile(source, cancellationToken);
    }

    #endregion
}
