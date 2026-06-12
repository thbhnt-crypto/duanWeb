namespace DuAnWeb.Services;

public static class BillingCalculator
{
    private const decimal ServiceFeeRate = 0.05m;
    private const decimal TaxRate = 0.085m;

    public static BillMoney Calculate(decimal subtotal)
    {
        var serviceFee = Math.Round(subtotal * ServiceFeeRate, 0);
        var tax = Math.Round((subtotal + serviceFee) * TaxRate, 0);

        return new BillMoney
        {
            SubtotalAmount = subtotal,
            ServiceFeeAmount = serviceFee,
            TaxAmount = tax,
            FinalAmount = subtotal + serviceFee + tax
        };
    }
}

public sealed class BillMoney
{
    public decimal SubtotalAmount { get; init; }

    public decimal ServiceFeeAmount { get; init; }

    public decimal TaxAmount { get; init; }

    public decimal FinalAmount { get; init; }
}
