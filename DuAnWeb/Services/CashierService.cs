using DuAnWeb.Data;
using DuAnWeb.Models.Enums;
using DuAnWeb.Models.ViewModels.Cashier;
using DuAnWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Services;

public class CashierService(ApplicationDbContext db) : ICashierService
{
    public async Task<CashierTablesPageViewModel> GetTablesAsync(CancellationToken cancellationToken = default)
    {
        var tables = await db.RestaurantTables
            .AsNoTracking()
            .Include(table => table.DiningSessions.Where(session => session.ClosedAt == null))
                .ThenInclude(session => session.Orders)
                    .ThenInclude(order => order.OrderItems)
            .Include(table => table.DiningSessions.Where(session => session.ClosedAt == null))
                .ThenInclude(session => session.Bill)
            .Where(table => table.IsActive)
            .OrderBy(table => table.TableCode)
            .ToListAsync(cancellationToken);

        return new CashierTablesPageViewModel
        {
            UpdatedAt = DateTime.Now,
            Tables = tables.Select(ToTableViewModel).ToList()
        };
    }

    public async Task<BillDetailViewModel?> GetBillBySessionAsync(long sessionId, CancellationToken cancellationToken = default)
    {
        var session = await GetOpenSessionQuery()
            .SingleOrDefaultAsync(x => x.SessionId == sessionId, cancellationToken);

        return session == null ? null : ToBillDetail(session);
    }

    public async Task<BillDetailViewModel?> GetBillByTableAsync(int tableId, CancellationToken cancellationToken = default)
    {
        var session = await GetOpenSessionQuery()
            .Where(x => x.TableId == tableId)
            .OrderByDescending(x => x.OpenedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return session == null ? null : ToBillDetail(session);
    }

    private IQueryable<Models.Entities.DiningSession> GetOpenSessionQuery()
    {
        return db.DiningSessions
            .AsNoTracking()
            .Include(session => session.Table)
            .Include(session => session.Bill)
                .ThenInclude(bill => bill!.Payment)
            .Include(session => session.Orders)
                .ThenInclude(order => order.OrderItems)
            .Where(session => session.ClosedAt == null);
    }

    private static CashierTableViewModel ToTableViewModel(Models.Entities.RestaurantTable table)
    {
        var session = table.DiningSessions
            .Where(x => x.ClosedAt == null)
            .OrderByDescending(x => x.OpenedAt)
            .FirstOrDefault();

        if (session == null)
        {
            return new CashierTableViewModel
            {
                TableId = table.TableId,
                TableCode = table.TableCode,
                TableName = table.TableName,
                Status = table.Status.ToString()
            };
        }

        var lines = session.Orders.SelectMany(x => x.OrderItems).Where(x => x.PrepStatus != PrepStatus.CANCELLED).ToList();
        var subtotal = lines.Sum(x => x.UnitPriceSnapshot * x.Quantity);
        var money = BillingCalculator.Calculate(subtotal);

        return new CashierTableViewModel
        {
            TableId = table.TableId,
            TableCode = table.TableCode,
            TableName = table.TableName,
            Status = table.Status.ToString(),
            SessionId = session.SessionId,
            SessionCode = session.SessionCode,
            OpenedAt = session.OpenedAt,
            RequestedAt = session.Bill?.RequestedAt,
            PaymentStatus = session.Bill?.PaymentStatus.ToString() ?? "UNPAID",
            OrderCount = session.Orders.Count,
            PreparingItemCount = lines.Count(x => x.PrepStatus == PrepStatus.PREPARING),
            DoneItemCount = lines.Count(x => x.PrepStatus == PrepStatus.DONE),
            TotalAmount = money.FinalAmount
        };
    }

    internal static BillDetailViewModel ToBillDetail(Models.Entities.DiningSession session)
    {
        var lines = session.Orders
            .OrderBy(x => x.OrderedAt)
            .SelectMany(order => order.OrderItems
                .Where(item => item.PrepStatus != PrepStatus.CANCELLED)
                .OrderBy(item => item.CreatedAt)
                .Select(item => new BillLineViewModel
                {
                    OrderId = order.OrderId,
                    OrderNo = order.OrderNo,
                    OrderItemId = item.OrderItemId,
                    ItemName = item.ItemNameSnapshot,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPriceSnapshot,
                    PrepStatus = item.PrepStatus.ToString()
                }))
            .ToList();

        var money = BillingCalculator.Calculate(lines.Sum(x => x.LineTotal));
        var preparingCount = lines.Count(x => string.Equals(x.PrepStatus, "PREPARING", StringComparison.OrdinalIgnoreCase));
        var isPaid = session.Bill?.PaymentStatus == PaymentStatus.PAID || session.Bill?.Payment != null;
        var canPay = lines.Count > 0 && preparingCount == 0 && !isPaid;

        return new BillDetailViewModel
        {
            SessionId = session.SessionId,
            SessionCode = session.SessionCode,
            TableId = session.TableId,
            TableName = session.Table.TableName,
            BillId = session.Bill?.BillId,
            BillCode = session.Bill?.BillCode ?? $"SESSION-{session.SessionId}",
            PaymentStatus = session.Bill?.PaymentStatus.ToString() ?? "UNPAID",
            RequestedAt = session.Bill?.RequestedAt,
            PaidAt = session.Bill?.PaidAt,
            SubtotalAmount = session.Bill?.SubtotalAmount ?? money.SubtotalAmount,
            ServiceFeeAmount = money.ServiceFeeAmount,
            TaxAmount = money.TaxAmount,
            FinalAmount = session.Bill?.FinalAmount ?? money.FinalAmount,
            CanPay = canPay,
            BlockReason = GetBlockReason(lines.Count, preparingCount, isPaid),
            FeedbackToken = session.Bill?.FeedbackToken,
            Lines = lines
        };
    }

    private static string? GetBlockReason(int lineCount, int preparingCount, bool isPaid)
    {
        if (lineCount == 0)
        {
            return "Bill chưa có món.";
        }

        if (preparingCount > 0)
        {
            return "Còn món đang chuẩn bị, chưa thể thanh toán.";
        }

        return isPaid ? "Bill đã thanh toán." : null;
    }

    public async Task ForceCloseSessionAsync(long sessionId, CancellationToken cancellationToken = default)
    {
        var session = await db.DiningSessions
            .Include(x => x.Table)
            .Include(x => x.Bill)
            .SingleOrDefaultAsync(x => x.SessionId == sessionId && x.ClosedAt == null, cancellationToken);

        if (session == null)
        {
            throw new KeyNotFoundException("Không tìm thấy phiên đang hoạt động của bàn.");
        }

        var now = DateTime.Now;
        session.ClosedAt = now;
        session.UpdatedAt = now;

        session.Table.Status = TableStatus.EMPTY;
        session.Table.UpdatedAt = now;

        if (session.Bill != null && session.Bill.PaymentStatus != PaymentStatus.PAID)
        {
            session.Bill.PaymentStatus = PaymentStatus.CANCELLED;
            session.Bill.UpdatedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
