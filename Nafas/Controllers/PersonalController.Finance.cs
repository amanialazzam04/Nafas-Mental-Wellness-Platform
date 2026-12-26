using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
namespace Nafas.Controllers;
public partial class PersonalController
{
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> SubscriptionData()
    {
        if(!TryGetAuthenticatedUserId(out var id)||!await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        await PersonalFinanceOperations.ExpireTrialAsync(_db,id);
        return Json(await SubscriptionDisplayOperations.ReadAsync(_db,id,"Personal"));
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> StartFreeTrial()
    {
        if(!TryGetAuthenticatedUserId(out var id)) return Challenge();
        return await PersonalFinanceOperations.StartTrialAsync(_db,id) ? Ok() : BadRequest();
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestSubscription(int planId)
    {
        if(!TryGetAuthenticatedUserId(out var id)) return Challenge();
        var payment = await PaymentPreparationOperations.PrepareAsync(_db,id,"Personal",planId);
        return payment is null ? BadRequest() : RedirectToAction("Details","Payments",new { id=payment.PaymentId });
    }
}
