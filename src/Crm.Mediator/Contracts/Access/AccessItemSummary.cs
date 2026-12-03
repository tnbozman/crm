namespace Crm.Mediator.Contracts.Access;

/// <summary>The answer to <see cref="GetAccessItemSummary"/>.</summary>
public sealed record AccessItemSummary(Guid ItemId, string Name);
