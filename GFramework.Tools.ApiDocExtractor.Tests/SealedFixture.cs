// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Tools.ApiDocExtractor.Tests;

/// <summary>
///     Sealed subclass verifying that protected overrides on sealed types are excluded from API metadata.
/// </summary>
/// <remarks>
///     Initializes a new instance of the <see cref="SealedFixture" /> class.
/// </remarks>
/// <param name="id">Identifier passed to the base fixture.</param>
public sealed class SealedFixture(string id) : VisibilityAndModifierFixture(id)
{

    /// <summary>
    ///     Gets a protected note override that must be excluded because this type is sealed.
    /// </summary>
    protected override string ProtectedNote => Id;

    /// <summary>
    ///     Returns a public summary string exposed on the sealed type.
    /// </summary>
    /// <returns>The fixture identifier.</returns>
    public string Summary()
    {
        return Id;
    }

    /// <summary>
    ///     Protected override excluded because sealed classes cannot be inherited.
    /// </summary>
    protected override void ProtectedAction()
    {
        base.ProtectedAction();
    }

    /// <summary>
    ///     Internal helper excluded from extracted metadata.
    /// </summary>
    internal void InternalAction()
    {
        _ = ProtectedNote;
        ProtectedAction();
    }
}
