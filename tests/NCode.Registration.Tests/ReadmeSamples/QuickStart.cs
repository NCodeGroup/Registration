// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace ReadmeSamples;

// begin-snippet: QuickStart
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NCode.Registration;

public readonly struct ClockLibrary : IRegistrationMarker<ClockLibrary>;

public readonly struct GreetingLibrary : IRegistrationMarker<GreetingLibrary>;

public sealed class GreetingOptions
{
    public string Greeting { get; set; } = "Hello";
}

public static class ClockLibraryRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceBuilder<ClockLibrary> AddClockLibrary()
        {
            services.TryAddSingleton(TimeProvider.System);
            return services.NewBuilder<ClockLibrary>();
        }
    }
}

public static class GreetingLibraryRegistration
{
    extension(IServiceBuilder<ClockLibrary> builder)
    {
        public IServiceBuilder<GreetingLibrary> AddGreetingLibrary(IConfigurationSection section)
        {
            builder
                .ServiceCollection.AddOptions<GreetingOptions>()
                .Configure(options => section.BindStrictly(options))
                .ValidateOnStart();
            return builder.NewBuilder<GreetingLibrary>();
        }
    }
}
// end-snippet
