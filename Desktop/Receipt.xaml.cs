using Stock;
using System.Windows;

namespace Desktop;

public partial class Receipt : Window
{
    private readonly Inventory stock;
    public Receipt(Inventory inventory)
    {
        InitializeComponent();
        stock = inventory;
        Expiry.DisplayDateStart = DateTime.Today;
        Product.Focus();
    }

    private void Accept(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(Quantity.Text, out int n) || Expiry.SelectedDate is not DateTime day)
        {
            MessageBox.Show("Укажите целое количество и дату окончания срока годности.");
            return;
        }
        try
        {
            stock.Receive(Product.Text, n, DateOnly.FromDateTime(day));
            DialogResult = true;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка приёмки"); }
    }
}
