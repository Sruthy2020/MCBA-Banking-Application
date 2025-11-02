using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace MCBA.Web.ViewModel
{
    //transfer form vm own→own or own→other...
    public class TransferVm
    {
        [Required(ErrorMessage = "Please choose a source account.")]
        public int? FromAccountNumber { get; set; }

        [Required(ErrorMessage = "Please choose a destination account.")]
        public int? ToAccountNumber { get; set; }

        [Display(Name = "Send to someone else")]
        public bool ToOther { get; set; }

        [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335",
            ErrorMessage = "Amount must be at least 0.01.")]
        public decimal Amount { get; set; }

        [StringLength(30)]
        public string? Comment { get; set; }

        //account dropdown options...
        public List<SelectListItem> Accounts { get; set; } = new();

        //preview balances for confirm screen...
        public decimal? FromCurrentBalance { get; set; }
        public decimal? FromProjectedBalance { get; set; }
        public decimal? ToCurrentBalance   { get; set; }
        public decimal? ToProjectedBalance { get; set; }
    }
}
