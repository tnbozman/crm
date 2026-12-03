namespace Crm.Mediator.Contracts.Access;

/// <summary>An admin disabled a CRM user (S1-10): they can no longer sign in, and their live sessions end. ID only.</summary>
public sealed record UserDisabled(Guid UserId) : IIntegrationEvent;
