using Microsoft.AspNetCore.Mvc;
using MCBA.Admin.Web.Filters;

namespace MCBA.Admin.Web.Controllers;

//basic home controller for admin dashboard...
[AdminAuthorize]
public class HomeController : Controller
{
    [HttpGet]
    public IActionResult Index() => View(); //just renders the view...
}
