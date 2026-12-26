// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using JetBrains.Annotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NCode.Registration.Logging;
using NCode.Registration.StrictBinding;

namespace NCode.Registration;

/// <summary>
/// Provides various extension methods for <see cref="IServiceCollection"/>.
/// </summary>
/// <seealso href="/guides/write-a-library-registration/"/>
[PublicAPI]
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Gets the marker type a <see cref="ServiceDescriptor"/> registers: the type argument of its non-keyed
    /// <see cref="IRegistrationMarker{TMarker}"/> service type, as <c>AddRegistrationMarker</c> registers it.
    /// </summary>
    /// <param name="descriptor">The <see cref="ServiceDescriptor"/> to read.</param>
    /// <returns>The marker type, or <c>null</c> when the descriptor registers no marker.</returns>
    private static Type? GetMarkerType(ServiceDescriptor descriptor)
    {
        // An open generic service type has no type argument to read.
        if (descriptor.IsKeyedService || !descriptor.ServiceType.IsConstructedGenericType)
        {
            return null;
        }

        var definition = descriptor.ServiceType.GetGenericTypeDefinition();
        if (definition != typeof(IRegistrationMarker<>))
        {
            return null;
        }

        return descriptor.ServiceType.GenericTypeArguments[0];
    }

    /// <summary>
    /// Provides extension methods for <see cref="IServiceCollection"/> to manage registration markers.
    /// </summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection"/> to extend.</param>
    extension(IServiceCollection serviceCollection)
    {
        /// <summary>
        /// Determines whether the <typeparamref name="TMarker"/> registration marker is already registered in the
        /// <see cref="IServiceCollection"/>: a non-keyed <see cref="IRegistrationMarker{TMarker}"/> service, as
        /// <c>AddRegistrationMarker</c> registers it. Another service that holds a <typeparamref name="TMarker"/>
        /// instance doesn't count, and neither does a keyed registration.
        /// </summary>
        /// <typeparam name="TMarker">The type that discriminates the marker interface.</typeparam>
        /// <returns><c>true</c> if the marker is registered; otherwise, <c>false</c>.</returns>
        [PublicAPI]
        public bool IsRegistered<TMarker>()
            where TMarker : IRegistrationMarker<TMarker>, new()
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            return serviceCollection.Any(descriptor =>
                descriptor.ServiceType == typeof(IRegistrationMarker<TMarker>)
                && !descriptor.IsKeyedService
            );
        }

        /// <summary>
        /// Gets the marker types the <see cref="IServiceCollection"/> registers, each once, in the order they were
        /// first registered: the <c>TMarker</c> of each non-keyed <see cref="IRegistrationMarker{TMarker}"/> service,
        /// as <c>AddRegistrationMarker</c> registers it.
        /// </summary>
        /// <returns>The registered marker types, or an empty list when none is registered.</returns>
        [PublicAPI]
        public IReadOnlyList<Type> GetRegistrationMarkers()
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            List<Type>? markerTypes = null;
            foreach (var descriptor in serviceCollection)
            {
                var markerType = GetMarkerType(descriptor);
                if (markerType is not null && markerTypes?.Contains(markerType) != true)
                {
                    (markerTypes ??= []).Add(markerType);
                }
            }

            return markerTypes ?? (IReadOnlyList<Type>)[];
        }

        /// <summary>
        /// Gets a <see cref="IServiceBuilder{TMarker}"/> over this <see cref="IServiceCollection"/> for a library that
        /// is registered already, such as by another part of the composition root, without registering its marker.
        /// </summary>
        /// <typeparam name="TMarker">The type that discriminates the service builder.</typeparam>
        /// <returns>The <see cref="IServiceBuilder{TMarker}"/> instance.</returns>
        /// <exception cref="InvalidOperationException">
        /// The <typeparamref name="TMarker"/> registration marker isn't registered.
        /// </exception>
        [PublicAPI]
        public IServiceBuilder<TMarker> GetBuilder<TMarker>()
            where TMarker : IRegistrationMarker<TMarker>, new()
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            if (!serviceCollection.IsRegistered<TMarker>())
            {
                throw new InvalidOperationException(
                    $"Services for '{typeof(TMarker).FullName}' have not been registered."
                );
            }

            return new ServiceBuilder<TMarker>(serviceCollection, registerMarker: false);
        }

        /// <summary>
        /// Registers a new registration marker with the specified type discriminator in the <see cref="IServiceCollection"/>.
        /// </summary>
        /// <typeparam name="TMarker">The type that discriminates the marker interface.</typeparam>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining additional calls.</returns>
        /// <exception cref="InvalidOperationException">
        /// The <typeparamref name="TMarker"/> registration marker is already registered.
        /// </exception>
        /// <remarks>
        /// A registration marker records that a library is registered: <c>IsRegistered</c> reports it, and the library's
        /// <see cref="IServiceBuilder{TMarker}"/> lets each registration that needs the library prove at compile time
        /// that it is registered.
        /// </remarks>
        [PublicAPI]
        public IServiceCollection AddRegistrationMarker<TMarker>()
            where TMarker : IRegistrationMarker<TMarker>, new()
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            var marker = new TMarker();

            if (serviceCollection.IsRegistered<TMarker>())
            {
                throw new InvalidOperationException(
                    $"Services for '{typeof(TMarker).FullName}' have already been registered."
                );
            }

            return serviceCollection.AddSingleton<IRegistrationMarker<TMarker>>(marker);
        }

        /// <summary>
        /// Registers <paramref name="instance"/> as a singleton <typeparamref name="TService"/>, one of several of that
        /// service, unless the same instance is already registered for it. <c>TryAddEnumerable</c> keeps one
        /// registration per implementation type, which would drop every other instance of the same type, such as the
        /// other handlers or validators an application registers; this keeps them all and still makes a repeated
        /// registration of one instance safe.
        /// </summary>
        /// <typeparam name="TService">The service type the instance is registered as.</typeparam>
        /// <param name="instance">The instance to register.</param>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining additional calls.</returns>
        [PublicAPI]
        public IServiceCollection TryAddEnumerableInstance<TService>(TService instance)
            where TService : class
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);
            ArgumentNullException.ThrowIfNull(instance);

            if (
                !serviceCollection.Any(descriptor =>
                    descriptor.ServiceType == typeof(TService)
                    && !descriptor.IsKeyedService
                    && ReferenceEquals(descriptor.ImplementationInstance, instance)
                )
            )
            {
                serviceCollection.AddSingleton(instance);
            }

            return serviceCollection;
        }

        /// <summary>
        /// Registers each of <paramref name="instances"/>, in order, as <c>TryAddEnumerableInstance</c> does: as a
        /// singleton <typeparamref name="TService"/>, one of several of that service, unless the same instance is
        /// already registered for it.
        /// </summary>
        /// <typeparam name="TService">The service type the instances are registered as.</typeparam>
        /// <param name="instances">The instances to register.</param>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining additional calls.</returns>
        /// <exception cref="ArgumentException">
        /// <paramref name="instances"/> holds a <c>null</c> element; no instance is registered.
        /// </exception>
        [PublicAPI]
        public IServiceCollection TryAddEnumerableInstances<TService>(
            IEnumerable<TService> instances
        )
            where TService : class
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);
            ArgumentNullException.ThrowIfNull(instances);

            // Every element is checked before the first registers, so a null element leaves the collection as it was.
            TService[] items = [.. instances];
            if (Array.Exists(items, item => item is null))
            {
                throw new ArgumentException(
                    "The sequence holds a null element; no instance was registered.",
                    nameof(instances)
                );
            }

            foreach (var item in items)
            {
                serviceCollection.TryAddEnumerableInstance(item);
            }

            return serviceCollection;
        }

        /// <summary>
        /// Registers <typeparamref name="TImplementation"/> as a singleton <typeparamref name="TService"/>, one of
        /// several implementations of that service, unless it is already registered for it, as
        /// <c>TryAddEnumerable</c> does with a <see cref="ServiceDescriptor"/> of that lifetime.
        /// </summary>
        /// <typeparam name="TService">The service type the implementation is registered as.</typeparam>
        /// <typeparam name="TImplementation">The implementation type.</typeparam>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining additional calls.</returns>
        /// <exception cref="ArgumentException">
        /// <typeparamref name="TImplementation"/> is <typeparamref name="TService"/>.
        /// </exception>
        [PublicAPI]
        public IServiceCollection TryAddEnumerableSingleton<
            TService,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
                TImplementation
        >()
            where TService : class
            where TImplementation : class, TService
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            var descriptor = ServiceDescriptor.Singleton<TService, TImplementation>();
            serviceCollection.TryAddEnumerable(descriptor);
            return serviceCollection;
        }

        /// <summary>
        /// Registers <typeparamref name="TImplementation"/> as a scoped <typeparamref name="TService"/>, one of
        /// several implementations of that service, unless it is already registered for it, as
        /// <c>TryAddEnumerable</c> does with a <see cref="ServiceDescriptor"/> of that lifetime.
        /// </summary>
        /// <typeparam name="TService">The service type the implementation is registered as.</typeparam>
        /// <typeparam name="TImplementation">The implementation type.</typeparam>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining additional calls.</returns>
        /// <exception cref="ArgumentException">
        /// <typeparamref name="TImplementation"/> is <typeparamref name="TService"/>.
        /// </exception>
        [PublicAPI]
        public IServiceCollection TryAddEnumerableScoped<
            TService,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
                TImplementation
        >()
            where TService : class
            where TImplementation : class, TService
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            var descriptor = ServiceDescriptor.Scoped<TService, TImplementation>();
            serviceCollection.TryAddEnumerable(descriptor);
            return serviceCollection;
        }

        /// <summary>
        /// Registers <typeparamref name="TImplementation"/> as a transient <typeparamref name="TService"/>, one of
        /// several implementations of that service, unless it is already registered for it, as
        /// <c>TryAddEnumerable</c> does with a <see cref="ServiceDescriptor"/> of that lifetime.
        /// </summary>
        /// <typeparam name="TService">The service type the implementation is registered as.</typeparam>
        /// <typeparam name="TImplementation">The implementation type.</typeparam>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining additional calls.</returns>
        /// <exception cref="ArgumentException">
        /// <typeparamref name="TImplementation"/> is <typeparamref name="TService"/>.
        /// </exception>
        [PublicAPI]
        public IServiceCollection TryAddEnumerableTransient<
            TService,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
                TImplementation
        >()
            where TService : class
            where TImplementation : class, TService
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            var descriptor = ServiceDescriptor.Transient<TService, TImplementation>();
            serviceCollection.TryAddEnumerable(descriptor);
            return serviceCollection;
        }

        /// <summary>
        /// Registers <typeparamref name="TImplementation"/> as a singleton <typeparamref name="TService"/> under
        /// <paramref name="serviceKey"/>, one of several implementations of that service and key, unless it is
        /// already registered for them, as <c>TryAddEnumerable</c> does with a <see cref="ServiceDescriptor"/> of that
        /// lifetime. A <c>null</c> key registers it unkeyed.
        /// </summary>
        /// <typeparam name="TService">The service type the implementation is registered as.</typeparam>
        /// <typeparam name="TImplementation">The implementation type.</typeparam>
        /// <param name="serviceKey">The key the implementation is registered under, or <c>null</c> for none.</param>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining additional calls.</returns>
        /// <exception cref="ArgumentException">
        /// <typeparamref name="TImplementation"/> is <typeparamref name="TService"/>.
        /// </exception>
        [PublicAPI]
        public IServiceCollection TryAddEnumerableKeyedSingleton<
            TService,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
                TImplementation
        >(object? serviceKey)
            where TService : class
            where TImplementation : class, TService
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            var descriptor = ServiceDescriptor.KeyedSingleton<TService, TImplementation>(
                serviceKey
            );
            serviceCollection.TryAddEnumerable(descriptor);
            return serviceCollection;
        }

        /// <summary>
        /// Registers <typeparamref name="TImplementation"/> as a scoped <typeparamref name="TService"/> under
        /// <paramref name="serviceKey"/>, one of several implementations of that service and key, unless it is
        /// already registered for them, as <c>TryAddEnumerable</c> does with a <see cref="ServiceDescriptor"/> of that
        /// lifetime. A <c>null</c> key registers it unkeyed.
        /// </summary>
        /// <typeparam name="TService">The service type the implementation is registered as.</typeparam>
        /// <typeparam name="TImplementation">The implementation type.</typeparam>
        /// <param name="serviceKey">The key the implementation is registered under, or <c>null</c> for none.</param>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining additional calls.</returns>
        /// <exception cref="ArgumentException">
        /// <typeparamref name="TImplementation"/> is <typeparamref name="TService"/>.
        /// </exception>
        [PublicAPI]
        public IServiceCollection TryAddEnumerableKeyedScoped<
            TService,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
                TImplementation
        >(object? serviceKey)
            where TService : class
            where TImplementation : class, TService
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            var descriptor = ServiceDescriptor.KeyedScoped<TService, TImplementation>(serviceKey);
            serviceCollection.TryAddEnumerable(descriptor);
            return serviceCollection;
        }

        /// <summary>
        /// Registers <typeparamref name="TImplementation"/> as a transient <typeparamref name="TService"/> under
        /// <paramref name="serviceKey"/>, one of several implementations of that service and key, unless it is
        /// already registered for them, as <c>TryAddEnumerable</c> does with a <see cref="ServiceDescriptor"/> of that
        /// lifetime. A <c>null</c> key registers it unkeyed.
        /// </summary>
        /// <typeparam name="TService">The service type the implementation is registered as.</typeparam>
        /// <typeparam name="TImplementation">The implementation type.</typeparam>
        /// <param name="serviceKey">The key the implementation is registered under, or <c>null</c> for none.</param>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining additional calls.</returns>
        /// <exception cref="ArgumentException">
        /// <typeparamref name="TImplementation"/> is <typeparamref name="TService"/>.
        /// </exception>
        [PublicAPI]
        public IServiceCollection TryAddEnumerableKeyedTransient<
            TService,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
                TImplementation
        >(object? serviceKey)
            where TService : class
            where TImplementation : class, TService
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            var descriptor = ServiceDescriptor.KeyedTransient<TService, TImplementation>(
                serviceKey
            );
            serviceCollection.TryAddEnumerable(descriptor);
            return serviceCollection;
        }

        /// <summary>
        /// Creates a new <see cref="IServiceBuilder{TNewMarker}"/> over this <see cref="IServiceCollection"/>,
        /// discriminated by the specified marker type.
        /// </summary>
        /// <typeparam name="TNewMarker">The type that discriminates the new service builder.</typeparam>
        /// <returns>The newly created <see cref="IServiceBuilder{TNewMarker}"/> instance.</returns>
        /// <exception cref="InvalidOperationException">
        /// The <typeparamref name="TNewMarker"/> registration marker is already registered.
        /// </exception>
        [PublicAPI]
        public IServiceBuilder<TNewMarker> NewBuilder<TNewMarker>()
            where TNewMarker : IRegistrationMarker<TNewMarker>, new()
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            return new ServiceBuilder<TNewMarker>(serviceCollection);
        }

        /// <summary>
        /// Gets a <see cref="IServiceBuilder{TMarker}"/> over this <see cref="IServiceCollection"/> for a marker that
        /// several registrations share, such as each named store of one capability. The marker is registered once, by
        /// the first call.
        /// </summary>
        /// <typeparam name="TMarker">The type that discriminates the service builder.</typeparam>
        /// <returns>The <see cref="IServiceBuilder{TMarker}"/> instance.</returns>
        [PublicAPI]
        public IServiceBuilder<TMarker> GetOrAddBuilder<TMarker>()
            where TMarker : IRegistrationMarker<TMarker>, new()
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            if (serviceCollection.IsRegistered<TMarker>())
            {
                return new ServiceBuilder<TMarker>(serviceCollection, registerMarker: false);
            }

            return serviceCollection.NewBuilder<TMarker>();
        }

        /// <summary>
        /// Adds the <typeparamref name="TOptions"/> options under the default name, bound to
        /// <paramref name="section"/> as <c>BindStrictly</c> binds them and validated as the host starts. A reload
        /// reaches <see cref="IOptionsMonitor{TOptions}"/> only once the options bind and validate; otherwise it is
        /// logged at Error and the monitor keeps its previous options.
        /// </summary>
        /// <typeparam name="TOptions">The type of the options.</typeparam>
        /// <param name="section">The configuration section to bind the options to.</param>
        /// <returns>The <see cref="OptionsBuilder{TOptions}"/> to add more configuration or validation.</returns>
        [PublicAPI]
        [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
        [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
        public OptionsBuilder<TOptions> AddStrictOptions<
            [DynamicallyAccessedMembers(
                DynamicallyAccessedMemberTypes.PublicParameterlessConstructor
            )]
                TOptions
        >(IConfigurationSection section)
            where TOptions : class
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            return serviceCollection.AddStrictOptions<TOptions>(Options.DefaultName, section);
        }

        /// <summary>
        /// Adds the <typeparamref name="TOptions"/> options under <paramref name="name"/>, bound, validated and
        /// reloaded as the overload without a name does.
        /// </summary>
        /// <typeparam name="TOptions">The type of the options.</typeparam>
        /// <param name="name">The name of the options.</param>
        /// <param name="section">The configuration section to bind the options to.</param>
        /// <returns>The <see cref="OptionsBuilder{TOptions}"/> to add more configuration or validation.</returns>
        [PublicAPI]
        [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
        [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
        public OptionsBuilder<TOptions> AddStrictOptions<
            [DynamicallyAccessedMembers(
                DynamicallyAccessedMemberTypes.PublicParameterlessConstructor
            )]
                TOptions
        >(string name, IConfigurationSection section)
            where TOptions : class
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(section);

            var optionsBuilder = serviceCollection.AddOptions<TOptions>(name);
            optionsBuilder.Configure(options => section.BindStrictly(options));
            optionsBuilder.ValidateOnStart();
            serviceCollection.AddSingleton<IOptionsChangeTokenSource<TOptions>>(serviceProvider =>
                CreateChangeTokenSource<TOptions>(serviceProvider, name, section)
            );
            return optionsBuilder;
        }

        /// <summary>
        /// Registers <typeparamref name="TValidator"/> as a singleton <see cref="IValidateOptions{TOptions}"/>, one
        /// of several validators of the <typeparamref name="TOptions"/> options, unless it is already registered for
        /// them, as <c>TryAddEnumerableSingleton</c> does.
        /// </summary>
        /// <typeparam name="TOptions">The type of the options the validator validates.</typeparam>
        /// <typeparam name="TValidator">The validator type.</typeparam>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining additional calls.</returns>
        [PublicAPI]
        public IServiceCollection AddOptionsValidator<
            TOptions,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
                TValidator
        >()
            where TOptions : class
            where TValidator : class, IValidateOptions<TOptions>
        {
            ArgumentNullException.ThrowIfNull(serviceCollection);

            return serviceCollection.TryAddEnumerableSingleton<
                IValidateOptions<TOptions>,
                TValidator
            >();
        }
    }

    /// <summary>
    /// Creates the change token source of strictly bound options from the services that the container holds.
    /// </summary>
    /// <typeparam name="TOptions">The type of the options.</typeparam>
    /// <param name="serviceProvider">The container to resolve the options factory and the logger from.</param>
    /// <param name="name">The name of the options.</param>
    /// <param name="section">The configuration section whose reloads the source follows.</param>
    /// <returns>The new change token source.</returns>
    private static StrictOptionsChangeTokenSource<TOptions> CreateChangeTokenSource<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
            TOptions
    >(IServiceProvider serviceProvider, string name, IConfigurationSection section)
        where TOptions : class
    {
        var optionsFactory = serviceProvider.GetRequiredService<IOptionsFactory<TOptions>>();
        var loggerFactory = serviceProvider.GetService<ILoggerFactory>()
            ?? NullLoggerFactory.Instance;
        var logger = loggerFactory.CreateLogger(Log.StrictOptionsCategory);
        return new StrictOptionsChangeTokenSource<TOptions>(name, section, optionsFactory, logger);
    }
}
