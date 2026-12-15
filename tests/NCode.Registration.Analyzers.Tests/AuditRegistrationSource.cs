// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Analyzers.Tests;

/// <summary>
/// Builds the C# source of the enumerable-registration rules' tests: a service, an implementation of it and a
/// registration method whose body holds the test's statements.
/// </summary>
internal static class AuditRegistrationSource
{
    /// <summary>
    /// The using directive that a source which calls NCode.Registration's extensions starts with, and that a source
    /// compiled without a reference to NCode.Registration leaves out.
    /// </summary>
    public const string RegistrationUsing = "using NCode.Registration;\n";

    /// <summary>
    /// Returns a source whose method <c>AuditRegistration.Configure(IServiceCollection services)</c> runs
    /// <paramref name="statements"/>, with the service <c>IAuditSink</c>, its implementation <c>FileAuditSink</c> and
    /// the namespaces of <c>ServiceDescriptor</c> and <c>TryAddEnumerable</c> in scope.
    /// </summary>
    /// <param name="statements">The statements, without the semicolon that ends the last one.</param>
    public static string Build(string statements) => $$"""
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.DependencyInjection.Extensions;

        public interface IAuditSink { }

        public sealed class FileAuditSink : IAuditSink { }

        public static class AuditRegistration
        {
            public static void Configure(IServiceCollection services)
            {
                {{statements}};
            }
        }
        """;
}
