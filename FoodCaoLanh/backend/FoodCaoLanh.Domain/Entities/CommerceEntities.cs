using FoodCaoLanh.Domain.Common;
using FoodCaoLanh.Domain.Enums;
using FoodCaoLanh.Domain.Exceptions;

namespace FoodCaoLanh.Domain.Entities;

public class Coupon : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public DiscountType DiscountType { get; set; } = DiscountType.Fixed;
    public decimal DiscountValue { get; set; }
    public decimal MinOrder { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int UsageLimit { get; set; } = 100;
    public int UsedCount { get; set; }
    public bool IsActive { get; set; } = true;

    public void EnsureApplicable(decimal subtotal, DateTime? utcNow = null)
    {
        if (!IsActive)
            throw new DomainException(422, "coupon_inactive", "Mã giảm giá đã bị vô hiệu hóa.");
        if (ExpiresAt < (utcNow ?? DateTime.UtcNow))
            throw new DomainException(422, "coupon_expired", "Mã giảm giá đã hết hạn sử dụng.");
        if (UsedCount >= UsageLimit)
            throw new DomainException(422, "coupon_exhausted", "Mã giảm giá đã hết lượt sử dụng.");
        if (subtotal < MinOrder)
            throw new DomainException(422, "coupon_min_order", $"Đơn hàng cần tối thiểu {MinOrder:N0}đ để dùng mã {Code}.");
    }

    public void Consume() => UsedCount += 1;
}

public class Wallet
{
    public Guid UserId { get; set; }
    public decimal Balance { get; set; }

    public User User { get; set; } = null!;
    public List<WalletTransaction> Transactions { get; set; } = new();

    public WalletTransaction TopUp(decimal amount, string note = "Nạp tiền vào ví nội bộ (mô phỏng)")
    {
        if (amount <= 0)
            throw new DomainException(422, "invalid_amount", "Số tiền nạp phải lớn hơn 0.");
        Balance += amount;
        var tx = new WalletTransaction
        {
            WalletId = UserId,
            Amount = amount,
            Type = WalletTxType.TopUp,
            Note = note
        };
        Transactions.Add(tx);
        return tx;
    }

    public WalletTransaction PayForOrder(Guid orderId, string orderCode, decimal total)
    {
        if (Balance < total)
            throw new DomainException(422, "insufficient_balance", $"Số dư ví ({Balance:N0}đ) không đủ để thanh toán {total:N0}đ.");
        Balance -= total;
        var tx = new WalletTransaction
        {
            WalletId = UserId,
            Amount = -total,
            Type = WalletTxType.OrderPayment,
            OrderId = orderId,
            Note = $"Thanh toán đơn hàng {orderCode}"
        };
        Transactions.Add(tx);
        return tx;
    }

    public WalletTransaction RefundOrder(Guid orderId, string orderCode, decimal amount, string reason)
    {
        Balance += amount;
        var tx = new WalletTransaction
        {
            WalletId = UserId,
            Amount = amount,
            Type = WalletTxType.Refund,
            OrderId = orderId,
            Note = $"Hoàn tiền đơn {orderCode}: {reason}"
        };
        Transactions.Add(tx);
        return tx;
    }
}

public class WalletTransaction : BaseEntity, IAuditableEntity
{
    public Guid WalletId { get; set; }
    public decimal Amount { get; set; }
    public WalletTxType Type { get; set; }
    public Guid? OrderId { get; set; }
    public string Note { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Wallet Wallet { get; set; } = null!;
}

public class ShippingRule : BaseEntity
{
    public double MinKm { get; set; }
    public double MaxKm { get; set; }
    public decimal Fee { get; set; }
}
