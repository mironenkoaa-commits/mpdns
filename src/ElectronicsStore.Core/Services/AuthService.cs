using ElectronicsStore.Core.Common;
using ElectronicsStore.Core.Data;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Security;
using Microsoft.EntityFrameworkCore;

namespace ElectronicsStore.Core.Services;

/// <summary>Регистрация и аутентификация пользователей.</summary>
public class AuthService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(IDbContextFactory<AppDbContext> contextFactory, IPasswordHasher passwordHasher)
    {
        _contextFactory = contextFactory;
        _passwordHasher = passwordHasher;
    }

    public async Task<User> LoginAsync(string login, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            throw new DomainException("Введите логин и пароль.");

        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Login == login.Trim(), ct);

        if (user is null || !_passwordHasher.Verify(password, user.PasswordHash, user.PasswordSalt))
            throw new DomainException("Неверный логин или пароль.");

        return user;
    }

    public async Task<User> RegisterAsync(
        string login,
        string password,
        string fullName,
        string email,
        string phone,
        CancellationToken ct = default)
    {
        login = (login ?? string.Empty).Trim();
        fullName = (fullName ?? string.Empty).Trim();
        email = (email ?? string.Empty).Trim();
        phone = (phone ?? string.Empty).Trim();

        if (login.Length < 3)
            throw new DomainException("Логин должен содержать не менее 3 символов.");
        if (password is null || password.Length < 6)
            throw new DomainException("Пароль должен содержать не менее 6 символов.");
        if (fullName.Length < 3)
            throw new DomainException("Укажите имя и фамилию.");
        if (phone.Length < 5)
            throw new DomainException("Укажите корректный номер телефона.");

        await using var db = await _contextFactory.CreateDbContextAsync(ct);

        if (await db.Users.AnyAsync(u => u.Login == login, ct))
            throw new DomainException("Пользователь с таким логином уже зарегистрирован.");

        var (hash, salt) = _passwordHasher.Hash(password);
        var user = new User
        {
            Login = login,
            PasswordHash = hash,
            PasswordSalt = salt,
            FullName = fullName,
            Email = email,
            Phone = phone,
            Role = UserRole.Customer,
            CreatedAt = DateTime.Now
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return user;
    }
}
