using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Http; 

namespace MCBA.Web.Filters
{
    //simple gate: make sure there’s a customer session before hitting the action...
    public class AuthorizeCustomerAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.Result != null)
                return;
                
            //if there’s no CustomerID in session, bounce to auth/login...
            if (context.HttpContext.Session.GetInt32("CustomerID") is null)
            {
                context.Result = new RedirectToActionResult("Login", "Auth", null);
                return; //break the pipeline
            }

            //otherwise carry on to the action as normal...
            base.OnActionExecuting(context);
        }
    }
}
