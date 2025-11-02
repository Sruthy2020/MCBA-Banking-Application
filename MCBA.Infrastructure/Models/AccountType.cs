namespace MCBA.Infrastructure.Models;
using System.Text.Json.Serialization;

// enum uses int under the hood, we store ascii codes 'S' and 'C'..
// note: c# enum cannot use char as the underlying type, so we maps chars to ints..
[JsonConverter(typeof(AccountTypeJsonConverter))]
public enum AccountType : int
{
    Unknown = 0,
    Savings = 'S',
    Checking = 'C'
}
