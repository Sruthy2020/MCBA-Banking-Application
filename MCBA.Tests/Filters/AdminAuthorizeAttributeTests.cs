using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Admin.Web.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding; //need modelstate for ActionContext...
using Microsoft.AspNetCore.Routing;
using Xunit;

public class AdminAuthorizeAttributeTests
{
    //helper builds a minimal ActionExecutingContext with our HttpContext...
    private static ActionExecutingContext MakeContext(HttpContext httpContext)
    {
        //actioncontext is the shell mvc passes around...
        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ControllerActionDescriptor(),
            new ModelStateDictionary()
        );

        //wrap in the action-executing context used by filters...
        return new ActionExecutingContext(
            actionContext,
            filters: new List<IFilterMetadata>(),
            actionArguments: new Dictionary<string, object?>(),
            controller: new object()
        );
    }

    [Fact]
    public void Redirects_to_login_when_not_logged_in()
    {
        //arrange...no AdminLoggedIn flag in session...
        var http = new DefaultHttpContext();
        http.Session = new MCBA.Tests.TestHelpers.DummySession();
        http.Session.Remove("AdminLoggedIn");

        var ctx = MakeContext(http);
        var attr = new AdminAuthorizeAttribute();

        //act...run filter...
        attr.OnActionExecuting(ctx);

        //assert...short-circuits to /Auth/Login...
        ctx.Result.Should().BeOfType<RedirectToActionResult>()
           .Which.ActionName.Should().Be("Login");
    }

    [Fact]
    public void Proceeds_when_logged_in()
    {
        //arrange...flag the admin session as logged in...
        var http = new DefaultHttpContext();
        var session = new MCBA.Tests.TestHelpers.DummySession();
        http.Session = session;
        session.Set("AdminLoggedIn", System.Text.Encoding.UTF8.GetBytes("true"));

        var ctx = MakeContext(http);
        var attr = new AdminAuthorizeAttribute();

        //act...run filter...
        attr.OnActionExecuting(ctx);

        //assert...no result means pipeline continues...
        ctx.Result.Should().BeNull();
    }
}
