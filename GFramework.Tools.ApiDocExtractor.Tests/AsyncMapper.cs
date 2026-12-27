// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading.Tasks;

namespace GFramework.Tools.ApiDocExtractor.Tests;

/// <summary>
///     Generic delegate fixture verifying nullable return types, nullable generic parameters,
///     and <see langword="out" /> nullable reference parameters in delegate declarations.
/// </summary>
/// <typeparam name="TInput">Reference input type constrained to <see langword="class" />.</typeparam>
/// <typeparam name="TResult">Unconstrained mapped result type.</typeparam>
/// <param name="input">Optional input value.</param>
/// <param name="error">Optional error message populated when mapping fails.</param>
/// <returns>Asynchronous task producing an optional mapped result.</returns>
public delegate ValueTask<TResult?> AsyncMapper<TInput, TResult>(TInput? input, out string? error)
    where TInput : class;
