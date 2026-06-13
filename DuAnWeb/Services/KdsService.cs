using DuAnWeb.Data;
using DuAnWeb.Models.Enums;
using DuAnWeb.Models.ViewModels.Kitchen;
using DuAnWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Services;

public class KdsService(ApplicationDbContext db) : IKdsService
{
    public async Task<KitchenOrdersPageViewModel> GetActiveOrdersAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.Now;

        var activeOrders = await db.Orders
            .AsNoTracking()
            .Include(order => order.Session)
                .ThenInclude(session => session.Table)
            .Include(order => order.OrderItems)
            .Where(order => order.Session.ClosedAt == null)
            .Where(order => order.OrderItems.Any(item => item.PrepStatus == PrepStatus.PREPARING))
            .OrderBy(order => order.OrderedAt)
            .ToListAsync(cancellationToken);

        var orders = activeOrders
            .Select(order => new KitchenOrderViewModel
            {
                OrderId = order.OrderId,
                OrderNo = order.OrderNo,
                SessionId = order.SessionId,
                SessionCode = order.Session.SessionCode,
                TableCode = order.Session.Table.TableCode,
                TableName = order.Session.Table.TableName,
                OrderedAt = order.OrderedAt,
                WaitingMinutes = Math.Max(0, (int)(now - order.OrderedAt).TotalMinutes),
                Items = order.OrderItems
                    .Where(item => item.PrepStatus != PrepStatus.CANCELLED)
                    .OrderBy(item => item.CreatedAt)
                    .Select(item => new KitchenOrderItemViewModel
                    {
                        OrderItemId = item.OrderItemId,
                        ItemName = item.ItemNameSnapshot,
                        Quantity = item.Quantity,
                        Note = item.LineNote,
                        PrepStatus = item.PrepStatus.ToString(),
                        CreatedAt = item.CreatedAt
                    })
                    .ToList()
            })
            .ToList();

        return new KitchenOrdersPageViewModel
        {
            UpdatedAt = now,
            Orders = orders
        };
    }

    public async Task MarkItemDoneAsync(long orderItemId, long? preparedByUserId, CancellationToken cancellationToken = default)
    {
        var item = await db.OrderItems.SingleOrDefaultAsync(x => x.OrderItemId == orderItemId, cancellationToken);

        if (item == null)
        {
            throw new KeyNotFoundException("Khong tim thay mon can cap nhat.");
        }

        if (item.PrepStatus == PrepStatus.DONE)
        {
            return;
        }

        if (item.PrepStatus == PrepStatus.CANCELLED)
        {
            throw new InvalidOperationException("Mon da huy nen khong the danh dau DONE.");
        }

        item.PrepStatus = PrepStatus.DONE;
        item.PreparedAt = DateTime.Now;
        item.PreparedByUserId = preparedByUserId;
        item.UpdatedAt = DateTime.Now;

        await db.SaveChangesAsync(cancellationToken);
    }
}
