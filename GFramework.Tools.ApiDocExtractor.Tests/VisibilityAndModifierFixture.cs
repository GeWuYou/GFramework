// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;

namespace GFramework.Tools.ApiDocExtractor.Tests;

/// <summary>
///     Fixture type exercising public, protected, internal, private, and parameter-modifier extraction rules.
/// </summary>
public class VisibilityAndModifierFixture
{
    /// <summary>
    ///     Public constant field verifying constant modifier formatting.
    /// </summary>
    public const int DefaultValue = 42;

    /// <summary>
    ///     Public static readonly field verifying combined static and readonly modifier formatting.
    /// </summary>
    public static readonly string DefaultTag = "sample";

    /// <summary>
    ///     Public nullable reference field verifying field-level nullable annotations.
    /// </summary>
    public string? OptionalField;

    /// <summary>
    ///     Protected static readonly field visible to derived types.
    /// </summary>
    protected static readonly int ProtectedSeed = 1;

    /// <summary>
    ///     Internal field excluded from extracted public/protected metadata.
    /// </summary>
    internal int InternalCounter;

    /// <summary>
    ///     Private protected field excluded because external assemblies cannot access it.
    /// </summary>
    private protected int PrivateProtectedState;

    /// <summary>
    ///     Private backing state excluded from extracted metadata.
    /// </summary>
    private int _privateState;

    /// <summary>
    ///     Initializes a new instance of the <see cref="VisibilityAndModifierFixture" /> class.
    /// </summary>
    /// <param name="id">Identifier assigned to the fixture.</param>
    public VisibilityAndModifierFixture(string id)
    {
        Id = id;
        Label = id;
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="VisibilityAndModifierFixture" /> class for subclasses.
    /// </summary>
    protected VisibilityAndModifierFixture()
    {
        Id = string.Empty;
        Label = string.Empty;
    }

    /// <summary>
    ///     Gets or initializes the fixture identifier using an init-only setter.
    /// </summary>
    public string Id
    {
        get; init;
    }

    /// <summary>
    ///     Gets the fixture label with a non-public setter that must render as get-only.
    /// </summary>
    public string Label
    {
        get; private set;
    }

    /// <summary>
    ///     Gets or sets an optional title exercising nullable reference property annotations.
    /// </summary>
    public string? OptionalTitle
    {
        get;
        set;
    }

    /// <summary>
    ///     Gets a protected note exposed on unsealed classes and suppressed on sealed subclasses.
    /// </summary>
    protected virtual string ProtectedNote => Id;

    /// <summary>
    ///     Gets an internal note excluded from extracted metadata.
    /// </summary>
    internal string InternalNote => Id;

    /// <summary>
    ///     Gets an indexed value to verify indexer parameter extraction and doc IDs.
    /// </summary>
    /// <param name="index">Zero-based lookup index.</param>
    /// <returns>Computed integer value.</returns>
    public int this[int index] => index + _privateState + PrivateProtectedState + InternalCounter + ProtectedSeed;

    /// <summary>
    ///     Public event verifying event extraction.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    ///     Public generic event verifying nested nullable reference annotations on event types.
    /// </summary>
    public event EventHandler<EventArgs?>? NullableChanged;

    /// <summary>
    ///     Protected event visible on unsealed classes.
    /// </summary>
    protected event EventHandler? ProtectedChanged;

    /// <summary>
    ///     Internal event excluded from extracted metadata.
    /// </summary>
    internal event EventHandler? InternalChanged;

    /// <summary>
    ///     Attempts to look up text by key using an <see langword="out"/> parameter.
    /// </summary>
    /// <param name="key">Lookup key.</param>
    /// <param name="text">Resolved text output.</param>
    /// <returns><see langword="true" /> when <paramref name="key" /> is non-empty.</returns>
    public bool TryGet(string key, out string text)
    {
        if (string.IsNullOrEmpty(key))
        {
            text = Id;
            return false;
        }

        text = key;
        return true;
    }

    /// <summary>
    ///     Accepts a read-only by-reference <see langword="in" /> parameter.
    /// </summary>
    /// <param name="count">Input count passed by read-only reference.</param>
    /// <returns>Adjusted count.</returns>
    public int AcceptIn(in int count)
    {
        return count + _privateState;
    }

    /// <summary>
    ///     Mutates a <see langword="ref" /> parameter in place.
    /// </summary>
    /// <param name="counter">Counter incremented by the method.</param>
    public void Increment(ref int counter)
    {
        counter += _privateState + 1;
    }

    /// <summary>
    ///     Reads a <c>ref readonly</c> parameter requiring a variable location.
    /// </summary>
    /// <param name="value">Read-only reference parameter.</param>
    /// <returns>Offset integer value.</returns>
    public int ReadOnlyRef(ref readonly int value)
    {
        return value + _privateState;
    }

    /// <summary>
    ///     Counts items supplied via a <see langword="params" /> array parameter.
    /// </summary>
    /// <param name="items">Variadic string array.</param>
    /// <returns>Item count plus internal state.</returns>
    public int CountItems(params string[] items)
    {
        return items.Length + _privateState;
    }

    /// <summary>
    ///     Generic method exercising method-level type parameter decoding.
    /// </summary>
    /// <typeparam name="T">Value type to echo.</typeparam>
    /// <param name="value">Input value.</param>
    /// <returns>The supplied value.</returns>
    public T Echo<T>(T value)
    {
        _privateState++;
        return value;
    }

    /// <summary>
    ///     Method exercising <see cref="Nullable{T}" /> and generic interface instantiations.
    /// </summary>
    /// <param name="keys">Read-only key collection.</param>
    /// <returns>Optional key count.</returns>
    public int? LookupOptional(IReadOnlyList<string> keys)
    {
        return keys.Count > 0 ? keys.Count + _privateState : null;
    }

    /// <summary>
    ///     Returns an optional display name exercising nullable reference return annotations.
    /// </summary>
    /// <returns>Optional title or field text, or <see langword="null" />.</returns>
    public string? GetNullableName()
    {
        return OptionalTitle ?? OptionalField;
    }

    /// <summary>
    ///     Asynchronously resolves an optional string value exercising nested generic value-type and reference-type nullability.
    /// </summary>
    /// <param name="key">Optional lookup key.</param>
    /// <param name="items">Optional list of optional candidate items.</param>
    /// <returns>Asynchronous task producing an optional matched string.</returns>
    [SuppressMessage(
        "Design",
        "MA0016:Prefer using collection abstraction instead of implementation",
        Justification = "Test fixture intentionally exercises nullable List signatures.")]
    public ValueTask<string?> FetchNullableAsync(string? key, List<string?>? items)
    {
        var candidate = items is { Count: > 0 } ? items[0] : key;
        return ValueTask.FromResult(candidate ?? OptionalTitle);
    }

    /// <summary>
    ///     Protected virtual action included on unsealed classes.
    /// </summary>
    protected virtual void ProtectedAction()
    {
        _privateState++;
    }

    /// <summary>
    ///     Protected internal action included because external subclasses can invoke it.
    /// </summary>
    protected internal void ProtectedInternalAction()
    {
        _privateState++;
    }

    /// <summary>
    ///     Internal helper exercising private and internal members to prevent unused-member diagnostics.
    /// </summary>
    internal void InternalOnlyAction()
    {
        Label = InternalNote;
        InternalCounter++;
        PrivateHelper();
        PrivateProtectedHelper();
        Changed?.Invoke(this, EventArgs.Empty);
        NullableChanged?.Invoke(this, EventArgs.Empty);
        ProtectedChanged?.Invoke(this, EventArgs.Empty);
        InternalChanged?.Invoke(this, EventArgs.Empty);
        OptionalField = OptionalTitle;
        _ = new HiddenNestedClass().Marker;
        _ = new PrivateNestedClass().Marker;
    }

    /// <summary>
    ///     Private protected helper excluded from external API metadata.
    /// </summary>
    private protected void PrivateProtectedHelper()
    {
        PrivateProtectedState++;
    }

    /// <summary>
    ///     Private helper excluded from external API metadata.
    /// </summary>
    private void PrivateHelper()
    {
        _privateState++;
    }

    /// <summary>
    ///     Public nested class included in extracted metadata.
    /// </summary>
    public sealed class PublicNestedClass
    {
        /// <summary>
        ///     Gets a constant label exposed on the public nested type.
        /// </summary>
        public string Name { get; } = nameof(PublicNestedClass);
    }

    /// <summary>
    ///     Protected nested class included because the enclosing class is unsealed.
    /// </summary>
    protected class ProtectedNestedClass
    {
        /// <summary>
        ///     Gets a constant label exposed on the protected nested type.
        /// </summary>
        public string Name { get; } = nameof(ProtectedNestedClass);
    }

    /// <summary>
    ///     Internal nested class excluded from extracted metadata.
    /// </summary>
    internal sealed class HiddenNestedClass
    {
        /// <summary>
        ///     Gets a marker string used by internal helper references.
        /// </summary>
        public string Marker { get; } = nameof(HiddenNestedClass);
    }

    /// <summary>
    ///     Private nested class excluded from extracted metadata.
    /// </summary>
    private sealed class PrivateNestedClass
    {
        /// <summary>
        ///     Gets a marker string used by internal helper references.
        /// </summary>
        public string Marker { get; } = nameof(PrivateNestedClass);
    }
}
