namespace Erp101.Domain.Production;

/// <summary>How progress is reported: a percentage, or a completed quantity out of the lot size.</summary>
public enum ProgressMode
{
    Percent = 0,
    Quantity = 1,
}
