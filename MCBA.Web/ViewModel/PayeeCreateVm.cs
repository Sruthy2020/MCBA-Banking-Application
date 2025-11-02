using System.ComponentModel.DataAnnotations;

namespace MCBA.Web.ViewModel
{
    //payee creation form with aussie field formats...
    public sealed class PayeeCreateVm
    {
        [Required, StringLength(50)]
        public string Name { get; set; } = "";

        [Required, StringLength(50)]
        public string Address { get; set; } = "";

        [Required, StringLength(40)]
        public string City { get; set; } = "";

        [Required, RegularExpression("ACT|NSW|NT|QLD|SA|TAS|VIC|WA",
            ErrorMessage = "Use an Australian state code (e.g. VIC).")]
        public string State { get; set; } = "";

        [Required, RegularExpression(@"^\d{4}$",
            ErrorMessage = "Postcode must be 4 digits.")]
        public string Postcode { get; set; } = "";

        //matches format like: (03) 1234 5678...
        [Required, StringLength(14)]
        [RegularExpression(@"^\(0\d\) \d{4} \d{4}$", ErrorMessage = "Phone must be in the format (0X) XXXX XXXX.")]
        public string Phone { get; set; } = "";

        //optional return link so the controller can bounce back...
        public string? ReturnUrl { get; set; }
    }
}