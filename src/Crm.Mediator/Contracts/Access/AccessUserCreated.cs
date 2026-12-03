namespace Crm.Mediator.Contracts.Access;

/// <summary>
/// A CRM user was created at their first sign-in through <paramref name="Provider"/> (the configured identity provider's name).
/// Carries the ID only: subscribers that need more ask the Access module.
/// </summary>
public sealed record AccessUserCreated(Guid UserId, string Provider) : IIntegrationEvent;
