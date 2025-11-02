using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MCBA.Infrastructure.Models
{
    //dto with annotations matching Payee table constraints...
    public sealed class PayeeDto
    {
        [Required]
        public int PayeeID { get; set; } 

        [Required, StringLength(50)]
        public string Name { get; set; } = ""; 

        [Required, StringLength(50)]
        public string Address { get; set; } = ""; 

        [Required, StringLength(40)]
        public string City { get; set; } = "";

        [Required, RegularExpression("^(ACT|NSW|NT|QLD|SA|TAS|VIC|WA)$")] //2-3 letter AU states...
        public string State { get; set; } = "";

        //spec says "Postcode" (4 digits) — keep naming aligned or map with JsonPropertyName...
        [Required, RegularExpression(@"^\d{4}$")]
        [JsonPropertyName("Postcode")] 
        public string PostCode { get; set; } = ""; 

        //exact format: (0X) XXXX XXXX (14 chars inc spaces)...
        [Required, RegularExpression(@"^\(0\d\)\s\d{4}\s\d{4}$")]
        public string Phone { get; set; } = "";
    }
}
