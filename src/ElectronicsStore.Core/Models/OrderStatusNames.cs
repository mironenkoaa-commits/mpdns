using System.ComponentModel.DataAnnotations.Schema;
using ElectronicsStore.Core.Models;

namespace ElectronicsStore.Core.Models;

/// <summary>Русскоязычные названия статусов заказа для пользовательского интерфейса.</summary>
public static class OrderStatusNames
{
    public static string ToRussian(this OrderStatus status) => status switch
    {
        OrderStatus.New => "Новый",
        OrderStatus.Paid => "Оплачен",
        OrderStatus.Shipped => "Отправлен",
        OrderStatus.Completed => "Выполнен",
        OrderStatus.Cancelled => "Отменён",
        _ => status.ToString()
    };
}
