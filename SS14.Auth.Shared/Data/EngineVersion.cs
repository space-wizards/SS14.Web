#nullable enable

using System;
using System.ComponentModel.DataAnnotations;

namespace SS14.Auth.Shared.Data;

/// <summary>
/// A published RobustToolbox version, mirrored from the engine build manifest.
/// </summary>
public sealed class EngineVersion
{
    public const int MaxCommentLength = 500;

    [Key] public string Version { get; set; } = default!;

    public bool Revoked { get; set; }

    /// <summary>
    /// When we first saw this version as revoked. Null if it was already revoked before we started tracking.
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// The version to use instead of this one, if there is any.
    /// </summary>
    public string? Replacement { get; set; }

    /// <summary>
    /// Public comment set by an admin. Not touched by manifest updates.
    /// </summary>
    [MaxLength(MaxCommentLength)] public string Comment { get; set; } = "";
}

/// <summary>
/// Single row containing the state of the <see cref="EngineVersion"/> table.
/// </summary>
public sealed class EngineVersionState
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    /// <summary>
    /// Last time any of the published data changed.
    /// </summary>
    public DateTime Updated { get; set; }

    /// <summary>
    /// Last time the engine manifest was successfully checked.
    /// </summary>
    public DateTime Checked { get; set; }
}
