using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using MCBA.Web.Filters;
using Xunit;

public class AuthorizeCustomerAttributeTests
{
    //tiny in-memory session so HttpContext.Session behaves in tests...
    private sealed class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new();
        public bool IsAvailable => true;
        public string Id { get; } = "test-session";
        public IEnumerable<string> Keys => _store.Keys;
        public void Clear() => _store.Clear();
        public void Remove(string key) => _store.Remove(key);
        public void Set(string key, byte[] value) => _store[key] = value;
        public bool TryGetValue(string key, out byte[] value) => _store.TryGetValue(key, out value!);
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    //plugs our session impl into HttpContext.Features...
    private sealed class TestSessionFeature : ISessionFeature
    {
        public ISession Session { get; set; } = new TestSession();
    }

    //builds a filter context with optional CustomerID...
    private static ActionExecutingContext BuildContextWithSession(int? customerId)
    {
        var http = new DefaultHttpContext();
        http.Features.Set<ISessionFeature>(new TestSessionFeature()); //enable Session...

        if (customerId.HasValue)
        {
            //mimic SetInt32 under the hood...
            http.Session.Set("CustomerID", System.BitConverter.GetBytes(customerId.Value));
        }

        var actionContext = new ActionContext(
            http,
            new RouteData(),
            new ActionDescriptor(),
            new ModelStateDictionary());

        return new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            controller: new object());
    }

    [Fact]
    public void Redirects_when_no_session_customerid()
    {
        //arrange...no customer id present...
        var ctx = BuildContextWithSession(customerId: null);
        var attr = new AuthorizeCustomerAttribute();

        //act...run filter...
        attr.OnActionExecuting(ctx);

        //assert...bounces to Auth/Login...
        Assert.IsType<RedirectToActionResult>(ctx.Result);
        var r = (RedirectToActionResult)ctx.Result!;
        Assert.Equal("Login", r.ActionName);
        Assert.Equal("Auth", r.ControllerName);
    }

    [Fact]
    public void Allows_when_session_has_id()
    {
        //arrange...customer is logged in...
        var ctx = BuildContextWithSession(customerId: 2100);
        var attr = new AuthorizeCustomerAttribute();

        //act...run filter...
        attr.OnActionExecuting(ctx);

        //assert...no short-circuit...
        Assert.Null(ctx.Result);
    }

    [Fact]
    public void Does_not_override_existing_result()
    {
        //arrange...simulate earlier filter already set a result...
        var ctx = BuildContextWithSession(customerId: null);
        ctx.Result = new ContentResult { Content = "Already decided." };
        var attr = new AuthorizeCustomerAttribute();

        //act...run filter...
        attr.OnActionExecuting(ctx);

        //assert...respected the existing result...
        var content = Assert.IsType<ContentResult>(ctx.Result);
        Assert.Equal("Already decided.", content.Content);
    }
}
