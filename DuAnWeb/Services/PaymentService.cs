using DuAnWeb.Data;
using DuAnWeb.Exceptions;
using DuAnWeb.Models.Entities;
using DuAnWeb.Models.Enums;
using DuAnWeb.Models.ViewModels.Cashier;
using DuAnWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Services;

public class PaymentService(ApplicationDbContext db) : IPaymentService
{
    public async Task<PaymentSuccessViewModel> ConfirmCashPaymentAsync(
        PaymentConfirmViewModel request,
        long cashierUserId,
        CancellationToken cancellationToken = default)
    {
        var session = await db.DiningSessions
            .Include(x => x.Table)
            .Include(x => x.Bill)
                .ThenInclude(x => x!.Payment)
            .Include(x => x.Orders)
                .ThenInclude(x => x.OrderItems)
            .SingleOrDefaultAsync(x => x.SessionId == request.SessionId && x.ClosedAt == null, cancellationToken);

        if (session == null)
        {
            throw new KeyNotFoundException("Không tìm thấy session đang phục vụ.");
        }

        var items = session.Orders
            .SelectMany(x => x.OrderItems)
            .Where(x => x.PrepStatus != PrepStatus.CANCELLED)
            .ToList();

        if (items.Count == 0)
        {
            throw new PaymentBlockedException("Bill chưa có món.");
        }

        if (items.Any(x => x.PrepStatus == PrepStatus.PREPARING))
        {
            throw new PaymentBlockedException("Còn món đang chuẩn bị, chưa thể thanh toán.");
        }

        if (session.Bill?.PaymentStatus == PaymentStatus.PAID || session.Bill?.Payment != null)
        {
            throw new PaymentBlockedException("Bill đã thanh toán, không thể thanh toán lại.");
        }

        var now = DateTime.Now;
        var money = BillingCalculator.Calculate(items.Sum(x => x.UnitPriceSnapshot * x.Quantity));
        var bill = session.Bill ?? new Bill
        {
            SessionId = session.SessionId,
            BillCode = CreateBillCode(session.SessionId, now),
            CreatedAt = now
        };

        bill.SubtotalAmount = money.SubtotalAmount;
        bill.DiscountAmount = 0;
        bill.FinalAmount = money.FinalAmount;
        bill.PaymentStatus = PaymentStatus.PAID;
        bill.PaidAt = now;
        bill.CashierUserId = cashierUserId;
        bill.FeedbackToken ??= Guid.NewGuid();
        bill.FeedbackExpiresAt = now.AddDays(7);
        bill.Note = string.IsNullOrWhiteSpace(request.Note) ? bill.Note : request.Note.Trim();
        bill.UpdatedAt = now;

        if (session.Bill == null)
        {
            db.Bills.Add(bill);
        }

        db.Payments.Add(new Payment
        {
            Bill = bill,
            PaymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "CASH" : request.PaymentMethod.Trim().ToUpperInvariant(),
            Amount = money.FinalAmount,
            ConfirmedByUserId = cashierUserId,
            ConfirmedAt = now,
            TransactionRef = string.IsNullOrWhiteSpace(request.TransactionRef) ? null : request.TransactionRef.Trim(),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            CreatedAt = now
        });

        session.ClosedAt = now;
        session.UpdatedAt = now;
        session.Table.Status = TableStatus.EMPTY;
        session.Table.UpdatedAt = now;

        await db.SaveChangesAsync(cancellationToken);

        return ToPaymentSuccess(bill, session.Table.TableName, now);
    }

    public async Task<PaymentSuccessViewModel?> GetPaymentSuccessAsync(long billId, CancellationToken cancellationToken = default)
    {
        var bill = await db.Bills
            .AsNoTracking()
            .Include(x => x.Session)
                .ThenInclude(x => x.Table)
            .SingleOrDefaultAsync(x => x.BillId == billId, cancellationToken);

        return bill == null
            ? null
            : ToPaymentSuccess(bill, bill.Session.Table.TableName, bill.PaidAt ?? bill.UpdatedAt ?? bill.CreatedAt);
    }

    private static PaymentSuccessViewModel ToPaymentSuccess(Bill bill, string tableName, DateTime paidAt)
    {
        return new PaymentSuccessViewModel
        {
            BillId = bill.BillId,
            BillCode = bill.BillCode,
            TableName = tableName,
            FinalAmount = bill.FinalAmount,
            PaidAt = paidAt,
            FeedbackToken = bill.FeedbackToken
        };
    }

    private static string CreateBillCode(long sessionId, DateTime now)
        => $"B{now:yyyyMMddHHmmss}-{sessionId}";
}
