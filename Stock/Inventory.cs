using System.Text.Json;

namespace Stock;

public record Batch(int Id, string Name, int Count, DateOnly Until)
{
    public bool Expired(DateOnly today) => Until < today;
    public string Status => Count == 0 ? "Нет в наличии" :
        Expired(DateOnly.FromDateTime(DateTime.Today)) ? "Просрочено" :
        Until.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber <= 3 ? "До 3 дней" : "Годно";
}

public record Entry(DateTime Time, string Login, string Action, int Id, string Name, int Change);
public record Data(Batch[] Batches, Entry[] History);

public sealed class Inventory
{
    private readonly Account user;
    private readonly string? path;
    private Data data;

    public IReadOnlyList<Batch> Batches => Array.AsReadOnly(data.Batches);
    public IReadOnlyList<Entry> History => Array.AsReadOnly(data.History);
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public Inventory(Account account, string? file = null)
    {
        user = account;
        path = file;
        data = file != null && File.Exists(file)
            ? JsonSerializer.Deserialize<Data>(File.ReadAllText(file))
               ?? throw new InvalidDataException("Пустой файл склада")
            : new Data([], []);
    }

    private void CheckEdit()
    {
        if (!user.CanEdit) throw new UnauthorizedAccessException("Доступен только просмотр");
    }

    public void Receive(string name, int count, DateOnly until)
    {
        CheckEdit();
        name = name.Trim();
        if (name.Length is 0 or > 80) throw new ArgumentException("Введите название до 80 символов");
        if (count <= 0) throw new ArgumentException("Количество должно быть положительным");
        if (until < Today) throw new ArgumentException("Приём просроченного товара запрещён");
        var batch = new Batch(data.Batches.Length + 1, name, count, until);
        Save([..data.Batches, batch], [Record("Приход", batch, count)]);
    }

    public void Issue(int id, int count)
    {
        CheckEdit();
        var batch = Batches.FirstOrDefault(b => b.Id == id)
            ?? throw new ArgumentException("Партия не найдена");
        if (batch.Expired(Today)) throw new InvalidOperationException("Срок годности истёк");
        if (count <= 0 || count > batch.Count)
            throw new ArgumentException("Введите количество от 1 до " + batch.Count);
        Save(data.Batches.Select(b => b.Id == id ? b with { Count = b.Count - count } : b).ToArray(),
            [Record("Выдача", batch, -count)]);
    }

    public long WriteOff()
    {
        if (!user.CanRemoveExpired) throw new UnauthorizedAccessException("Нужны права администратора");
        var today = Today;
        var entries = Batches.Where(b => b.Count > 0 && b.Expired(today))
            .Select(b => Record("Списание", b, -b.Count)).ToArray();
        if (entries.Length > 0)
            Save(data.Batches.Select(b => b.Expired(today) ? b with { Count = 0 } : b).ToArray(), entries);
        return entries.Sum(e => -(long)e.Change);
    }

    private Entry Record(string action, Batch b, int change) =>
        new(DateTime.Now, user.Login, action, b.Id, b.Name, change);

    private void Save(Batch[] batches, Entry[] entries)
    {
        var next = new Data(batches, [..entries, ..data.History]);
        if (path != null) Write(path, next);
        data = next;
    }

    private static void Write(string file, Data value)
    {
        File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(value));
        File.Move(file + ".tmp", file, true);
    }

    public static Inventory OpenDemo(Account user, string file)
    {
        if (!File.Exists(file))
        {
            Batch[] start = [
                new(1, "Молоко 3,2%", 12, Today.AddDays(-1)),
                new(2, "Молоко 3,2%", 28, Today.AddDays(4)),
                new(3, "Йогурт", 8, Today.AddDays(2)),
                new(4, "Мука", 42, Today.AddDays(180)),
                new(5, "Рис", 5, Today.AddDays(90))
            ];
            Write(file, new Data(start, start.Select(b =>
                new Entry(DateTime.Now, "demo", "Начальный остаток", b.Id, b.Name, b.Count)).ToArray()));
        }
        return new Inventory(user, file);
    }
}
