using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Domain.Models;

/// <summary>Describes a registered student or teacher.</summary>
public sealed class Reader
{
    public Guid Id { get; }
    public string FullName { get; }
    public ReaderType Type { get; }
    public string? ClassName { get; }
    public int? ClassNumber { get; }
    public string? Contact { get; }

    public Reader(
        Guid id,
        string fullName,
        ReaderType type,
        string? className,
        int? classNumber,
        string? contact)
    {
        Id = id;
        FullName = fullName;
        Type = type;
        ClassName = className;
        ClassNumber = classNumber;
        Contact = contact;
    }
}
