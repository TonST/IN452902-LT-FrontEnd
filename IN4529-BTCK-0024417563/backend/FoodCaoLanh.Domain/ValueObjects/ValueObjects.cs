using System.Security.Cryptography;
using System.Text;
using FoodCaoLanh.Domain.Exceptions;

namespace FoodCaoLanh.Domain.ValueObjects;

/// <summary>
/// Value Object toạ độ địa lý bất biến (Latitude, Longitude) kèm công thức Haversine tính khoảng cách tại Cao Lãnh.
/// </summary>
public readonly record struct GeoCoordinate
{
    public double Lat { get; }
    public double Lng { get; }

    public static GeoCoordinate CaoLanhCenter => new(10.4565, 105.6319);

    public GeoCoordinate(double lat, double lng)
    {
        if (lat < -90 || lat > 90)
            throw new DomainException(422, "invalid_latitude", "Vĩ độ phải nằm trong khoảng [-90, 90].");
        if (lng < -180 || lng > 180)
            throw new DomainException(422, "invalid_longitude", "Kinh độ phải nằm trong khoảng [-180, 180].");
        Lat = lat;
        Lng = lng;
    }

    public double DistanceToKm(GeoCoordinate other)
    {
        const double earthRadiusKm = 6371.0;
        var dLat = (other.Lat - Lat) * Math.PI / 180.0;
        var dLng = (other.Lng - Lng) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(Lat * Math.PI / 180.0) * Math.Cos(other.Lat * Math.PI / 180.0)
            * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(earthRadiusKm * c * 1.25, 2);
    }

    public static int EstimateDeliveryMinutes(double km) =>
        Math.Clamp((int)Math.Ceiling(12 + km * 3.5), 15, 60);
}

/// <summary>
/// Value Object tiền tệ VND bất biến (Domain-Driven Design: Value Object).
/// </summary>
public readonly record struct Money
{
    public decimal Amount { get; }
    public string Currency => "VND";

    public static Money Zero => new(0m);

    public Money(decimal amount)
    {
        if (amount < 0)
            throw new DomainException(422, "negative_money", "Số tiền không thể âm.");
        Amount = Math.Round(amount, 0, MidpointRounding.AwayFromZero);
    }

    public Money Add(Money other) => new(Amount + other.Amount);
    public Money SubtractFloorZero(Money other) => new(Math.Max(0m, Amount - other.Amount));
    public static Money Min(Money a, Money b) => a.Amount <= b.Amount ? a : b;
    public override string ToString() => $"{Amount:N0} đ";
}

/// <summary>
/// Value Object số điện thoại Việt Nam (9–12 chữ số).
/// </summary>
public readonly record struct PhoneNumber
{
    public string Value { get; }

    public PhoneNumber(string raw)
    {
        var normalized = (raw ?? string.Empty).Trim();
        if (normalized.Length < 9 || normalized.Length > 12 || !normalized.All(char.IsDigit))
            throw new DomainException(422, "invalid_phone", "Số điện thoại phải gồm 9–12 chữ số.");
        Value = normalized;
    }

    public override string ToString() => Value;
}

/// <summary>
/// Value Object mã đơn hàng định dạng FCL-yyMMdd-xxxx.
/// </summary>
public readonly record struct OrderCode
{
    public string Value { get; }

    public OrderCode(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException(422, "invalid_order_code", "Mã đơn hàng không hợp lệ.");
        Value = value.Trim().ToUpperInvariant();
    }

    public static OrderCode Generate(DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;
        return new OrderCode($"FCL-{now:yyMMdd}-{Random.Shared.Next(1000, 9999)}");
    }

    public override string ToString() => Value;
}

/// <summary>
/// QT03 (ĐT18 - FoodHub): Value Object mã xác nhận 6 chữ số khách đọc cho shipper khi nhận hàng.
/// Sinh ngẫu nhiên mật mã học (CSPRNG) và so khớp hằng thời gian chống timing attack.
/// </summary>
public readonly record struct DeliveryCode
{
    public string Value { get; }

    public DeliveryCode(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length != 6 || !normalized.All(char.IsAsciiDigit))
            throw new DomainException(422, "invalid_delivery_code_format", "Mã xác nhận giao hàng phải gồm đúng 6 chữ số (QT03).");
        Value = normalized;
    }

    public static DeliveryCode Generate() =>
        new(RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6"));

    public static bool ConstantTimeEquals(string expected, string candidate)
    {
        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(candidate)) return false;
        var a = Encoding.UTF8.GetBytes(expected);
        var b = Encoding.UTF8.GetBytes(candidate);
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }

    public override string ToString() => Value;
}

/// <summary>
/// Chính sách mật khẩu chuẩn CodeLab IN4211 Chương 5: tối thiểu 8 ký tự, gồm ít nhất 1 chữ hoa và 1 chữ số.
/// </summary>
public static class PasswordPolicy
{
    public static void EnsureStrong(string? password)
    {
        if (string.IsNullOrWhiteSpace(password)
            || password.Length < 8
            || !password.Any(char.IsUpper)
            || !password.Any(char.IsDigit))
        {
            throw new DomainException(400, "weak_password",
                "Mật khẩu phải có tối thiểu 8 ký tự, bao gồm ít nhất 1 chữ in hoa và 1 chữ số.");
        }
    }
}
