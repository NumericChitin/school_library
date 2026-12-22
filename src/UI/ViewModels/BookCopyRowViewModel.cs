using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.UI.ViewModels;

public sealed record BookCopyRowViewModel(BookCopy Copy)
{
    public Guid Id => Copy.Id;
    public string InventoryNumber => Copy.InventoryNumber;
    public string StatusLabel => Copy.Status switch
    {
        BookCopyStatus.Available => "Наличен",
        BookCopyStatus.OnLoan => "Зает",
        BookCopyStatus.Damaged => "Повреден",
        BookCopyStatus.Lost => "Изгубен",
        _ => "Неизвестен"
    };
    public string? Notes => Copy.Notes;
}
