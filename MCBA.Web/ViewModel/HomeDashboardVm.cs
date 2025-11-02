namespace MCBA.Web.ViewModel
{
    //home/dashboard data: summary cards + meta...
    public sealed class HomeDashboardVm
    {
        public int CustomerID { get; set; }
        public List<AccountSummaryVm> Accounts { get; set; } = new();
        public decimal TotalBalance { get; set; }
        public DateTime? LastActivityUtc { get; set; }
    }
}