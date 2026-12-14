// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;

namespace ReadmeSamples;

public sealed class GreetingOptionsValidator : IValidateOptions<GreetingOptions>
{
    public ValidateOptionsResult Validate(string? name, GreetingOptions options) =>
        options.Greeting.Length > 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Greeting is required.");
}
