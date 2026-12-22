using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Domain.Models;

/// <summary>Describes a registered student or teacher.</summary>
public sealed class Reader
{
    public Guid Id { get; }
    public string ReaderNumber { get; }
    public string FullName { get; }
    public ReaderType Type { get; }
    public string? ClassName { get; }
    public int? ClassNumber { get; }
    public string? Contact { get; }
    public ReaderStatus Status { get; }

    public Reader(
        Guid id,
        string readerNumber,
        string fullName,
        ReaderType type,
        string? className,
        int? classNumber,
        string? contact,
        ReaderStatus status = ReaderStatus.Active)
    {
        Id = id;
        ReaderNumber = readerNumber;
        FullName = fullName;
        Type = type;
        ClassName = className;
        ClassNumber = classNumber;
        Contact = contact;
        Status = status;
    }
}
