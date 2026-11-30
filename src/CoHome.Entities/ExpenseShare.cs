using CoHome.Entities.Common;

namespace CoHome.Entities;

/// <summary>
/// Bir sakinin bir giderdeki payı. Expenses ile Users arasındaki çoka-çok ilişkinin ara tablosudur.
/// </summary>
public class ExpenseShare : BaseEntity
{
    public int ExpenseId { get; set; }
    public Expense? Expense { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public decimal ShareAmount { get; set; }
}
