using System.ComponentModel.DataAnnotations;

namespace InventoryMvcApp.Models;

public class Borrower
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string IdNumber { get; set; } = string.Empty;

    public ICollection<BorrowRecord> BorrowRecords { get; set; } = new List<BorrowRecord>();
}
