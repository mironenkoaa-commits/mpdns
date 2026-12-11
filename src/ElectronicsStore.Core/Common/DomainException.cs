namespace ElectronicsStore.Core.Common;

/// <summary>
/// Исключение уровня предметной области: содержит текст, пригодный для показа пользователю.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
