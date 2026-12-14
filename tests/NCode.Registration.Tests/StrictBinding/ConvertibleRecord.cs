// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.ComponentModel;
using System.Globalization;

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A record that the configuration binder binds through its constructor and whose <see cref="TypeConverter" />
/// converts a string to one of that size, so the binder takes a key's own value as one of it, with an amount setter
/// that throws for a negative amount.
/// </summary>
/// <param name="Size">The size, which a configuration key can name.</param>
[TypeConverter(typeof(ConvertibleRecord.SizeConverter))]
internal sealed record ConvertibleRecord(int Size)
{
    /// <summary>
    /// Gets or sets the amount, which must not be negative.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The amount set is negative.</exception>
    public int Amount
    {
        get;
        set => field = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>
    /// Converts a string that holds an integer to a <see cref="ConvertibleRecord" /> of that size.
    /// </summary>
    private sealed class SizeConverter : TypeConverter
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
}
