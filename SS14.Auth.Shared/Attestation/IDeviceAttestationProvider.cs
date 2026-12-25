using System;
using System.Threading.Tasks;
using SS14.Auth.Shared.Data;
using SS14.Auth.Shared.Sessions;

#nullable enable

namespace SS14.Auth.Shared.Attestation;

/// <summary>
/// An attested device for a login session.
/// </summary>
/// <param name="Id">Opaque attested device identifier.</param>
/// <param name="AttestedAt">When the attestation that produced <paramref name="Id"/> happened.</param>
public sealed record AttestedDevice(byte[] Id, DateTimeOffset AttestedAt);

/// <summary>
/// Source of device attestation results for login sessions. Only used to pass the result on to game servers
/// through <c>hasJoined</c>.
/// </summary>
/// <remarks>
/// The default, <see cref="NoDeviceAttestationProvider"/>, never reports an attested device. Register another
/// implementation to provide real results.
/// </remarks>
public interface IDeviceAttestationProvider
{
    /// <summary>
    /// Looks up the attested device for a login session.
    /// </summary>
    /// <returns>The attested device, or null if the session isn't attested.</returns>
    Task<AttestedDevice?> GetAttestedDevice(SpaceUser user, SessionToken session);
}

/// <summary>
/// Default <see cref="IDeviceAttestationProvider"/>: no session is ever attested.
/// </summary>
public sealed class NoDeviceAttestationProvider : IDeviceAttestationProvider
{
    public Task<AttestedDevice?> GetAttestedDevice(SpaceUser user, SessionToken session)
    {
        return Task.FromResult<AttestedDevice?>(null);
    }
}
