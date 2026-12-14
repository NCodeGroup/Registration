// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Formats the message that lists every configuration mismatch of a section with its bound type.
/// </summary>
internal static class ConfigurationMismatchMessage
{
    /// <summary>
    /// Formats a header that names the section and the bound type, then one line per mismatch ordered by path.
    /// </summary>
    /// <param name="sectionPath">The configuration path of the section that was bound.</param>
    /// <param name="boundType">The type the section was bound to.</param>
    /// <param name="mismatches">The mismatches to list, in any order.</param>
    /// <returns>The message, one line per mismatch after the header, which never includes a configuration value.</returns>
    public static string Format(
        string sectionPath,
        Type boundType,
        IEnumerable<ConfigurationMismatch> mismatches
    )
    {
        var boundTypeName = TypeName(boundType);
        var header = $"The configuration section '{sectionPath}' does not match {boundTypeName}:";

        // A stable sort, so mismatches at one path keep the order they were found in.
        var orderedMismatches = mismatches.OrderBy(
            mismatch => mismatch.Path,
            StringComparer.OrdinalIgnoreCase
        );
        var lines = orderedMismatches.Select(mismatch => $"- '{mismatch.Path}': {mismatch.Reason}");
        var allLines = lines.Prepend(header);
        return string.Join(Environment.NewLine, allLines);
    }

    /// <summary>
    /// Formats a header that names the section, then one line per key path that no options type takes, ordered by path.
    /// </summary>
    /// <param name="sectionPath">The configuration path of the section that was checked.</param>
    /// <param name="keyPaths">The configuration paths of the unknown keys, in any order.</param>
    /// <returns>The message, one line per key path after the header, which never includes a configuration value.</returns>
    public static string FormatUnknownChildren(string sectionPath, IEnumerable<string> keyPaths)
    {
        var header =
            $"The configuration section '{sectionPath}' has keys that no options type takes:";

        var orderedPaths = keyPaths.Order(StringComparer.OrdinalIgnoreCase);
        var lines = orderedPaths.Select(path => $"- '{path}'");
        var allLines = lines.Prepend(header);
        return string.Join(Environment.NewLine, allLines);
    }

    /// <summary>
    /// Names a type without its namespace, with generic arguments in angle brackets and a nullable value type with
    /// <c>?</c>, such as <c>List&lt;String&gt;</c> or <c>Int32?</c>.
    /// </summary>
    /// <param name="type">The type to name.</param>
    /// <returns>The type's name.</returns>
    public static string TypeName(Type type)
    {
        var underlyingType = Nullable.GetUnderlyingType(type);
        if (underlyingType is not null)
        {
            var underlyingName = TypeName(underlyingType);
            return underlyingName + "?";
        }

        if (!type.IsGenericType)
        {
            return type.Name;
        }

        var name = type.Name;
        var backtickIndex = name.IndexOf('`', StringComparison.Ordinal);
        var baseName = name[..backtickIndex];
        var argumentNames = type.GenericTypeArguments.Select(TypeName);
        var arguments = string.Join(", ", argumentNames);
        return $"{baseName}<{arguments}>";
    }
}
