// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace SiteSamples.Guides;

public interface ICache
{
    string? Find(string key);
}
