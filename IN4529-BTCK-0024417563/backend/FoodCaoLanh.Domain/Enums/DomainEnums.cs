namespace FoodCaoLanh.Domain.Enums;

public enum UserRole { Customer, Restaurant, Driver, Admin }
public enum AccountStatus { Active, Pending, Locked, Rejected }
public enum ApprovalStatus { Pending, Approved, Rejected }

/// <summary>
/// 10 trạng thái vòng đời đơn hàng (bao gồm ArrivedAtRestaurant cho tài xế DRV-05).
/// </summary>
public enum OrderStatus
{
    Pending,
    Confirmed,
    Preparing,
    WaitingForDriver,
    DriverAccepted,
    ArrivedAtRestaurant,
    PickedUp,
    Delivering,
    Delivered,
    Cancelled
}

public enum PaymentMethod { COD, Wallet }
public enum PaymentStatus { Unpaid, Paid, Refunded }
public enum DiscountType { Fixed, Percent }
public enum WalletTxType { TopUp, OrderPayment, Refund }
