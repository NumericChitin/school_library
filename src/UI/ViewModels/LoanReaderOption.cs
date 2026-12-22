using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.UI.ViewModels;

public sealed record LoanReaderOption(Reader Reader)
{
    public Guid Id => Reader.Id;
    public string Label => $"{Reader.FullName} — {Reader.ReaderNumber}";
}
