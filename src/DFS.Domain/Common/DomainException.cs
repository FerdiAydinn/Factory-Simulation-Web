namespace DFS.Domain.Common;

/// <summary>
/// İş kuralı veya veri bütünlüğü ihlallerini temsil eden domain istisnası.
/// </summary>
public class DomainException : Exception
{
    public string Code { get; }
    public int StatusCode { get; }

    public DomainException(string code, string message, int statusCode = 400)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
    }
}
