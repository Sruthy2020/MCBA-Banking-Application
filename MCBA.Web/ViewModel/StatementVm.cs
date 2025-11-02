using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCBA.Web.ViewModel;

//statement page vm: balances + paged transactions...
public class StatementVm
{
    public int AccountNumber { get; set; }
    public string AccountTypeName { get; set; } = "";
    public decimal CurrentBalance { get; set; }
    public decimal AvailableBalance { get; set; }

    //account selector...
    public List<SelectListItem> AccountOptions { get; set; } = new();

    //paging...
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 4;
    public int TotalPages { get; set; } = 1;

    //transactions for the current page...
    public List<TransactionRow> Transactions { get; set; } = new();

    //row for each transaction in the table...
    public class TransactionRow
    {
        public int TransactionID { get; set; }
        public char TransactionType { get; set; }

        //friendly type label...
        public string TransactionTypeName =>
            TransactionType == 'D' ? "Deposit" :
            TransactionType == 'W' ? "Withdraw" :
            TransactionType == 'T' ? "Transfer" :
            TransactionType == 'S' ? "Service" : "Other";

        public int AccountNumber { get; set; }
        public int? DestinationAccountNumber { get; set; }

        //positive/negative is precomputed in controller for display...
        public decimal Amount { get; set; }
        public string? Comment { get; set; }
        public DateTime TransactionTimeUtc { get; set; }
    }
}
