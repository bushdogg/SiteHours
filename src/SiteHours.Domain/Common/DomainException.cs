namespace SiteHours.Domain.Common;

/// <summary>Thrown when an action isn't allowed in the entity's current state.</summary>
public sealed class DomainException(string message) : Exception(message);