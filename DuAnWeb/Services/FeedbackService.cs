using DuAnWeb.Data;
using DuAnWeb.Models.Entities;
using DuAnWeb.Models.Enums;
using DuAnWeb.Models.ViewModels.Feedback;
using DuAnWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Services;

public class FeedbackService(ApplicationDbContext db) : IFeedbackService
{
    public async Task<FeedbackFormViewModel?> GetFormAsync(Guid token, CancellationToken cancellationToken = default)
    {
        var bill = await FindBillByTokenAsync(token, cancellationToken);

        if (bill == null || !IsFeedbackOpen(bill) || bill.CustomerFeedbacks.Any())
        {
            return null;
        }

        return new FeedbackFormViewModel
        {
            Token = token,
            BillId = bill.BillId,
            BillCode = bill.BillCode,
            TableName = bill.Session.Table.TableName,
            CustomerName = bill.Session.CustomerNameSnapshot,
            CustomerPhone = bill.Session.CustomerPhoneSnapshot
        };
    }

    public async Task<long> SubmitAsync(FeedbackFormViewModel model, CancellationToken cancellationToken = default)
    {
        var bill = await FindBillByTokenAsync(model.Token, cancellationToken);

        if (bill == null || !IsFeedbackOpen(bill))
        {
            throw new InvalidOperationException("Link feedback không hợp lệ hoặc đã hết hạn.");
        }

        if (bill.CustomerFeedbacks.Any())
        {
            throw new InvalidOperationException("Bill này đã gửi feedback.");
        }

        db.CustomerFeedbacks.Add(new CustomerFeedback
        {
            BillId = bill.BillId,
            SessionId = bill.SessionId,
            TableId = bill.Session.TableId,
            TableNameSnapshot = bill.Session.Table.TableName,
            CustomerName = string.IsNullOrWhiteSpace(model.CustomerName) ? bill.Session.CustomerNameSnapshot : model.CustomerName.Trim(),
            CustomerPhone = string.IsNullOrWhiteSpace(model.CustomerPhone) ? bill.Session.CustomerPhoneSnapshot : model.CustomerPhone.Trim(),
            Rating = model.Rating,
            Comment = model.Comment.Trim(),
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync(cancellationToken);
        return bill.SessionId;
    }

    private Task<Bill?> FindBillByTokenAsync(Guid token, CancellationToken cancellationToken)
    {
        return db.Bills
            .Include(x => x.Session)
                .ThenInclude(x => x.Table)
            .Include(x => x.CustomerFeedbacks)
            .SingleOrDefaultAsync(x => x.FeedbackToken == token, cancellationToken);
    }

    private static bool IsFeedbackOpen(Bill bill)
    {
        return bill.PaymentStatus == PaymentStatus.PAID &&
            bill.FeedbackToken.HasValue &&
            (!bill.FeedbackExpiresAt.HasValue || bill.FeedbackExpiresAt.Value >= DateTime.Now);
    }
}
