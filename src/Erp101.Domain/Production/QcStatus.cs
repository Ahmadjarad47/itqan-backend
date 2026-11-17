namespace Erp101.Domain.Production;

/// <summary>Quality control result of an operation's output.</summary>
public enum QcStatus
{
    Pending = 0,
    Passed = 1,
    Rejected = 2,
}
