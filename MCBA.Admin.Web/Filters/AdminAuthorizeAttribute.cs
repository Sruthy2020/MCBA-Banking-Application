using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MCBA.Admin.Web.Filters;

public sealed class AdminAuthorizeAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var isLoggedIn = context.HttpContext.Session.GetString("AdminLoggedIn") == "true";
        if (!isLoggedIn)
        {
            context.Result = new RedirectToActionResult("Login", "Auth", null);
        }
    }
}
