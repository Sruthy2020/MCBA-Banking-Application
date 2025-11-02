using MCBA.Infrastructure.Entities;

namespace MCBA.AdminApi.Repositories;

//repo contract for admin billpay operations...
public interface IBillPayRepository
{
    //get all, optionally filtered by blocked flag...
    Task<List<BillPay>> GetAllAsync(bool? blocked);

    //fetch by id...
    Task<BillPay?> GetByIdAsync(int id);

    //block/unblock by id...
    Task SetBlockedAsync(int id, bool blocked);

    //shortcuts...
    Task BlockAsync(int id);
    Task UnblockAsync(int id);
}
