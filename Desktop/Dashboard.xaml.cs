using System.IO;
using System.Windows;
using Stock;

namespace Desktop;

public partial class Dashboard : Window
{
    private readonly Inventory stock;
    public Dashboard(Account user)
    {
        InitializeComponent();
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WarehouseDemo");
        Directory.CreateDirectory(folder);
        stock = Inventory.OpenDemo(user, Path.Combine(folder, "stock.json"));
        Profile.Text = $"{user.Login} — {user.Role}";
        if (!user.CanEdit) Actions.Visibility = Visibility.Collapsed;
        if (!user.CanRemoveExpired) Remove.Visibility = Visibility.Collapsed;
        Refresh();
    }

    private void Filter(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) Refresh();
    }

    private void Refresh(string? message = null)
    {
        var today = Inventory.Today;
        var batches = stock.Batches;
        var low = batches.GroupBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Where(b => !b.Expired(today)).Sum(b => (long)b.Count) <= 10)
            .Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Good.Text = batches.Where(b => !b.Expired(today)).Sum(b => (long)b.Count).ToString();
        Bad.Text = batches.Where(b => b.Expired(today)).Sum(b => (long)b.Count).ToString();
        Low.Text = low.Count.ToString();
        var result = batches.Where(b => b.Name.Contains(Search.Text.Trim(), StringComparison.OrdinalIgnoreCase));
        result = Mode.SelectedIndex switch
        {
            1 => result.Where(b => b.Count > 0 && b.Expired(today)),
            2 => result.Where(b => b.Status == "До 3 дней"),
            3 => result.Where(b => low.Contains(b.Name)),
            _ => result
        };
        Rows.ItemsSource = result.OrderBy(b => b.Count == 0).ThenBy(b => b.Until).ToList();
        Log.ItemsSource = stock.History;
        Notice.Text = message ?? $"Показано партий: {Rows.Items.Count} из {batches.Count}.";
    }

    private void Receive(object sender, RoutedEventArgs e)
    {
        if (new Receipt(stock) { Owner = this }.ShowDialog() == true)
        {
            Mode.SelectedIndex = 0;
            Search.Clear();
            Refresh("Партия принята на склад.");
        }
    }

    private void Issue(object sender, RoutedEventArgs e)
    {
        if (Rows.SelectedItem is not Batch batch || batch.Count == 0)
        {
            MessageBox.Show("Выберите партию с ненулевым остатком.");
            return;
        }
        if (!int.TryParse(Amount.Text, out int n))
        {
            MessageBox.Show("Введите целое количество.");
            return;
        }
        try
        {
            stock.Issue(batch.Id, n);
            Refresh($"Выдано: {batch.Name}, {n} шт. Остаток партии № {batch.Id}: {batch.Count - n} шт.");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка выдачи"); }
    }

    private void WriteOff(object sender, RoutedEventArgs e)
    {
        Refresh();
        if (Bad.Text == "0") { Notice.Text = "Просроченных товаров нет."; return; }
        if (MessageBox.Show($"Списать просроченные товары со всего склада ({Bad.Text} шт.), включая скрытые фильтром?",
            "Списание", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try { Refresh($"Списано по сроку годности: {stock.WriteOff()} шт."); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка списания"); }
    }

    private void Logout(object sender, RoutedEventArgs e)
    {
        var login = new Login();
        Application.Current.MainWindow = login;
        login.Show();
        Close();
    }
}
