using System.Threading.Tasks;
using MCBA.Infrastructure.Entities;
using MCBA.Infrastructure.Models;

namespace MCBA.Web.Interface;

// handles authentication using a login id and password..
public interface ILoginService
{
    // returns the customer on success, or null when credentials are invalid..
    Task<CustomerDto?> LoginAsync(string loginId, string password);

}
