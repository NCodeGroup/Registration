// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace ReadmeSamples;

public interface IGreeter
{
    string Greet(string greeting);
}

public sealed class PlainGreeter : IGreeter
{
    public string Greet(string greeting) => greeting;
}

public sealed class LoudGreeter : IGreeter
{
    public string Greet(string greeting) => greeting.ToUpperInvariant();
}
