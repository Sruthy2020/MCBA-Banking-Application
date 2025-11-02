using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using MCBA.Tests.TestHelpers;
using MCBA.Web.Filters;
using Xunit;

public class AuthorizeCustomer_Allows
{
    [Fact]
    public void Allows_when_session_has_id()
    {
        //arrange...seed a CustomerID in session...
        var http = new DefaultHttpContext();
        http.Session = new DummySession();
        http.Session.SetInt32("CustomerID", 2100);

        //build a tiny action context to satisfy the filter...
        var ctx = new ActionExecutingContext(
            new Microsoft.AspNetCore.Mvc.ActionContext(
                http, new RouteData(), new ActionDescriptor(), new ModelStateDictionary()),
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            new object());

        var attr = new AuthorizeCustomerAttribute();

        //act...invoke filter...
        attr.OnActionExecuting(ctx);

        //assert...no redirect means allowed...
        Assert.Null(ctx.Result);
    }
}
