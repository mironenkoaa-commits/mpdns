namespace ElectronicsStore.Core.Models;

/// <summary>Роль пользователя в системе.</summary>
public enum UserRole
{
    Customer = 0,
    Admin = 1
}

/// <summary>Учётная запись пользователя магазина.</summary>
public class User
{
    public int Id { get; set; }

    public string Login { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string PasswordSalt { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Customer;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<Order> Orders { get; set; } = new();

    public bool IsAdmin => Role == UserRole.Admin;
}
