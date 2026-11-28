using Darana.Support.Middleware;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Auth;

public class RegisterController : Controller
{
    [HttpGet("/register", Name = "register"), RedirectIfAuthenticated]
    public IActionResult Choose()
    {
        return BladeView("auth.register-choose");
    }

    [HttpPost("/register", Name = "register.choose"), RedirectIfAuthenticated]
    public IActionResult ChooseStore([FromForm] ChooseTypeViewModel request)
    {
        ModelState.Clear();
        if (!TryValidateModel(request)) return FailedValidation();

        return RedirectRoute(request.Type == "provider" ? "register.provider" : "register.owner");
    }
}
