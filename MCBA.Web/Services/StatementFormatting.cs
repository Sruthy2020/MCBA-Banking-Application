using System.Text;
using System.Globalization;
using MCBA.Infrastructure.Models;

namespace MCBA.Web.Services;

// builds a neat, aligned table for statements in the console..
public static class StatementFormatting
{
    // fixed column widths so every row lines up nicely..
    private const int WId      = 7;    // transaction id..
    private const int WType    = 6;    // D/W/T/S..
    private const int WAcc     = 10;   // account number..
    private const int WDest    = 10;   // destination account number..
    private const int WAmt     = 12;   // amount with 2 decimals..
    private const int WWhen    = -25;   // dd/MM/yyyy hh:mm tt..
    private const int WComment = 30;   // free text..

    // builds the heading row using the same widths as the data rows..
    public static string BuildHeader()
    {
        // negative width means left aligned, positive means right aligned..
        return
            $"{ "TxnID",-WId} " +
            $"{ "Type",-WType} " +
            $"{ "Account",WAcc} " +
            $"{ "Dest",WDest} " +
            $"{ "Amount",WAmt} " +
            $"{ "When",-WWhen} " +
            $"{ "Comment",WComment}";
    }

    // builds a separator line that matches the total table width..
    public static string BuildSeparator()
    {
        // there are six single spaces between the seven columns
        var total = WId + WType + WAcc + WDest + WAmt + WWhen + WComment + 60;
        return new string('-', total);
    }

    // formats a single transaction row with correct alignment and date format..
    public static string FormatRow(StatementRow r)
    {
        // show local time for the user, not utc..
        var local = r.TransactionTimeUtc.ToLocalTime();

        // dd/MM/yyyy hh:mm tt per spec, culture invariant to keep it stable..
        var when = local.ToString("dd/MM/yyyy hh:mm tt", CultureInfo.InvariantCulture);

        // show blank when there is no destination..
        var dest = r.DestinationAccountNumber?.ToString() ?? string.Empty;

        // keep comment within the column and add an ellipsis when trimmed..
        var comment = Trunc(r.Comment, WComment);

        return
            $"{r.TransactionID,-WId} " +
            $"{r.TransactionType,-WType} " +
            $"{r.AccountNumber,WAcc} " +
            $"{dest,WDest} " +
            $"{r.Amount,WAmt:0.00} " +
            $"{when,-WWhen} " +
            $"{comment,WComment}";
    }

    // builds the full table string with header, separator and all rows..
    public static string BuildTable(IEnumerable<StatementRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(BuildHeader());
        sb.AppendLine(BuildSeparator());
        foreach (var r in rows)
            sb.AppendLine(FormatRow(r));
        return sb.ToString();
    }

    // safely trims a string to a max width and appends a single ellipsis character..
    private static string Trunc(string? s, int max)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        if (s.Length <= max) return s;

        // if there is at least one character of space, keep as much as possible then add..
        return (max >= 1) ? s[..(max - 1)] + "…" : string.Empty;
    }
}
