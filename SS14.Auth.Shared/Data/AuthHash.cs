using System;
using System.ComponentModel.DataAnnotations;
using JetBrains.Annotations;

namespace SS14.Auth.Shared.Data;

public class AuthHash
{
    public long AuthHashId { get; set; }

    public Guid SpaceUserId { get; set; }
    public SpaceUser SpaceUser { get; set; }

    /// <summary>
    /// The HWID for the connection attempt from the client.
    /// </summary>
    public long? HwidId { get; set; }
    [CanBeNull] public Hwid Hwid { get; set; }

    /// <summary>
    /// The attested device ID of the login session used for the connection attempt, if it was attested.
    /// Copied at join time, like <see cref="Hwid"/>.
    /// </summary>
    [CanBeNull] public byte[] AttestedDeviceId { get; set; }

    /// <summary>
    /// When the attestation for <see cref="AttestedDeviceId"/> happened. Set if and only if that is.
    /// </summary>
    public DateTimeOffset? AttestedAt { get; set; }

    public DateTimeOffset Expires { get; set; }

    [Required]
    public byte[] Hash { get; set; }
}
