using System.ComponentModel.DataAnnotations;

namespace Crm.Access.Dtos;

/// <summary>Disable or enable a user. <paramref name="Version"/> is the one the admin read (optimistic concurrency).</summary>
internal sealed record ChangeUserStatusRequest([Required, MaxLength(64)] string Version);
