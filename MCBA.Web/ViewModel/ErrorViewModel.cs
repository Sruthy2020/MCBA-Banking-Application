namespace MCBA.Web.ViewModel
{
    //simple error vm for the shared error page...
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
