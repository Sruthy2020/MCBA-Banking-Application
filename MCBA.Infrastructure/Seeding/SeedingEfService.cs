using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MCBA.Infrastructure.Entities;
using MCBA.Infrastructure.Models;

namespace MCBA.Infrastructure.Seeding;

//ef-backed seeding helper: pulls customers from the remote api and inserts payees...
public class SeedingEfService
{
    private readonly MCBADbContext _db;
    private readonly IHttpClientFactory _http;
    private readonly ILogger<SeedingEfService> _logger;

    //public demo api used for subject data...
    private const string CustomerApiUrl =
        "https://coreteaching01.csit.rmit.edu.au/~e103884/wdt/services/customers/";

    public SeedingEfService(MCBADbContext db, IHttpClientFactory http, ILogger<SeedingEfService> logger)
    {
        _db = db;
        _http = http;
        _logger = logger;
    }

    //entry point: seed customers/logins/accounts/transactions and some payees...
    public async Task SeedIfEmptyAsync()
    {
        await EnsureCustomersAsync();
        await EnsurePayeesAsync();
    }

    //only seed customers if table is empty...
    private async Task EnsureCustomersAsync()
    {
        if (await _db.Customers.AnyAsync())
            return;

        //http client + json options to handle custom types...
        var client = _http.CreateClient();
        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        jsonOptions.Converters.Add(new AccountTypeConverter());
        jsonOptions.Converters.Add(new AusDateTimeConverter());

        //pull the payload (list of customers with nested accounts/txns)...
        var payload = await client.GetFromJsonAsync<List<CustomerDto>>(CustomerApiUrl, jsonOptions);
        if (payload is null || payload.Count == 0) return;

        foreach (var c in payload)
        {
            //insert customer row...
            var ec = new Customer
            {
                CustomerID = c.CustomerID,
                Name       = c.Name ?? "",
                Address    = c.Address,
                City       = c.City,
                Postcode   = c.PostCode
            };
            _db.Customers.Add(ec);

            //insert login if provided (hash is already in payload)...
            if (c.Login is not null)
            {
                _db.Logins.Add(new Login
                {
                    LoginID      = c.Login.LoginID,
                    CustomerID   = c.CustomerID,
                    PasswordHash = c.Login.PasswordHash
                });
            }

            //insert accounts + rebuild balance from transactions...
            foreach (var a in c.Accounts ?? new())
            {
                var typeCode = a.AccountType == AccountType.Savings ? "S" : "C";

                var ea = new Account
                {
                    AccountNumber = a.AccountNumber,
                    AccountType   = typeCode,
                    CustomerID    = c.CustomerID,
                    Balance       = 0m //we’ll compute below...
                };
                _db.Accounts.Add(ea);

                //sum deposits from the seed payload; store each as a txn...
                decimal running = 0m;
                foreach (var t in a.Transactions ?? new())
                {
                    var whenUtc = ToUtc(t.TransactionTimeUtc);

                    _db.Transactions.Add(new Transaction
                    {
                        TransactionType            = 'D', //we seed as deposits only...
                        AccountNumber              = a.AccountNumber,
                        DestinationAccountNumber   = null,
                        Amount                     = t.Amount,
                        Comment                    = Truncate(t.Comment, 30),
                        TransactionTimeUtc         = whenUtc
                    });

                    running += t.Amount;
                }

                //set the computed balance...
                ea.Balance = running;
            }
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("Seeded customers, logins, accounts, and transactions.");
    }

    //create a small set of default payees if none exist...
    private async Task EnsurePayeesAsync()
    {
        if (await _db.Payees.AnyAsync())
        {
            _logger.LogInformation("Payees already exist; skipping payee seed.");
            return;
        }

        var payees = new[]
        {
            new Payee {
                Name="Melbourne Water",
                Address ="100 Flinders St",
                City="MELBOURNE",
                State="VIC",
                Postcode="3000",
                Phone="(03) 9123 4567"
            },
            new Payee {
                Name="AGL Energy",
                Address="699 Bourke St",
                City="SYDNEY",
                State="NSW",
                Postcode="2000",
                Phone="(02) 8123 4567"
            },
            new Payee {
                Name="Telstra",
                Address="242 Exhibition St",
                City="BRISBANE",
                State="QLD",
                Postcode="4000",
                Phone="(07) 3123 4567"
            }
        };

        _db.Payees.AddRange(payees);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Seeded {Count} payees.", payees.Length);
    }

    //normalize a bunch of potential date formats into utc...
    private static DateTime ToUtc(object value)
    {
        if (value is DateTime dt)
            return dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc);

        if (value is string s)
        {
            var formats = new[]
            {
                "d/M/yyyy h:mm:ss tt", "dd/MM/yyyy hh:mm:ss tt",
                "d/M/yyyy h:mm tt",    "dd/MM/yyyy hh:mm tt",
                "yyyy-MM-ddTHH:mm:ssZ"
            };

            if (DateTime.TryParseExact(
                s, formats,
                System.Globalization.CultureInfo.GetCultureInfo("en-AU"),
                System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                out var parsed))
            {
                return parsed; //already utc due to styles above...
            }

            if (DateTime.TryParse(s, out parsed))
                return DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
        }

        //fallback: now in utc if we can’t parse...
        return DateTime.UtcNow;
    }

    //shorten long comments safely...
    private static string? Truncate(string? s, int max)
        => string.IsNullOrEmpty(s) ? s : (s.Length <= max ? s : s[..max]);
}
