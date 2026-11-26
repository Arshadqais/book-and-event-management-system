using System.Windows;
using BookingDesk.Services;
using Microsoft.Data.Sqlite;

namespace BookingDesk.Views;

public partial class LoginWindow : Window
{
    private readonly AccountStore accounts;
    private bool setup;

    public UserSession? Session { get; private set; }

    public LoginWindow(AccountStore accounts)
    {
        this.accounts = accounts;
        InitializeComponent();
        ShowMode(accounts.NeedsSetup());
    }

    private void ShowMode(bool firstRun)
    {
        setup = firstRun;
        TitleText.Text = setup ? "Set up local accounts" : "Sign in";
        Submit.Content = setup ? "Create accounts" : "Sign in";
        SetupFields.Visibility = setup ? Visibility.Visible : Visibility.Collapsed;
        SignInFields.Visibility = setup ? Visibility.Collapsed : Visibility.Visible;
        (setup ? (UIElement)AdminPassword : Username).Focus();
    }

    private async void SubmitClick(object sender, RoutedEventArgs e)
    {
        Feedback.Text = "";
        Submit.IsEnabled = false;
        try
        {
            if (setup)
            {
                if (AdminPassword.Password != AdminConfirm.Password || EmployeePassword.Password != EmployeeConfirm.Password)
                    throw new BookingException("Check that each password matches its confirmation.");

                accounts.SetUp(AdminPassword.Password, EmployeePassword.Password);
                AdminPassword.Clear();
                AdminConfirm.Clear();
                EmployeePassword.Clear();
                EmployeeConfirm.Clear();
                ShowMode(false);
                Username.Text = "admin";
                Password.Focus();
                return;
            }

            Session = accounts.SignIn(Username.Text, Password.Password);
            Password.Clear();
            if (Session is not null)
            {
                DialogResult = true;
                return;
            }

            Feedback.Text = "The username or password is incorrect.";
            await Task.Delay(750);
            Password.Focus();
        }
        catch (BookingException error)
        {
            Feedback.Text = error.Message;

        }
        catch (SqliteException)
        {
            Feedback.Text = "The account database could not be opened. Try again.";
        }
        finally
        {
            Submit.IsEnabled = true;
        }
    }
}
