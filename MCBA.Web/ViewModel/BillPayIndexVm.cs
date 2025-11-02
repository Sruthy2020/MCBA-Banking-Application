using System;
using System.Collections.Generic;

namespace MCBA.Web.ViewModel
{
    //list page view model for scheduled bills...
    public sealed class BillPayIndexVm
    {
        public List<Row> Items { get; set; } = new();

        //each row is a single scheduled item...
        public sealed class Row
        {
            public int BillPayID { get; set; }
            public int AccountNumber { get; set; }
            public string PayeeName { get; set; } = "";
            public decimal Amount { get; set; }
            public DateTime ScheduleLocal { get; set; }
            public char Period { get; set; }  //O/M etc.
            public char Status { get; set; }  //P/S/F/B etc.
            public string? Error { get; set; } //last failure reason if any
        }
    }
}
