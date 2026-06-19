using DuAnWeb.Models.ViewModels.Cashier;

namespace DuAnWeb.Services.Interfaces;

public interface ICashierService
{
    Task<CashierTablesPageViewModel> GetTablesAsync(CancellationToken cancellationToken = default);

    Task<BillDetailViewModel?> GetBillBySessionAsync(long sessionId, CancellationToken cancellationToken = default);

    Task<BillDetailViewModel?> GetBillByTableAsync(int tableId, CancellationToken cancellationToken = default);

    Task ForceCloseSessionAsync(long sessionId, CancellationToken cancellationToken = default);
}
