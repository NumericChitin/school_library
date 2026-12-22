using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.UI.ViewModels;

public sealed record LoanRowViewModel(
    Loan Loan,
    string BookTitle,
    string InventoryNumber,
    string ReaderName,
    string ReaderNumber,
    int DaysOverdue)
{
    public Guid Id => Loan.Id;
    public string LoanDate => Loan.LoanDate.ToString("dd.MM.yyyy");
    public string DueDate => Loan.DueDate.ToString("dd.MM.yyyy");
    public string ReturnDate => Loan.ReturnDate?.ToString("dd.MM.yyyy") ?? "—";
    public bool IsActive => Loan.Status == LoanStatus.Active;
    public bool IsOverdue => DaysOverdue > 0;
    public string StatusLabel => IsOverdue
        ? $"Просрочено ({DaysOverdue} дни)"
        : IsActive ? "Активно" : "Върнато";
}
