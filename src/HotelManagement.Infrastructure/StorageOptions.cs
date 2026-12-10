namespace HotelManagement.Infrastructure;

public sealed class StorageOptions
{
    public string DataDirectory { get; set; } = "";

    public string ConnectionString(string fileName) => $"Data Source={Path.Combine(DataDirectory, fileName)}";
}
