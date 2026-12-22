using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Data;
using SchoolLibrary.Application;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.UI.ViewModels;

public sealed class ReadersViewModel : ObservableObject
{
    private readonly LibraryService _libraryService;
    private readonly RelayCommand _editReaderCommand;
    private ReaderRowViewModel? _selectedReader;
    private string _readerSearch = string.Empty;
    private string _readerNumber = string.Empty;
    private string _fullName = string.Empty;
    private ReaderType _selectedReaderType = ReaderType.Student;
    private string _className = string.Empty;
    private string _classNumber = string.Empty;
    private string _contact = string.Empty;
    private ReaderStatus _selectedReaderStatus = ReaderStatus.Active;
    private string _readerMessage = string.Empty;
    private bool _isReaderMessageError;
    private bool _isEditingReader;
    private Guid? _editingReaderId;

    public ReadersViewModel(LibraryService libraryService)
    {
        _libraryService = libraryService;
        ReadersView = CollectionViewSource.GetDefaultView(Readers);
        ReadersView.Filter = FilterReader;
        _editReaderCommand = new RelayCommand(BeginEditReader, () => SelectedReader is not null);
        NewReaderCommand = new RelayCommand(BeginAddReader);
        EditReaderCommand = _editReaderCommand;
        SaveReaderCommand = new RelayCommand(SaveReader);
        CancelReaderCommand = new RelayCommand(BeginAddReader);
        RefreshReaders();
    }

    public ObservableCollection<ReaderRowViewModel> Readers { get; } = [];
    public ICollectionView ReadersView { get; }
    public Action? DataChanged { get; set; }
    public ICommand NewReaderCommand { get; }
    public ICommand EditReaderCommand { get; }
    public ICommand SaveReaderCommand { get; }
    public ICommand CancelReaderCommand { get; }

    public IReadOnlyList<EnumOption<ReaderType>> ReaderTypes { get; } =
    [
        new(ReaderType.Student, "Ученик"),
        new(ReaderType.Teacher, "Учител")
    ];

    public IReadOnlyList<EnumOption<ReaderStatus>> ReaderStatuses { get; } =
    [
        new(ReaderStatus.Active, "Активен"),
        new(ReaderStatus.Inactive, "Неактивен")
    ];

    public ReaderRowViewModel? SelectedReader
    {
        get => _selectedReader;
        set
        {
            if (SetProperty(ref _selectedReader, value))
            {
                _editReaderCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string ReaderSearch
    {
        get => _readerSearch;
        set
        {
            if (SetProperty(ref _readerSearch, value))
            {
                ReadersView.Refresh();
            }
        }
    }

    public string ReaderNumber
    {
        get => _readerNumber;
        set => SetProperty(ref _readerNumber, value);
    }

    public string FullName
    {
        get => _fullName;
        set => SetProperty(ref _fullName, value);
    }

    public ReaderType SelectedReaderType
    {
        get => _selectedReaderType;
        set => SetProperty(ref _selectedReaderType, value);
    }

    public string ClassName
    {
        get => _className;
        set => SetProperty(ref _className, value);
    }

    public string ClassNumber
    {
        get => _classNumber;
        set => SetProperty(ref _classNumber, value);
    }

    public string Contact
    {
        get => _contact;
        set => SetProperty(ref _contact, value);
    }

    public ReaderStatus SelectedReaderStatus
    {
        get => _selectedReaderStatus;
        set => SetProperty(ref _selectedReaderStatus, value);
    }

    public string ReaderMessage
    {
        get => _readerMessage;
        private set => SetProperty(ref _readerMessage, value);
    }

    public bool IsReaderMessageError
    {
        get => _isReaderMessageError;
        private set => SetProperty(ref _isReaderMessageError, value);
    }

    public bool IsEditingReader
    {
        get => _isEditingReader;
        private set
        {
            if (SetProperty(ref _isEditingReader, value))
            {
                OnPropertyChanged(nameof(ReaderFormTitle));
                OnPropertyChanged(nameof(ReaderSaveLabel));
            }
        }
    }

    public string ReaderFormTitle => IsEditingReader ? "Редактиране на читател" : "Нов читател";
    public string ReaderSaveLabel => IsEditingReader ? "Запази промените" : "Добави читател";

    private bool FilterReader(object item)
    {
        if (item is not ReaderRowViewModel row)
        {
            return false;
        }

        var reader = row.Reader;
        var term = ReaderSearch.Trim();
        return term.Length == 0 ||
               reader.ReaderNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
               reader.FullName.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
               (reader.ClassName?.Contains(term, StringComparison.CurrentCultureIgnoreCase) ?? false);
    }

    private void RefreshReaders(Guid? preferredId = null)
    {
        var selectedId = preferredId ?? SelectedReader?.Id;
        Readers.Clear();
        foreach (var reader in _libraryService.GetAllReaders())
        {
            Readers.Add(new ReaderRowViewModel(reader));
        }

        SelectedReader = Readers.FirstOrDefault(reader => reader.Id == selectedId) ?? Readers.FirstOrDefault();
        ReadersView.Refresh();
    }

    public void RefreshData() => RefreshReaders();

    private void BeginAddReader()
    {
        IsEditingReader = false;
        _editingReaderId = null;
        ReaderNumber = string.Empty;
        FullName = string.Empty;
        SelectedReaderType = ReaderType.Student;
        ClassName = string.Empty;
        ClassNumber = string.Empty;
        Contact = string.Empty;
        SelectedReaderStatus = ReaderStatus.Active;
        ReaderMessage = string.Empty;
        IsReaderMessageError = false;
    }

    private void BeginEditReader()
    {
        if (SelectedReader is null)
        {
            return;
        }

        _editingReaderId = SelectedReader.Id;
        IsEditingReader = true;
        ReaderNumber = SelectedReader.Reader.ReaderNumber;
        FullName = SelectedReader.Reader.FullName;
        SelectedReaderType = SelectedReader.Reader.Type;
        ClassName = SelectedReader.Reader.ClassName ?? string.Empty;
        ClassNumber = SelectedReader.Reader.ClassNumber?.ToString() ?? string.Empty;
        Contact = SelectedReader.Reader.Contact ?? string.Empty;
        SelectedReaderStatus = SelectedReader.Reader.Status;
        ReaderMessage = string.Empty;
        IsReaderMessageError = false;
    }

    private void SaveReader()
    {
        int? classNumber = null;
        if (!string.IsNullOrWhiteSpace(ClassNumber))
        {
            if (!int.TryParse(ClassNumber, out var parsedClassNumber))
            {
                ShowReaderMessage("Номерът в класа трябва да е цяло число.", isError: true);
                return;
            }

            classNumber = parsedClassNumber;
        }

        var reader = new Reader(
            _editingReaderId ?? Guid.NewGuid(),
            ReaderNumber,
            FullName,
            SelectedReaderType,
            ClassName,
            classNumber,
            Contact,
            SelectedReaderStatus);
        var result = IsEditingReader
            ? _libraryService.UpdateReader(reader)
            : _libraryService.AddReader(reader);

        if (!result.IsSuccess || result.Value is null)
        {
            ShowReaderMessage(result.ErrorMessage ?? "Читателят не беше запазен.", isError: true);
            return;
        }

        var savedReader = result.Value;
        var successMessage = IsEditingReader
            ? "Читателят е редактиран успешно."
            : "Читателят е добавен успешно.";
        BeginAddReader();
        RefreshReaders(savedReader.Id);
        DataChanged?.Invoke();
        ShowReaderMessage(successMessage);
    }

    private void ShowReaderMessage(string message, bool isError = false)
    {
        ReaderMessage = message;
        IsReaderMessageError = isError;
    }
}
