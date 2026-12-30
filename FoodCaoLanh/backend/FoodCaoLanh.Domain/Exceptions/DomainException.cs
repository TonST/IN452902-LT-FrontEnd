namespace FoodCaoLanh.Domain.Exceptions;

/// <summary>
/// Ngoại lệ nghiệp vụ chuẩn hoá của lớp Domain, ánh xạ thành ProblemDetails (RFC 9457) ở tầng API.
/// </summary>
public class DomainException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }

    public DomainException(int statusCode, string errorCode, string message) : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }
}
