using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.UI.ViewModels;

public sealed record LoanCopyOption(BookCopy Copy, string BookTitle)
{
    public Guid Id => Copy.Id;
    public string Label => $"{BookTitle} — {Copy.InventoryNumber} ({StatusLabel})";
    public string StatusLabel => Copy.Status switch
    {
        BookCopyStatus.Available => "Наличен",
        BookCopyStatus.OnLoan => "Зает",
        BookCopyStatus.Damaged => "Повреден",
        BookCopyStatus.Lost => "Изгубен",
        _ => "Неизвестен"
    };
}
