// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using NCode.Registration;

namespace SiteSamples.Guides;

public static class MailLibraryRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceBuilder<MailLibrary> AddMailLibrary() =>
            services.NewBuilder<MailLibrary>();
    }
}
