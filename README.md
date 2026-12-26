# Складской учёт

Открыть Warehouse.sln в Visual Studio 2022, выбрать Desktop и нажать F5. Нужен .NET 8.

| Логин | Пароль | Роль |
| --- | --- | --- |
| admin | 1234 | Администратор |
| store | 2345 | Кладовщик |
| view | 3456 | Наблюдатель |

Остатки и журнал хранятся в `%LOCALAPPDATA%\WarehouseDemo\stock.json`.

Запуск тестов — `dotnet test Tests`. Два теста помечены `Ignore`.
