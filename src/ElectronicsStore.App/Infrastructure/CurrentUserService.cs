using ElectronicsStore.Core.Models;

namespace ElectronicsStore.App.Infrastructure;

/// <summary>Хранит сведения об авторизованном пользователе в течение сеанса.</summary>
public class CurrentUserService
{
    public User? User { get; private set; }

    public bool IsAuthenticated => User is not null;

    public bool IsAdmin => User?.Role == UserRole.Admin;

    public void SignIn(User user) => User = user;

    public void SignOut() => User = null;
}
