namespace Erp101.Infrastructure.Authentication;

/// <summary>
/// Marks the few endpoints an employee may call while they still have to change a password someone else chose: who they are,
/// changing it, and signing out.
/// </summary>
public sealed class AllowWhilePasswordChangeRequired;
