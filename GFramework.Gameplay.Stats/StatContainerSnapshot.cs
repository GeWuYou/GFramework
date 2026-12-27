// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace GFramework.Gameplay.Stats;

/// <summary>
///     Immutable snapshot of evaluated stat values and base values captured from a <see cref="StatContainer" />.
/// </summary>
public sealed class StatContainerSnapshot
{
    private readonly Dictionary<string, float> _values;
    private readonly Dictionary<string, float> _baseValues;

    /// <summary>
    ///     Initializes a <see cref="StatContainerSnapshot" /> by defensively copying the supplied evaluated and base value maps.
    /// </summary>
    /// <param name="values">Evaluated final stat values.</param>
    /// <param name="baseValues">Base stat values before modifiers.</param>
    /// <param name="comparer">Optional key comparer; defaults to <see cref="StringComparer.Ordinal" />.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="values" /> or <paramref name="baseValues" /> is <see langword="null" />.
    /// </exception>
    public StatContainerSnapshot(
        IReadOnlyDictionary<string, float> values,
        IReadOnlyDictionary<string, float> baseValues,
        IEqualityComparer<string>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(baseValues);

        var keyComparer = comparer ?? StringComparer.Ordinal;
        _values = new Dictionary<string, float>(values.Count, keyComparer);
        foreach (var pair in values)
        {
            _values[pair.Key] = pair.Value;
        }

        _baseValues = new Dictionary<string, float>(baseValues.Count, keyComparer);
        foreach (var pair in baseValues)
        {
            _baseValues[pair.Key] = pair.Value;
        }

        Values = new ReadOnlyDictionary<string, float>(_values);
        BaseValues = new ReadOnlyDictionary<string, float>(_baseValues);
    }

    /// <summary>
    ///     Initializes a snapshot directly over freshly allocated dictionaries owned exclusively by this instance.
    /// </summary>
    /// <param name="ownedValues">Freshly allocated evaluated value dictionary.</param>
    /// <param name="ownedBaseValues">Freshly allocated base value dictionary.</param>
    internal StatContainerSnapshot(
        Dictionary<string, float> ownedValues,
        Dictionary<string, float> ownedBaseValues)
    {
        _values = ownedValues;
        _baseValues = ownedBaseValues;
        Values = new ReadOnlyDictionary<string, float>(_values);
        BaseValues = new ReadOnlyDictionary<string, float>(_baseValues);
    }

    /// <summary>Gets an immutable map of stat keys to their evaluated values.</summary>
    public IReadOnlyDictionary<string, float> Values
    {
        get;
    }

    /// <summary>Gets an immutable map of stat keys to their base values.</summary>
    public IReadOnlyDictionary<string, float> BaseValues
    {
        get;
    }

    /// <summary>Gets the number of stats captured in this snapshot.</summary>
    public int Count => _values.Count;

    /// <summary>Determines whether this snapshot contains <paramref name="statKey" />.</summary>
    /// <param name="statKey">The stat key to look up.</param>
    /// <returns><see langword="true" /> if <paramref name="statKey" /> is present; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    public bool ContainsStat(string statKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        return _values.ContainsKey(statKey);
    }

    /// <summary>Attempts to retrieve the evaluated value of <paramref name="statKey" />.</summary>
    /// <param name="statKey">The stat key to look up.</param>
    /// <param name="value">When this method returns <see langword="true" />, contains the evaluated stat value; otherwise <c>0</c>.</param>
    /// <returns><see langword="true" /> if <paramref name="statKey" /> is present; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    public bool TryGetValue(string statKey, out float value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        return _values.TryGetValue(statKey, out value);
    }

    /// <summary>Attempts to retrieve the base value of <paramref name="statKey" />.</summary>
    /// <param name="statKey">The stat key to look up.</param>
    /// <param name="baseValue">When this method returns <see langword="true" />, contains the base stat value; otherwise <c>0</c>.</param>
    /// <returns><see langword="true" /> if <paramref name="statKey" /> is present; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    public bool TryGetBaseValue(string statKey, out float baseValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        return _baseValues.TryGetValue(statKey, out baseValue);
    }

    /// <summary>Gets the evaluated value of <paramref name="statKey" />.</summary>
    /// <param name="statKey">The stat key to look up.</param>
    /// <returns>The evaluated stat value.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException"><paramref name="statKey" /> is not present in this snapshot.</exception>
    public float GetValue(string statKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        if (!_values.TryGetValue(statKey, out var value))
        {
            throw new KeyNotFoundException(
$"Stat '{statKey}' was not found in the snapshot.");
        }

        return value;
    }

    /// <summary>Gets the base value of <paramref name="statKey" />.</summary>
    /// <param name="statKey">The stat key to look up.</param>
    /// <returns>The base stat value.</returns>
    /// <exception cref="ArgumentException"><paramref name="statKey" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException"><paramref name="statKey" /> is not present in this snapshot.</exception>
    public float GetBaseValue(string statKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statKey);
        if (!_baseValues.TryGetValue(statKey, out var baseValue))
        {
            throw new KeyNotFoundException(
$"Stat '{statKey}' was not found in the snapshot.");
        }

        return baseValue;
    }
}
