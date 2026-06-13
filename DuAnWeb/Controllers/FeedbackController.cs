using DuAnWeb.Models.ViewModels.Feedback;
using DuAnWeb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuAnWeb.Controllers;

[AllowAnonymous]
public class FeedbackController(IFeedbackService feedbackService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(Guid token, CancellationToken cancellationToken)
    {
        if (token == Guid.Empty)
        {
            return View("Unavailable");
        }

        var model = await feedbackService.GetFormAsync(token, cancellationToken);
        return model == null ? View("Unavailable") : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(FeedbackFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        try
        {
            await feedbackService.SubmitAsync(model, cancellationToken);
            return RedirectToAction(nameof(Thanks));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Index", model);
        }
    }

    [HttpGet]
    public IActionResult Thanks() => View();
}
