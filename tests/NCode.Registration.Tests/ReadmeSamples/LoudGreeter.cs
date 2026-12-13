// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace ReadmeSamples;

public sealed class LoudGreeter : IGreeter
{
    public string Greet(string greeting) => greeting.ToUpperInvariant();
}
