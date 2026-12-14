// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.Configuration;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Binds one element of a list, array, set or dictionary alone, as the configuration binder binds each element into
/// its collection, to find an element that the binder leaves out without raising the exception that binding it threw.
/// </summary>
// See ADR-1016 decision 5.
internal static class ConfigurationElementProbe
{
    /// <summary>
    /// Says whether the binder leaves an element out of its collection for a reason of its own, such as a type it
    /// can't create from configuration.
    /// </summary>
    /// <param name="element">The configuration section of the element.</param>
    /// <param name="elementType">The collection's element type, or a dictionary's value type.</param>
    /// <returns>
    /// <see langword="true" /> when the binder leaves the element out; <see langword="false" /> when it binds the
    /// element or the element is an empty collection, which holds nothing to leave out.
    /// </returns>
    /// <exception cref="TargetInvocationException">
    /// A setter, or a constructor with parameters, of the element threw, as the binder raises it for a property.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The element's parameterless constructor threw, inside the exception the binder raises for a property.
    /// </exception>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public static bool IsLeftOut(IConfigurationSection element, Type elementType)
    {
        var configuration = new SingleElementConfiguration(element);
        var listType = typeof(List<>).MakeGenericType(elementType);
        var bound = configuration.Get(listType);
        if (bound is ICollection { Count: 1 })
        {
            return false;
        }

        var hasChildKeys = element.GetChildren().Any();
        var isEmpty = !hasChildKeys && string.IsNullOrEmpty(element.Value);
        if (isEmpty && BoundTypeRules.TryGetElementType(elementType, out _))
        {
            // An empty collection holds nothing the operator wrote: the binder binds it as an empty collection or
            // leaves it out.
            return false;
        }

        var exception = hasChildKeys
            ? RaiseWithChildKeys(element, elementType)
            : RaiseWithoutChildKeys(configuration, listType);
        if (exception is not null && IsRaisedByCallerCode(exception))
        {
            ExceptionDispatchInfo.Throw(exception);
        }

        return true;
    }

    /// <summary>
    /// Binds an element with child keys alone as the binder binds a property, which raises the exception that
    /// binding it in its collection threw.
    /// </summary>
    /// <param name="element">The configuration section of the element.</param>
    /// <param name="elementType">The collection's element type, or a dictionary's value type.</param>
    /// <returns>The exception the binder raised, or null when it raised none.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private static Exception? RaiseWithChildKeys(IConfigurationSection element, Type elementType)
    {
        try
        {
            // Bound only for the exception it raises; the element itself is dropped.
            _ = element.Get(elementType);
            return null;
        }
        // The binder raises any exception: one of its own, or one that code the caller owns threw.
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>
    /// Binds an element with no child keys into a list again, with
    /// <see cref="BinderOptions.ErrorOnUnknownConfiguration" /> set, so the binder raises the exception that
    /// creating the element threw inside an exception of its own; with no child key, the option judges no key.
    /// </summary>
    /// <param name="configuration">The configuration whose only child is the element.</param>
    /// <param name="listType">The list of the element type that the element binds into.</param>
    /// <returns>The exception that creating the element threw, or null when the binder raised none.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private static Exception? RaiseWithoutChildKeys(
        SingleElementConfiguration configuration,
        Type listType
    )
    {
        try
        {
            // Bound only for the exception it raises; the list itself is dropped.
            _ = configuration.Get(listType, ReportErrors);
            return null;
        }
        // The binder raises the exception that creating the element threw inside an exception of its own.
        catch (InvalidOperationException exception)
        {
            return exception.InnerException;
        }
    }

    /// <summary>
    /// Sets the binder to raise the exception that binding an element throws instead of dropping the element.
    /// </summary>
    /// <param name="options">The binder's options.</param>
    private static void ReportErrors(BinderOptions options) =>
        options.ErrorOnUnknownConfiguration = true;

    /// <summary>
    /// Says whether code the caller owns threw an exception: reflection raises a
    /// <see cref="TargetInvocationException" /> around an exception that a setter or constructor throws, and the
    /// exception is one or holds one at any depth.
    /// </summary>
    /// <param name="exception">The exception the binder raised.</param>
    /// <returns><see langword="true" /> when a setter or constructor threw the exception.</returns>
    private static bool IsRaisedByCallerCode(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is TargetInvocationException)
            {
                return true;
            }
        }

        return false;
    }
}
