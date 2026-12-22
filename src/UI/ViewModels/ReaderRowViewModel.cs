using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.UI.ViewModels;

public sealed record ReaderRowViewModel(Reader Reader)
{
    public Guid Id => Reader.Id;
    public string ReaderNumber => Reader.ReaderNumber;
    public string FullName => Reader.FullName;
    public string TypeLabel => Reader.Type switch
    {
        ReaderType.Student => "Ученик",
        ReaderType.Teacher => "Учител",
        _ => "Неизвестна роля"
    };
    public string? ClassName => Reader.ClassName;
    public int? ClassNumber => Reader.ClassNumber;
    public string? Contact => Reader.Contact;
    public string StatusLabel => Reader.Status switch
    {
        ReaderStatus.Active => "Активен",
        ReaderStatus.Inactive => "Неактивен",
        _ => "Неизвестен статус"
    };
}
