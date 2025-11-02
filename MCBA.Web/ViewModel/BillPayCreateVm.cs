using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCBA.Web.ViewModel
{
    //form model for scheduling a new bill pay...
    public sealed class BillPayCreateVm
    {
        [Required, Range(1, int.MaxValue, ErrorMessage = "Please choose an account.")]
        [Display(Name = "From account")]
        public int AccountNumber { get; set; }

        [Required, Display(Name="Payee")]
        public int PayeeID { get; set; }

        [Required, Range(0.01, double.MaxValue, ErrorMessage = "Amount must be positive.")]
        public decimal Amount { get; set; }

        //user picks local time controller converts to utc...
        [Required, Display(Name="When (local time)")]
        public DateTime ScheduleLocal { get; set; } = DateTime.Now.AddMinutes(5);

        //O=one-off, M=monthly (etc., as per your domain)...
        [Required, Display(Name="Frequency")]
        public char Period { get; set; } = 'O';

        //dropdowns...
        public List<SelectListItem> AccountOptions { get; set; } = new();
        public List<SelectListItem> PayeeOptions { get; set; } = new();
    }
}
