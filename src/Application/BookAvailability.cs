namespace SchoolLibrary.Application;

public readonly record struct BookAvailability(int TotalCopies, int AvailableCopies)
{
    public string DisplayText => TotalCopies == 0
        ? "Няма екземпляри"
        : AvailableCopies == 0
            ? "Няма налични"
            : $"{AvailableCopies} / {TotalCopies} налични";
}
