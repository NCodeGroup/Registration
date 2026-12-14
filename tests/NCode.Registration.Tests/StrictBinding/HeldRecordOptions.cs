// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options whose properties hold, or hold none of, objects of the types that the strict-binding tests compare with a
/// held value's own properties, in each way a property can be declared.
/// </summary>
internal sealed class HeldRecordOptions
{
    /// <summary>
    /// Gets or sets the held size, a <see cref="SizeRecord" /> from its initializer.
    /// </summary>
    public SizeRecord Held { get; set; } = new(1);

    /// <summary>
    /// Gets or sets the annotated size, a nullable <see cref="SizeRecord" /> that holds a value from its initializer.
    /// </summary>
    public SizeRecord? Annotated { get; set; } = new(1);

    /// <summary>
    /// Gets the initialized size, which has an <c>init</c> accessor.
    /// </summary>
    public SizeRecord Initialized { get; init; } = new(1);

    /// <summary>
    /// Gets or sets the required size, which has the <c>required</c> modifier.
    /// </summary>
    public required SizeRecord Required { get; set; }

    /// <summary>
    /// Gets or sets the missing size, which holds no value until one is set.
    /// </summary>
    public SizeRecord? Missing { get; set; }

    /// <summary>
    /// Gets or sets the derived shape, declared as <see cref="ShapeBase" /> and holding a <see cref="SizedShape" />.
    /// </summary>
    public ShapeBase Derived { get; set; } = new SizedShape(1);

    /// <summary>
    /// Gets or sets the nested holder, a <see cref="RecordHolder" /> from its initializer.
    /// </summary>
    public RecordHolder Nested { get; set; } = new();

    /// <summary>
    /// Gets or sets the items, a list of <see cref="RecordHolder" />.
    /// </summary>
    public List<RecordHolder> Items { get; set; } = [];

    /// <summary>
    /// Gets or sets the wrapper, a <see cref="RecordWrapper" /> that holds no value until one is set.
    /// </summary>
    public RecordWrapper? Wrapper { get; set; }

    /// <summary>
    /// Gets or sets the wrappers, a list of <see cref="RecordWrapper" />.
    /// </summary>
    public List<RecordWrapper> Wrappers { get; set; } = [];

    /// <summary>
    /// Gets or sets the counter, a value type with a setter.
    /// </summary>
    public CounterStruct Counter { get; set; }

    /// <summary>
    /// Gets the fixed counter, a value type with no setter.
    /// </summary>
    public CounterStruct FixedCounter { get; }

    /// <summary>
    /// Gets the optional counter, a nullable value type with no setter that holds a value from its initializer.
    /// </summary>
    public CounterStruct? OptionalCounter { get; } = new CounterStruct();
}
