using DuAnWeb.Models.ViewModels.Feedback;

namespace DuAnWeb.Services.Interfaces;

public interface IFeedbackService
{
    Task<FeedbackFormViewModel?> GetFormAsync(Guid token, CancellationToken cancellationToken = default);

    Task<long> SubmitAsync(FeedbackFormViewModel model, CancellationToken cancellationToken = default);
}
