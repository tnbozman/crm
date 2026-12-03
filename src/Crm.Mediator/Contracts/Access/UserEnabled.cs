namespace Crm.Mediator.Contracts.Access;

/// <summary>An admin enabled a disabled CRM user again (S1-10). ID only.</summary>
public sealed record UserEnabled(Guid UserId) : IIntegrationEvent;
