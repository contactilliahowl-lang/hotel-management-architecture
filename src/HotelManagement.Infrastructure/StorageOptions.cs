namespace HotelManagement.Infrastructure;

/// <summary>Налаштування сховища. Задаються в composition root і перевіряються під час запуску.</summary>
public sealed class StorageOptions
{
    /// <summary>Папка, де лежать guests.db і reservations.db.</summary>
    public string DataDirectory { get; set; } = "";

    public string ConnectionString(string fileName) => $"Data Source={Path.Combine(DataDirectory, fileName)}";
}
