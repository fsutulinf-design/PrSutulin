using System.Windows;
using Stock;

namespace Desktop;

public partial class Login : Window
{
    public Login()
    {
        InitializeComponent();
        UserName.Focus();
    }

    private void Enter(object sender, RoutedEventArgs e)
    {
        var user = Account.SignIn(UserName.Text, Secret.Password);
        Secret.Clear();
        if (user == null)
        {
            Error.Text = "Неверный логин или пароль";
            Secret.Focus();
            return;
        }
        try
        {
            var window = new Dashboard(user);
            Application.Current.MainWindow = window;
            window.Show();
            Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка открытия склада"); }
    }
}
