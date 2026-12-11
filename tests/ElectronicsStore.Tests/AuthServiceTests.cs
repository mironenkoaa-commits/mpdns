using ElectronicsStore.Core.Common;
using ElectronicsStore.Core.Security;
using ElectronicsStore.Core.Services;
using Xunit;

namespace ElectronicsStore.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task Register_ThenLogin_ReturnsSameUser()
    {
        using var factory = new TestDbFactory();
        var service = new AuthService(factory, new PasswordHasher());

        var registered = await service.RegisterAsync(
            "newuser", "Password1", "Сидоров Пётр", "p@example.com", "+7 900 000-00-00");

        var loggedIn = await service.LoginAsync("newuser", "Password1");

        Assert.Equal(registered.Id, loggedIn.Id);
        Assert.Equal("Сидоров Пётр", loggedIn.FullName);
    }

    [Fact]
    public async Task Register_DuplicateLogin_Throws()
    {
        using var factory = new TestDbFactory();
        var service = new AuthService(factory, new PasswordHasher());
        await service.RegisterAsync("dup", "Password1", "Пользователь Тест", "t@example.com", "1234567");

        await Assert.ThrowsAsync<DomainException>(() =>
            service.RegisterAsync("dup", "Password2", "Другой Тест", "d@example.com", "7654321"));
    }

    [Fact]
    public async Task Register_ShortPassword_Throws()
    {
        using var factory = new TestDbFactory();
        var service = new AuthService(factory, new PasswordHasher());

        await Assert.ThrowsAsync<DomainException>(() =>
            service.RegisterAsync("short", "123", "Пользователь Тест", "t@example.com", "1234567"));
    }

    [Fact]
    public async Task Login_WrongPassword_Throws()
    {
        using var factory = new TestDbFactory(seed: true);
        var service = new AuthService(factory, new PasswordHasher());

        await Assert.ThrowsAsync<DomainException>(() => service.LoginAsync("admin", "wrong"));
    }

    [Fact]
    public async Task Login_SeededAdmin_Succeeds()
    {
        using var factory = new TestDbFactory(seed: true);
        var service = new AuthService(factory, new PasswordHasher());

        var user = await service.LoginAsync("admin", "Admin123!");

        Assert.True(user.IsAdmin);
        Assert.Equal("admin", user.Login);
    }
}
