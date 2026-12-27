// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Core.Abstractions.State;

/// <summary>
///     Marks a state that belongs to a parent state inside a hierarchical state machine.
/// </summary>
public interface IHierarchicalState : IState
{
    /// <summary>
    ///     Gets the registered concrete parent state type, or <see langword="null" /> if this state is a root state.
    /// </summary>
    Type? ParentStateType
    {
        get;
    }
}
