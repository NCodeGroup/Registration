// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.ComponentModel;
using System.Globalization;

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Converts a string that holds an integer to a <see cref="ConvertibleRecord" /> of that size.
/// </summary>
internal sealed class ConvertibleRecordConverter : TypeConverter
{
    /// <summary>
    /// Says whether the converter converts from a type: a string, or a type the base converter takes.
    /// </summary>
    /// <param name="context">The context of the conversion.</param>
    /// <param name="sourceType">The type to convert from.</param>
    /// <returns><see langword="true" /> when the converter converts from the type.</returns>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <summary>
    /// Converts a string that holds an integer to a record of that size.
    /// </summary>
    /// <param name="context">The context of the conversion.</param>
    /// <param name="culture">The culture, which the conversion ignores for the invariant culture.</param>
    /// <param name="value">The value to convert.</param>
    /// <returns>The record.</returns>
    /// <exception cref="FormatException">The string holds no integer.</exception>
    public override object? ConvertFrom(
        ITypeDescriptorContext? context,
        CultureInfo? culture,
        object value
    )
    {
        if (value is not string text)
        {
            return base.ConvertFrom(context, culture, value);
        }

        var size = int.Parse(text, CultureInfo.InvariantCulture);
        return new ConvertibleRecord(size);
    }
}
