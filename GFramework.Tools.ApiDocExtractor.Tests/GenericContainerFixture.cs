// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Tools.ApiDocExtractor.Tests;

/// <summary>
///     Generic container fixture verifying nested generic parameter slicing and positional doc IDs.
/// </summary>
/// <typeparam name="TOuter">Outer container generic parameter.</typeparam>
public class GenericContainerFixture<TOuter>
{
    /// <summary>
    ///     Nested generic entry verifying outer-plus-inner generic parameter handling.
    /// </summary>
    /// <typeparam name="TInner">Inner entry generic parameter.</typeparam>
    public sealed class NestedEntry<TInner>
    {
        private TOuter? _outer;
        private TInner? _inner;

        /// <summary>
        ///     Binds both enclosing and nested generic values.
        /// </summary>
        /// <param name="outer">Value typed by the outer type parameter.</param>
        /// <param name="inner">Value typed by the inner type parameter.</param>
        public void Bind(TOuter outer, TInner inner)
        {
            _outer = outer;
            _inner = inner;
        }

        /// <summary>
        ///     Indicates whether both generic slots are non-null.
        /// </summary>
        /// <returns><see langword="true" /> when both values are populated.</returns>
        public bool HasValues()
        {
            return _outer is not null && _inner is not null;
        }
    }
}
