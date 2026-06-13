using DuAnWeb.Models.ViewModels.Cashier;

namespace DuAnWeb.Services.Interfaces;

public interface IPaymentService
{
    Task<PaymentSuccessViewModel> ConfirmCashPaymentAsync(
        PaymentConfirmViewModel request,
        long cashierUserId,
        CancellationToken cancellationToken = default);

    Task<PaymentSuccessViewModel?> GetPaymentSuccessAsync(long billId, CancellationToken cancellationToken = default);
}
