using System.Net;
using System.Net.Http.Json;
using MCBA.Admin.Web.Filters;
using MCBA.Admin.Web.Models;
using MCBA.Infrastructure.Entities;
using Microsoft.AspNetCore.Mvc;

namespace MCBA.Admin.Web.Controllers;

//mvc controller for admin-side payee management, talks to admin api...
[AdminAuthorize] //require logged in admin session...
public class PayeesController : Controller
{
    private readonly HttpClient _api;
    public PayeesController(IHttpClientFactory factory) => _api = factory.CreateClient("AdminApi"); //shared named client...

    //list payees, optional postcode filter...
    public async Task<IActionResult> Index(string? postcode)
    {
        try
        {
            var url = string.IsNullOrWhiteSpace(postcode)
                ? "api/payees"
                : $"api/payees?postcode={Uri.EscapeDataString(postcode)}"; //encode qs...

            var list = await _api.GetFromJsonAsync<List<Payee>>(url) ?? new(); //null safety...
            ViewBag.Postcode = postcode; //keep filter in ui...
            return View(list); //render table...
        }
        catch (Exception ex)
        {
            TempData["Flash"] = $"Failed to load payees: {ex.Message}"; //friendly feedback...
            ViewBag.Postcode = postcode; //don't lose input...
            return View(new List<Payee>()); //fail soft with empty list...
        }
    }

    //render edit form for a single payee...
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var p = await _api.GetFromJsonAsync<Payee>($"api/payees/{id}"); //fetch single...
            if (p is null) return NotFound(); //404 view...

            var vm = new PayeeEditVm //map to vm with defaults...
            {
                PayeeID  = p.PayeeID,
                Name     = p.Name ?? "",
                Address  = p.Address,
                City     = p.City,
                State    = p.State,
                Postcode = p.Postcode ?? "",
                Phone    = p.Phone
            };

            return View(vm); //show form...
        }
        catch (Exception ex)
        {
            TempData["Flash"] = $"Failed to load payee: {ex.Message}"; //flash...
            return RedirectToAction(nameof(Index)); //back to list...
        }
    }

    //submit updates to api (with validation + problem+json handling)...
    [HttpPost]
    [ValidateAntiForgeryToken] //csrf protection...
    public async Task<IActionResult> Edit(PayeeEditVm vm)
    {
        if (!ModelState.IsValid) return View(vm); //redisplay errors...

        var dto = new PayeeUpdateDto //payload mirrors vm...
        {
            Name     = vm.Name,
            Address  = vm.Address,
            City     = vm.City,
            State    = vm.State,
            Postcode = vm.Postcode,
            Phone    = vm.Phone
        };

        HttpResponseMessage resp;
        try
        {
            resp = await _api.PutAsJsonAsync($"api/payees/{vm.PayeeID}", dto); //call api...
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Failed to reach API: {ex.Message}"); //top summary...
            return View(vm); //stay put...
        }

        if (resp.IsSuccessStatusCode)
        {
            TempData["Flash"] = "Payee updated."; //success toast...
            return RedirectToAction(nameof(Index)); //back to list...
        }

        //map problem+json into modelstate if provided...
        if (resp.StatusCode == HttpStatusCode.BadRequest &&
            resp.Content.Headers.ContentType?.MediaType?.Contains("json") == true)
        {
            var problem = await resp.Content.ReadFromJsonAsync<ValidationProblemDetails>(); //deserialize...
            if (problem?.Errors is not null)
            {
                foreach (var kv in problem.Errors)
                    foreach (var msg in kv.Value)
                        ModelState.AddModelError(kv.Key, msg); //field attach...
                return View(vm); //show field messages...
            }
        }

        //fallback message with status/body...
        var body = await resp.Content.ReadAsStringAsync(); //raw text...
        ModelState.AddModelError(string.Empty, $"API error ({(int)resp.StatusCode}): {body}"); //summary line...
        return View(vm); //re-render with error...
    }
}
