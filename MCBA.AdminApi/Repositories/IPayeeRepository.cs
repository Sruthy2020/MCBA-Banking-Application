using MCBA.Infrastructure.Entities;

namespace MCBA.AdminApi.Repositories;

//repo contract for managing payees in admin api...
public interface IPayeeRepository
{
    //get all payees, optional postcode filter...
    Task<List<Payee>> GetAllAsync(string? postcode);

    //fetch single by id...
    Task<Payee?> GetByIdAsync(int id);

    //update single entity...
    Task UpdateAsync(Payee payee);
}
