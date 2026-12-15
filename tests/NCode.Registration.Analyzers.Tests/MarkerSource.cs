// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Analyzers.Tests;

/// <summary>
/// Builds the C# source of the builder rules' tests: the markers <c>ClockLibrary</c> and <c>AuditLibrary</c> and the
/// test's own declarations, with <c>System</c>, <c>NCode.Registration</c> and the namespace of <c>IServiceCollection</c> in
/// scope.
/// </summary>
internal static class MarkerSource
{
    /// <summary>
    /// A source that declares, without a reference to NCode.Registration, a marker interface and an
    /// <c>IsRegistered</c> named as NCode.Registration names its own, and a method that takes a marker and calls
    /// <c>IsRegistered</c>.
    /// </summary>
    public const string WithoutRegistration = """
        using Microsoft.Extensions.DependencyInjection;

        public interface IRegistrationMarker<TMarker>;

        public readonly struct ClockLibrary : IRegistrationMarker<ClockLibrary>;

        public static class Registrations
        {
            public static bool IsRegistered<TMarker>(this IServiceCollection services) => false;

            public static IServiceCollection AddClock(IServiceCollection services, ClockLibrary clock)
            {
                _ = services.IsRegistered<ClockLibrary>();
                return services;
            }
        }
        """;

    /// <summary>
    /// Returns a source that declares the markers <c>ClockLibrary</c> and <c>AuditLibrary</c> and then
    /// <paramref name="declarations"/>.
    /// </summary>
    /// <param name="declarations">The types the test declares, which may use the markers.</param>
    /// <returns>The source, with the namespaces the summary names in scope.</returns>
    public static string Build(string declarations) => $$"""
        using System;
        using Microsoft.Extensions.DependencyInjection;
        using NCode.Registration;

        public readonly struct ClockLibrary : IRegistrationMarker<ClockLibrary>;

        public readonly struct AuditLibrary : IRegistrationMarker<AuditLibrary>;

        {{declarations}}
        """;
}
