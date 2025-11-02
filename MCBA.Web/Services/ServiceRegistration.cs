using MCBA.Web.Interface;
using Microsoft.Extensions.DependencyInjection;

namespace MCBA.Web.Services;

//central place to wire up app/business services into di...
public static class ServiceRegistration
{
    //extension method so program.cs can just call services.AddBusinessServices()...
    public static IServiceCollection AddBusinessServices(this IServiceCollection services)
    {
        //auth/login-related stuff...
        services.AddScoped<ILoginService, LoginService>();

        //accounts + statements + transactions...
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IStatementService, StatementService>();
        services.AddScoped<ITransactionService, TransactionService>();

        //return the container so calls can be chained...
        return services;
    }
}
