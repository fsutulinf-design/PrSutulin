namespace Stock;

public enum Role { Администратор, Кладовщик, Наблюдатель }

public sealed class Account
{
    public string Login { get; }
    public Role Role { get; }
    public bool CanEdit => Role != Role.Наблюдатель;
    public bool CanRemoveExpired => Role == Role.Администратор;

    private Account(string login, Role role) => (Login, Role) = (login, role);

    // Учебные аккаунты для локальной демонстрации.
    public static Account? SignIn(string login, string password) =>
        (login.Trim().ToLowerInvariant(), password) switch
        {
            ("admin", "1234") => new("admin", Role.Администратор),
            ("store", "2345") => new("store", Role.Кладовщик),
            ("view", "3456") => new("view", Role.Наблюдатель),
            _ => null
        };
}
