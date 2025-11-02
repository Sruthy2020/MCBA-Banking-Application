using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace MCBA.Tests.TestHelpers
{
    public static class MvcControllerTestHelpers
    {
        //attach a fresh HttpContext + TempData...
        public static void AttachTempData(Controller controller)
        {
            var http = new DefaultHttpContext();
            controller.ControllerContext = new ControllerContext { HttpContext = http };
            controller.TempData = TempDataHelpers.CreateTempData(http);
        }

        //attach HttpContext + TempData + optional AdminLoggedIn flag...
        public static void AttachHttpAndTempData(Controller controller, bool loggedIn = false)
        {
            var http = new DefaultHttpContext();
            http.Session = new DummySession();

            if (loggedIn)
            {
                //admin session flag used by AdminAuthorize...
                http.Session.Set("AdminLoggedIn", System.Text.Encoding.UTF8.GetBytes("true"));
            }

            controller.ControllerContext = new ControllerContext { HttpContext = http };
            controller.TempData = TempDataHelpers.CreateTempData(http);
        }
    }
}
