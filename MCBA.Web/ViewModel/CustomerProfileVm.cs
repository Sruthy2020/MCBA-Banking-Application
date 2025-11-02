namespace MCBA.Web.ViewModel;

//readonly profile view model (what the page displays)...
public class CustomerProfileVm
{
    public int CustomerID { get; set; }
    public string Name { get; set; } = "";

    public string? TFN { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Postcode { get; set; }
    public string? Mobile { get; set; }

    public List<AccountRow> Accounts { get; set; } = new();

    //nested row type for each account on the profile...
    public class AccountRow
    {
        public int AccountNumber { get; set; }
        public string AccountType { get; set; } = "";
        public decimal Balance { get; set; }

        //friendly name for ui...
        public string AccountTypeName =>
            AccountType == "S" ? "Savings" : AccountType == "C" ? "Checking" : AccountType;
    }
}