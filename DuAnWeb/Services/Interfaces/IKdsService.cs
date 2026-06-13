using DuAnWeb.Models.ViewModels.Kitchen;

namespace DuAnWeb.Services.Interfaces;

public interface IKdsService
{
    Task<KitchenOrdersPageViewModel> GetActiveOrdersAsync(CancellationToken cancellationToken = default);

    Task MarkItemDoneAsync(long orderItemId, long? preparedByUserId, CancellationToken cancellationToken = default);
}
