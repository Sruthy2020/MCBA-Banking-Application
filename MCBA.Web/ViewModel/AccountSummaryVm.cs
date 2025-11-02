namespace MCBA.Web.ViewModel
{
    //tiny summary row for dashboards/lists...
    public sealed class AccountSummaryVm
    {
        public int AccountNumber { get; set; }

        //raw type code as stored (e.g., "S" or "C")...
        public string AccountType { get; set; } = "";

        //friendly label for ui...
        public string AccountTypeName =>
            AccountType == "S" ? "Savings" :
            AccountType == "C" ? "Checking" : AccountType;

        public decimal Balance { get; set; }
    }
}