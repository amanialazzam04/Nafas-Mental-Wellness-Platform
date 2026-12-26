namespace Nafas.Data;

public static class ClosureFinancialPolicy
{
    public static decimal Commission(decimal netService, decimal percentage) =>
        Math.Round(netService * percentage / 100m, 3, MidpointRounding.AwayFromZero);

    // Use the original settled amounts and cumulative reversals to absorb
    // rounding on the final refund.
    public static decimal CommissionAdjustment(decimal gross, decimal originalRefund,
        decimal originalCommission, decimal rate, decimal priorGrossAdjustment,
        decimal priorCommissionAdjustment, decimal nextRefund)
    {
        decimal cumulative=originalRefund-priorGrossAdjustment+nextRefund;
        if(nextRefund<=0 || cumulative>gross) throw new ArgumentOutOfRangeException(nameof(nextRefund));
        decimal remaining=cumulative==gross ? 0m : Commission(gross-cumulative,rate);
        return remaining-originalCommission-priorCommissionAdjustment;
    }
}
