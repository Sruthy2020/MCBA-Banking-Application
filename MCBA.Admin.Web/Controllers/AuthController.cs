using Microsoft.AspNetCore.Mvc;

namespace MCBA.Admin.Web.Controllers;

//super simple admin auth (demo only, not for prod)...
public class AuthController : Controller
{
    [HttpGet]
    public IActionResult Login() => View(); //show the login form...

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(string username, string password)
    {
        //hard coded creds for by specification...
        if (username == "admin" && password == "admin")
        {
            HttpContext.Session.SetString("AdminLoggedIn", "true"); //flag session as logged in...
            return RedirectToAction("Index", "Home"); //go to dashboard...
        }

        ViewBag.Error = "Invalid credentials."; //show a friendly error...
        return View(); //re-render the form...
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear(); //wipe the session...
        return RedirectToAction("Login"); //back to login screen...
    }
}
