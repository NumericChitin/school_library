namespace SchoolLibrary.UI.ViewModels;

public sealed record EnumOption<TEnum>(TEnum Value, string Label)
    where TEnum : struct, Enum;
