using CetContact.ViewModels;

namespace CetContact;

public partial class MainPage : ContentPage
{
    public MainPage(ContactViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private void OnPhoneTextChanged(object? sender, TextChangedEventArgs e)
    {
        try
        {
            if (sender is not Entry entry || !entry.IsFocused)
                return;

            if (entry.BindingContext is not PhoneInput phone)
                return;

            string text = e.NewTextValue ?? "";

            string digits = string.Concat(text.Where(char.IsAsciiDigit));

            if (text != digits)
            {
                entry.Text = digits;
                phone.Number = digits;
                phone.Warning = "Only numeric characters are allowed.";
            }
            else
            {
                phone.Number = digits;
                phone.Warning = "";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex.Message);

            if (sender is Entry entry &&
                entry.BindingContext is PhoneInput phone)
            {
                phone.Warning = "Invalid phone input.";
            }
        }
    }
}
