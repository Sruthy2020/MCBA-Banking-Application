using System;
using System.Linq;
using MCBA.Infrastructure.Entities;
using MCBA.Infrastructure.Models;

namespace MCBA.Infrastructure.Mapping;

//helpers to map between ef entities and dto models...
public static class DomainMapping
{
    //turn enum→db code (S/C)...
    private static string ToCode(AccountType t) => t == AccountType.Savings ? "S" : "C";

    //turn db code ->enum (throws if unknown so we catch bad data early)...
    private static AccountType ToEnum(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant() switch
    {
        "S" => AccountType.Savings,
        "C" => AccountType.Checking,
        _   => throw new ArgumentOutOfRangeException(nameof(code), $"Unknown account type code '{code}'.")
    };

    //account entity -> dto (includes mapped transactions if present)...
    public static AccountDto ToDto(this Account a) => new()
    {
        AccountNumber = a.AccountNumber,
        AccountType   = ToEnum(a.AccountType),
        Balance       = a.Balance,
        CustomerID    = a.CustomerID,
        Transactions  = a.Transactions?.Select(t => t.ToDto()).ToList() ?? new()
    };

    //transaction entity -> dto...
    public static TransactionDto ToDto(this Transaction t) => new()
    {
        TransactionID            = t.TransactionID,
        TransactionType          = t.TransactionType,
        AccountNumber            = t.AccountNumber,
        DestinationAccountNumber = t.DestinationAccountNumber,
        Amount                   = t.Amount,
        Comment                  = t.Comment,
        TransactionTimeUtc       = t.TransactionTimeUtc
    };

    //customer entity -> dto (note: entity.Postcode -> dto.PostCode)...
    public static CustomerDto ToDto(this Customer c) => new()
    {
        CustomerID = c.CustomerID,
        Name       = c.Name,
        TFN        = c.TFN,
        Address    = c.Address,
        City       = c.City,
        State      = c.State,
        PostCode   = c.Postcode,
        Mobile     = c.Mobile,
        Accounts   = c.Accounts?.Select(a => a.ToDto()).ToList() ?? new()
    };

    //payee entity -> dto (entity.Postcode -> dto.PostCode)...
    public static PayeeDto ToDto(this Payee p) => new()
    {
        PayeeID  = p.PayeeID,
        Name     = p.Name,
        Address  = p.Address,
        City     = p.City,
        State    = p.State,
        PostCode = p.Postcode,
        Phone    = p.Phone
    };

    //billpay entity -> dto...
    public static BillPayDto ToDto(this BillPay b) => new()
    {
        BillPayID = b.BillPayID,
        AccountNumber = b.AccountNumber,
        PayeeID = b.PayeeID,
        Amount = b.Amount,
        ScheduleTimeUtc = b.ScheduleTimeUtc,
        Period = b.Period,
        Status = b.Status,
        LastAttemptUtc = b.LastAttemptUtc,
        Error = b.Error
    };

    //account dto -> entity...
    public static Account ToEntity(this AccountDto d) => new()
    {
        AccountNumber = d.AccountNumber,
        AccountType   = ToCode(d.AccountType),
        Balance       = d.Balance,
        CustomerID    = d.CustomerID
    };

    //transaction dto -> entity...
    public static Transaction ToEntity(this TransactionDto d) => new()
    {
        TransactionID            = d.TransactionID,
        TransactionType          = d.TransactionType,
        AccountNumber            = d.AccountNumber,
        DestinationAccountNumber = d.DestinationAccountNumber,
        Amount                   = d.Amount,
        Comment                  = d.Comment,
        TransactionTimeUtc       = d.TransactionTimeUtc
    };

    //customer dto -> entity (null-safe strings, dto.PostCode -> entity.Postcode)...
    public static Customer ToEntity(this CustomerDto d) => new()
    {
        CustomerID = d.CustomerID,
        Name       = d.Name ?? string.Empty,
        TFN        = d.TFN,
        Address    = d.Address,
        City       = d.City,
        State      = d.State,
        Postcode   = d.PostCode,
        Mobile     = d.Mobile
    };

    //payee dto -> entity (null-safe strings, dto.PostCode -> entity.Postcode)...
    public static Payee ToEntity(this PayeeDto d) => new()
    {
        PayeeID  = d.PayeeID,
        Name     = d.Name ?? string.Empty,
        Address  = d.Address ?? string.Empty,
        City     = d.City ?? string.Empty,
        State    = d.State ?? string.Empty,
        Postcode = d.PostCode,
        Phone    = d.Phone ?? string.Empty
    };

    //billpay dto -> entity (status/error are typically set by processing pipeline)...
    public static BillPay ToEntity(this BillPayDto d) => new()
    {
        BillPayID       = d.BillPayID,
        AccountNumber   = d.AccountNumber,
        PayeeID         = d.PayeeID,
        Amount          = d.Amount,
        ScheduleTimeUtc = d.ScheduleTimeUtc,
        Period          = d.Period
    };
}
