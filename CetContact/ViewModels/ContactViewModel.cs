using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net.Mail;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CetContact.Data;
using CetContact.Models;

namespace CetContact.ViewModels;

public partial class ContactViewModel : ObservableObject
{
    private readonly CetContactDatabase _database;
    private List<PhoneContact> allContacts = new();

    public ObservableCollection<PhoneContact> Contacts { get; } = new();

    public ObservableCollection<PhoneInput> PhoneNumbers { get; } = new();

    [ObservableProperty]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EmailWarning))]
    public partial string Email { get; set; } = "";

    public string EmailWarning => IsEmailValid(Email)
        ? ""
        : "Enter an email address such as user@domain.com.";

    [ObservableProperty]
    public partial string SearchText { get; set; } = "";

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveButtonText), nameof(EditorTitle), nameof(IsEditingContact))]
    public partial PhoneContact? SelectedContact { get; set; }

    public bool IsEditingContact => SelectedContact != null;

    public string EditorTitle => IsEditingContact ? "Edit contact" : "New contact";

    public string SaveButtonText => IsEditingContact ? "Save changes" : "Add contact";

    public ContactViewModel(CetContactDatabase database)
    {
        _database = database;

        try
        {
            PhoneNumbers.Add(new PhoneInput());
            LoadContacts();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Contacts could not be loaded.";
            Debug.WriteLine(ex.Message);
        }
    }

    private void LoadContacts()
    {
        allContacts = _database.GetAll();
        FilterContacts();
    }

    partial void OnSearchTextChanged(string value)
    {
        try
        {
            ErrorMessage = "";
            SelectedContact = null;
            FilterContacts();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Search failed.";
            Debug.WriteLine(ex.Message);
        }
    }

    private void FilterContacts()
    {
        string search = (SearchText ?? "").Trim();

        var results = allContacts.Where(contact =>
            string.IsNullOrEmpty(search) ||

            (contact.Name?.Contains(
                search, StringComparison.CurrentCultureIgnoreCase) == true) ||

            (contact.Email?.Contains(
                search, StringComparison.OrdinalIgnoreCase) == true) ||

            contact.PhoneNumbers.Any(number =>
                number.Contains(search))
        ).ToList();

        Contacts.Clear();

        foreach (var contact in results)
        {
            Contacts.Add(contact);
        }
    }

    partial void OnSelectedContactChanged(PhoneContact? value)
    {
        try
        {
            FillForm(value);
            if (value != null)
            {
                ErrorMessage = "";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = "Contact could not be selected.";
            Debug.WriteLine(ex.Message);
        }
    }

    private void FillForm(PhoneContact? contact)
    {
        Name = contact?.Name ?? "";
        Email = contact?.Email ?? "";

        PhoneNumbers.Clear();

        if (contact != null)
        {
            foreach (var number in contact.PhoneNumbers)
            {
                PhoneNumbers.Add(new PhoneInput
                {
                    Number = number
                });
            }
        }

        if (PhoneNumbers.Count == 0)
        {
            PhoneNumbers.Add(new PhoneInput());
        }
    }

    [RelayCommand]
    private void AddPhone()
    {
        try
        {
            PhoneNumbers.Add(new PhoneInput());
            ErrorMessage = "";
        }
        catch (Exception ex)
        {
            ErrorMessage = "Phone field could not be added.";
            Debug.WriteLine(ex.Message);
        }
    }

    [RelayCommand]
    private void RemovePhone(PhoneInput? phone)
    {
        try
        {
            if (PhoneNumbers.Count <= 1)
            {
                ErrorMessage = "At least one phone field is required.";
                return;
            }

            if (phone != null)
                PhoneNumbers.Remove(phone);

            ErrorMessage = "";
        }
        catch (Exception ex)
        {
            ErrorMessage = "Phone field could not be removed.";
            Debug.WriteLine(ex.Message);
        }
    }

    private bool IsPhoneValid(string phone)
    {
        return !string.IsNullOrWhiteSpace(phone) &&
               phone.All(char.IsAsciiDigit);
    }

    private bool IsEmailValid(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return true;

        return MailAddress.TryCreate(email, out var address) &&
               address.Address == email &&
               address.Host.Contains('.') &&
               !email.Any(char.IsWhiteSpace);
    }

    private async Task ShowWarning(string message)
    {
        ErrorMessage = message;

        try
        {
            var page = Shell.Current?.CurrentPage ??
                       Application.Current?.Windows.FirstOrDefault()?.Page;

            if (page != null)
            {
                await page.DisplayAlertAsync(
                    "Warning", message, "OK");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex.Message);
        }
    }

    [RelayCommand]
    private async Task Save()
    {
        bool saved = false;

        try
        {
            ErrorMessage = "";

            if (string.IsNullOrWhiteSpace(Name))
            {
                await ShowWarning("Please enter a name.");
                return;
            }

            if (PhoneNumbers.Count == 0 ||
                PhoneNumbers.Any(p => !IsPhoneValid(p.Number)))
            {
                await ShowWarning(
                    "Please enter valid phone numbers using digits only.");
                return;
            }

            if (!IsEmailValid(Email))
            {
                await ShowWarning("Please enter a valid email address.");
                return;
            }

            var contact = new PhoneContact
            {
                Id = SelectedContact?.Id ?? 0,
                Name = Name.Trim(),
                Email = Email?.Trim() ?? "",
                PhoneNumbers = PhoneNumbers
                    .Select(p => p.Number)
                    .ToList()
            };

            if (SelectedContact == null)
            {
                _database.AddContact(contact);
            }
            else
            {
                _database.Update(contact);
            }

            saved = true;

            ClearForm();
            LoadContacts();
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex.Message);

            await ShowWarning(saved
                ? "Contact saved, but the list could not be refreshed."
                : "Contact could not be saved.");
        }
    }

    [RelayCommand]
    private async Task Delete()
    {
        bool deleted = false;

        try
        {
            if (SelectedContact == null)
            {
                await ShowWarning("Please select a contact first.");
                return;
            }

            _database.Delete(SelectedContact.Id);
            deleted = true;

            ClearForm();
            LoadContacts();
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex.Message);

            await ShowWarning(deleted
                ? "Contact deleted, but the list could not be refreshed."
                : "Contact could not be deleted.");
        }
    }

    [RelayCommand]
    private void CancelEdit()
    {
        try
        {
            ClearForm();
            ErrorMessage = "";
        }
        catch (Exception ex)
        {
            ErrorMessage = "Form could not be cleared.";
            Debug.WriteLine(ex.Message);
        }
    }

    private void ClearForm()
    {
        SelectedContact = null;
        FillForm(null);
    }
}

public partial class PhoneInput : ObservableObject
{
    [ObservableProperty]
    public partial string Number { get; set; } = "";

    [ObservableProperty]
    public partial string Warning { get; set; } = "";
}
