namespace HotelManagement.Domain.Common;

/// <summary>Базова сутність: ідентичність визначається Id, а не значеннями властивостей.</summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}
