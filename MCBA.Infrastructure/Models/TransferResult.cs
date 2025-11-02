namespace MCBA.Infrastructure.Models;

using System.ComponentModel.DataAnnotations;

// result after a transfer, includes both sides
public class TransferResult
{
    [Required]
    public TransactionResult Source
    {
        get; set;
    } = default!;

    [Required]
    public TransactionResult Destination
    {
        get; set;
    } = default!;
}
