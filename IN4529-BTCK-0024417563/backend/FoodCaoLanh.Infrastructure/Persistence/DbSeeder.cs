using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoodCaoLanh.Infrastructure.Persistence;

/// <summary>
/// Khởi tạo dữ liệu mẫu thực tế tại TP. Cao Lãnh (Mục 9.6):
/// 6 quán hoạt động (42 món ăn) + 1 quán chờ duyệt, 3 tài xế hoạt động + 1 chờ duyệt,
/// 3 mã giảm giá, 4 bậc phí ship, ví 500.000đ. Mật khẩu mã hoá bằng Argon2id.
/// </summary>
public static class DbSeeder
{
    public const string DefaultDemoPassword = "FoodCL#123";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher)
    {
        if (await db.Users.AnyAsync()) return;

        var passHash = hasher.Hash(DefaultDemoPassword);

        db.ShippingRules.AddRange(
            new ShippingRule { MinKm = 0, MaxKm = 2, Fee = 12000 },
            new ShippingRule { MinKm = 2, MaxKm = 5, Fee = 18000 },
            new ShippingRule { MinKm = 5, MaxKm = 10, Fee = 28000 },
            new ShippingRule { MinKm = 10, MaxKm = 30, Fee = 40000 }
        );

        var admin = new User { Phone = "0900000001", PasswordHash = passHash, Role = UserRole.Admin, Status = AccountStatus.Active };
        var customerUser = new User { Phone = "0901000001", PasswordHash = passHash, Role = UserRole.Customer, Status = AccountStatus.Active };
        var ownerUser = new User { Phone = "0902000001", PasswordHash = passHash, Role = UserRole.Restaurant, Status = AccountStatus.Active };
        var pendingOwnerUser = new User { Phone = "0902000099", PasswordHash = passHash, Role = UserRole.Restaurant, Status = AccountStatus.Pending };

        var driver1User = new User { Phone = "0903000001", PasswordHash = passHash, Role = UserRole.Driver, Status = AccountStatus.Active };
        var driver2User = new User { Phone = "0903000002", PasswordHash = passHash, Role = UserRole.Driver, Status = AccountStatus.Active };
        var driver3User = new User { Phone = "0903000003", PasswordHash = passHash, Role = UserRole.Driver, Status = AccountStatus.Active };
        var pendingDriverUser = new User { Phone = "0903000099", PasswordHash = passHash, Role = UserRole.Driver, Status = AccountStatus.Pending };

        db.Users.AddRange(admin, customerUser, ownerUser, pendingOwnerUser, driver1User, driver2User, driver3User, pendingDriverUser);

        var customer = new Customer { UserId = customerUser.Id, FullName = "Nguyễn Minh Khang" };
        db.Customers.Add(customer);

        var addr1 = new CustomerAddress
        {
            CustomerId = customer.UserId,
            Label = "Đại học Đồng Tháp",
            AddressText = "783 Phạm Hữu Lầu, Phường 6, TP. Cao Lãnh",
            Lat = 10.4222,
            Lng = 105.6435,
            IsDefault = true
        };
        var addr2 = new CustomerAddress
        {
            CustomerId = customer.UserId,
            Label = "Quảng trường Văn Miếu",
            AddressText = "Đường 30 Tháng 4, Phường 1, TP. Cao Lãnh",
            Lat = 10.4565,
            Lng = 105.6319,
            IsDefault = false
        };
        db.CustomerAddresses.AddRange(addr1, addr2);

        var wallet = new Wallet { UserId = customerUser.Id, Balance = 500000 };
        db.Wallets.Add(wallet);
        db.WalletTransactions.Add(new WalletTransaction
        {
            WalletId = wallet.UserId,
            Amount = 500000,
            Type = WalletTxType.TopUp,
            Note = "Nạp ví trải nghiệm FoodCaoLanh"
        });

        var driver1 = new Driver { UserId = driver1User.Id, FullName = "Bùi Trung Tín", VehicleType = "Xe máy Honda Wave", PlateNumber = "66B1-452.18", ApprovalStatus = ApprovalStatus.Approved, IsOnline = true, CurrentLat = 10.4565, CurrentLng = 105.6318 };
        var driver2 = new Driver { UserId = driver2User.Id, FullName = "Lê Quốc Bảo", VehicleType = "Xe máy Yamaha Sirius", PlateNumber = "66P1-789.32", ApprovalStatus = ApprovalStatus.Approved, IsOnline = true, CurrentLat = 10.4480, CurrentLng = 105.6390 };
        var driver3 = new Driver { UserId = driver3User.Id, FullName = "Phạm Văn Tùng", VehicleType = "Xe máy Honda Vision", PlateNumber = "66F1-312.66", ApprovalStatus = ApprovalStatus.Approved, IsOnline = false, CurrentLat = 10.4310, CurrentLng = 105.6420 };
        var pendingDriver = new Driver { UserId = pendingDriverUser.Id, FullName = "Đặng Hữu Tài (Chờ duyệt)", VehicleType = "Xe máy Winner X", PlateNumber = "66B1-999.01", ApprovalStatus = ApprovalStatus.Pending, IsOnline = false, CurrentLat = 10.4550, CurrentLng = 105.6300 };
        db.Drivers.AddRange(driver1, driver2, driver3, pendingDriver);

        var seedCatalog = new (string Name, string Desc, string Addr, double Lat, double Lng, string Open, string Close, string Cover, (string Cat, (string Name, string Desc, decimal Price)[] Items)[] Groups)[]
        {
            (
                "Phở Bò Cao Lãnh",
                "Nước dùng ninh xương bò 12 tiếng, thịt bò tươi mềm chuẩn vị.",
                "45 Nguyễn Huệ, Phường 2, TP. Cao Lãnh",
                10.4578, 105.6352, "06:00", "21:30",
                "https://images.unsplash.com/photo-1582878826629-29b7ad1cdc43?w=600&q=80",
                new[] {
                    ("Phở", new[] {
                        ("Phở Bò Tái Nạm", "Thịt bò tái mềm, nạm giòn, rau thơm đầy đủ", 48000m),
                        ("Phở Bò Đặc Biệt", "Tái, nạm, gầu, gân, bò viên tô lớn", 62000m),
                        ("Phở Bò Viên", "Bò viên gân dai giòn tự làm", 42000m),
                        ("Phở Tái Lăn", "Thịt bò xào tỏi thơm béo", 55000m),
                        ("Phở Gà Ta Xé Phay", "Thịt gà ta dai ngọt, trứng non", 48000m)
                    }),
                    ("Đồ uống & Ăn kèm", new[] {
                        ("Quẩy Giòn (Phần)", "Quẩy nóng giòn ăn kèm phở", 10000m),
                        ("Trà Đá Chanh Đường", "Mát lạnh giải nhiệt", 12000m)
                    })
                }
            ),
            (
                "Cơm Tấm Sườn Bì Chả Ba Đạt",
                "Sườn nướng than hồng đậm đà, cơm tấm dẻo thơm, nước mắm keo.",
                "112 Lý Thường Kiệt, Phường 2, TP. Cao Lãnh",
                10.4541, 105.6378, "06:30", "22:00",
                "https://images.unsplash.com/photo-1512058564366-18510be2db19?w=600&q=80",
                new[] {
                    ("Cơm", new[] {
                        ("Cơm Tấm Sườn Nướng", "Sườn cốt lết nướng mật ong thơm lừng", 42000m),
                        ("Cơm Tấm Sườn Bì Chả", "Đầy đủ sườn nướng, bì thính, chả trứng hấp", 52000m),
                        ("Cơm Tấm Sườn Ốp La", "Sườn nướng + trứng gà ốp la lòng đào", 47000m),
                        ("Cơm Tấm Đùi Gà Nướng", "Đùi gà góc tư nướng ngũ vị", 48000m),
                        ("Cơm Tấm Ba Rọi Nướng", "Ba rọi nướng giòn bì kèm đồ chua", 46000m)
                    }),
                    ("Canh & Nước", new[] {
                        ("Canh Khổ Qua Nhồi Thịt", "Khổ qua hầm mềm thanh mát", 18000m),
                        ("Nước Sâm Nha Đam", "Nấu nhà ít đường, mát gan", 15000m)
                    })
                }
            ),
            (
                "Bún Cá Châu Đốc Cô Tư",
                "Đặc sản bún cá lóc đồng nghệ thơm, bông điên điển giòn ngọt.",
                "88 Hùng Vương, Phường 2, TP. Cao Lãnh",
                10.4596, 105.6305, "06:00", "20:30",
                "https://images.unsplash.com/photo-1555126634-323283e090fa?w=600&q=80",
                new[] {
                    ("Bún", new[] {
                        ("Bún Cá Lóc Miền Tây", "Cá lóc đồng xào nghệ, rau sống bông điên điển", 40000m),
                        ("Bún Cá Đầu Cá Lóc", "Đầu cá lóc béo bùi kèm thịt cá phi lê", 55000m),
                        ("Bún Cá Heo Quay", "Kết hợp cá lóc nghệ và thịt heo quay da giòn", 52000m),
                        ("Bún Mắm Miền Tây", "Tôm tươi, mực, cá lóc, heo quay đậm đà", 58000m),
                        ("Bún Thịt Nướng Chả Giò", "Thịt nướng thơm, chả giò rế giòn rụm", 42000m)
                    }),
                    ("Thức uống", new[] {
                        ("Nước Mía Tắc", "Ép tươi ngọt thanh", 12000m),
                        ("Sữa Đậu Nành Lạnh", "Thơm béo nấu mỗi sáng", 12000m)
                    })
                }
            ),
            (
                "Trà Sữa & Ăn Vặt Sen Hồng",
                "Trà sữa đậm vị trà, trân châu đường đen nhà nấu, ăn vặt học sinh sinh viên.",
                "512 Phạm Hữu Lầu, Phường 6, TP. Cao Lãnh",
                10.4275, 105.6422, "09:00", "22:30",
                "https://images.unsplash.com/photo-1558857563-b371033873b8?w=600&q=80",
                new[] {
                    ("Trà sữa", new[] {
                        ("Trà Sữa Trân Châu Đường Đen", "Size L kèm trân châu nấu mật mía", 32000m),
                        ("Trà Đào Cam Sả", "Đào miếng giòn, hương sả thanh mát", 28000m),
                        ("Trà Vải Hoa Hồng", "Vải thiều ngâm ngọt dịu", 28000m),
                        ("Matcha Latte Kem Cheese", "Bột trà xanh Nhật béo mịn", 36000m)
                    }),
                    ("Ăn vặt", new[] {
                        ("Bánh Tráng Trộn Đặc Biệt", "Khô bò, trứng cút, xoài bào, sốt tắc", 25000m),
                        ("Cá Viên Chiên Nước Mắm", "Phần thập cẩm chiên giòn sốt mắm tỏi", 35000m),
                        ("Khoai Tây Lắc Phô Mai", "Khoai chiên giòn rắc phô mai thơm béo", 28000m)
                    })
                }
            ),
            (
                "Hủ Tiếu Mỹ Tho Út Lan",
                "Sợi hủ tiếu dai ngon, nước lèo xương ống ngọt thanh, tôm thịt đầy ắp.",
                "204 Nguyễn Đình Chiểu, Phường 1, TP. Cao Lãnh",
                10.4512, 105.6295, "06:00", "21:00",
                "https://images.unsplash.com/photo-1569718212165-3a8278d5f624?w=600&q=80",
                new[] {
                    ("Hủ tiếu & Mì", new[] {
                        ("Hủ Tiếu Khô Tôm Thịt", "Sốt trộn đặc biệt, chén nước lèo xương", 42000m),
                        ("Hủ Tiếu Nước Thập Cẩm", "Tôm, gan, tim, thịt băm, trứng cút", 45000m),
                        ("Hủ Tiếu Xương Giò Heo", "Khoanh giò heo hầm mềm rục", 52000m),
                        ("Mì Hoành Thánh Xá Xíu", "Hoành thánh nhân tôm thịt tươi", 48000m),
                        ("Hủ Tiếu Mì Hải Sản", "Tôm sú, mực khoanh, chả cá", 54000m)
                    }),
                    ("Nước giải khát", new[] {
                        ("Trà Tắc Xí Muội", "Chua ngọt mát lạnh", 15000m),
                        ("Cà Phê Sữa Đá", "Cà phê phin rang mộc", 20000m)
                    })
                }
            ),
            (
                "Bánh Xèo Miền Tây Đồng Tháp",
                "Bánh xèo đổ chảo lớn giòn rụm, ăn kèm hơn 10 loại rau vườn Đồng Tháp.",
                "19 Điện Biên Phủ, Phường Mỹ Phú, TP. Cao Lãnh",
                10.4638, 105.6398, "10:00", "21:30",
                "https://images.unsplash.com/photo-1604908176997-125f25cc6f3d?w=600&q=80",
                new[] {
                    ("Bánh xèo & Ăn vặt", new[] {
                        ("Bánh Xèo Tôm Thịt Củ Hủ Dừa", "Vỏ giòn rụm, củ hủ dừa giòn ngọt", 45000m),
                        ("Bánh Xèo Hải Sản Đặc Biệt", "Tôm sú, mực tươi, thịt ba rọi", 58000m),
                        ("Bánh Khọt Nhân Tôm (8 cái)", "Giòn béo nước cốt dừa, rau sống đầy đủ", 40000m),
                        ("Gỏi Cuốn Tôm Thịt (4 cuốn)", "Chấm tương đậu phộng béo thơm", 32000m),
                        ("Nem Nướng Cuốn Bánh Tráng", "Thịt nem nướng thơm, sốt chấm đặc trưng", 55000m)
                    }),
                    ("Giải khát", new[] {
                        ("Nước Dừa Tươi Xiêm Xanh", "Ngọt mát nguyên trái", 22000m),
                        ("Trà Chanh Mật Ong", "Thanh mát dễ uống", 16000m)
                    })
                }
            )
        };

        var seededRestaurants = new List<(Restaurant Store, MenuItem FirstItem, MenuItem SecondItem)>();

        foreach (var rDef in seedCatalog)
        {
            var rest = new Restaurant
            {
                OwnerUserId = ownerUser.Id,
                Name = rDef.Name,
                Description = rDef.Desc,
                Address = rDef.Addr,
                Lat = rDef.Lat,
                Lng = rDef.Lng,
                OpenTime = rDef.Open,
                CloseTime = rDef.Close,
                CoverImage = rDef.Cover,
                IsAccepting = true,
                ApprovalStatus = ApprovalStatus.Approved
            };
            db.Restaurants.Add(rest);
            MenuItem? rFirst = null;
            MenuItem? rSecond = null;

            foreach (var g in rDef.Groups)
            {
                var cat = new MenuCategory { RestaurantId = rest.Id, Name = g.Cat };
                db.MenuCategories.Add(cat);

                foreach (var it in g.Items)
                {
                    var mi = new MenuItem
                    {
                        RestaurantId = rest.Id,
                        CategoryId = cat.Id,
                        Name = it.Name,
                        Description = it.Desc,
                        Price = it.Price,
                        Image = rDef.Cover,
                        IsAvailable = true
                    };
                    db.MenuItems.Add(mi);
                    if (rFirst == null) rFirst = mi;
                    else if (rSecond == null) rSecond = mi;
                }
            }

            if (rFirst != null && rSecond != null)
                seededRestaurants.Add((rest, rFirst, rSecond));
        }

        db.Restaurants.Add(new Restaurant
        {
            OwnerUserId = pendingOwnerUser.Id,
            Name = "Lẩu Mắm Miền Tây Bảy Núi (Chờ duyệt)",
            Description = "Đặc sản lẩu mắm cá linh, bông súng đồng.",
            Address = "77 Trần Hưng Đạo, Phường 1, TP. Cao Lãnh",
            Lat = 10.4530,
            Lng = 105.6310,
            OpenTime = "10:00",
            CloseTime = "22:00",
            CoverImage = "https://images.unsplash.com/photo-1547592166-23ac45744acd?w=600&q=80",
            IsAccepting = true,
            ApprovalStatus = ApprovalStatus.Pending
        });

        db.Coupons.AddRange(
            new Coupon { Code = "CAOLANH15K", DiscountType = DiscountType.Fixed, DiscountValue = 15000, MinOrder = 50000, ExpiresAt = DateTime.UtcNow.AddDays(60), UsageLimit = 100, UsedCount = 2, IsActive = true },
            new Coupon { Code = "GIAM10PT", DiscountType = DiscountType.Percent, DiscountValue = 10, MinOrder = 80000, ExpiresAt = DateTime.UtcNow.AddDays(60), UsageLimit = 50, UsedCount = 1, IsActive = true },
            new Coupon { Code = "FREESHIP", DiscountType = DiscountType.Fixed, DiscountValue = 18000, MinOrder = 60000, ExpiresAt = DateTime.UtcNow.AddDays(45), UsageLimit = 200, UsedCount = 0, IsActive = true }
        );

        if (seededRestaurants.Count >= 3)
        {
            var (firstRest, firstItem, secondItem) = seededRestaurants[0];
            var (secondRest, secondRestItem, _) = seededRestaurants[1];
            var (thirdRest, thirdRestItem, _) = seededRestaurants[2];

            // 1. Đơn mẫu đã hoàn tất (có đánh giá + đã xác nhận mã 6 số QT03)
            var deliveredOrder = new Order
            {
                Code = "FCL-261208-0001",
                CustomerId = customer.UserId,
                RestaurantId = firstRest.Id,
                DriverId = driver1.UserId,
                Status = OrderStatus.Delivered,
                Subtotal = firstItem.Price + secondItem.Price,
                ShippingFee = 18000,
                Discount = 0,
                Total = firstItem.Price + secondItem.Price + 18000,
                PaymentMethod = PaymentMethod.COD,
                PaymentStatus = PaymentStatus.Paid,
                CodCollected = true,
                DeliveryAddressId = addr1.Id,
                DeliveryAddressText = addr1.AddressText,
                DeliveryLat = addr1.Lat,
                DeliveryLng = addr1.Lng,
                DistanceKm = 4.1,
                Note = "Nhiều hành lá, ít béo",
                DeliveryConfirmCode = "482916",
                DeliveryCodeConfirmedAt = DateTime.UtcNow.AddHours(-2),
                PickupQrVerifiedAt = DateTime.UtcNow.AddHours(-2).AddMinutes(-20),
                CreatedAt = DateTime.UtcNow.AddHours(-3),
                DeliveredAt = DateTime.UtcNow.AddHours(-2)
            };
            db.Orders.Add(deliveredOrder);
            db.OrderItems.AddRange(
                new OrderItem { OrderId = deliveredOrder.Id, MenuItemId = firstItem.Id, ItemName = firstItem.Name, UnitPrice = firstItem.Price, Quantity = 1, Note = "Ít béo" },
                new OrderItem { OrderId = deliveredOrder.Id, MenuItemId = secondItem.Id, ItemName = secondItem.Name, UnitPrice = secondItem.Price, Quantity = 1 }
            );
            db.OrderStatusLogs.AddRange(
                new OrderStatusLog { OrderId = deliveredOrder.Id, FromStatus = "New", ToStatus = "Pending", ActorUserId = customer.UserId, ActorRole = "Customer", CreatedAt = DateTime.UtcNow.AddHours(-3) },
                new OrderStatusLog { OrderId = deliveredOrder.Id, FromStatus = "Delivering", ToStatus = "Delivered", ActorUserId = driver1.UserId, ActorRole = "Driver", CreatedAt = DateTime.UtcNow.AddHours(-2), Reason = "Xác thực mã 6 số thành công & thu đủ COD" }
            );
            db.Reviews.Add(new Review
            {
                OrderId = deliveredOrder.Id,
                CustomerId = customer.UserId,
                RestaurantId = firstRest.Id,
                DriverId = driver1.UserId,
                RestaurantRating = 5,
                DriverRating = 5,
                Comment = "Phở rất ngon, nước dùng ngọt thanh, tài xế giao nhanh nhiệt tình!",
                RestaurantReply = "Cảm ơn bạn đã ủng hộ Phở Bò Cao Lãnh ạ!"
            });

            // 2. Ba đơn mẫu ở trạng thái WaitingForDriver từ 3 quán Cao Lãnh để demo QT02 (tối đa 2 đơn/shipper) & QT03 (mã 6 số)
            var readyOrders = new (string Code, Restaurant Store, MenuItem Item, CustomerAddress Addr, double Km, decimal Ship, PaymentMethod Pay, string Pin)[]
            {
                ("FCL-261226-1001", firstRest, firstItem, addr2, 1.4, 12000m, PaymentMethod.COD, "193847"),
                ("FCL-261226-1002", secondRest, secondRestItem, addr1, 3.8, 18000m, PaymentMethod.Wallet, "627405"),
                ("FCL-261226-1003", thirdRest, thirdRestItem, addr2, 1.8, 12000m, PaymentMethod.COD, "851294")
            };

            foreach (var rOrder in readyOrders)
            {
                var subtotal = rOrder.Item.Price * 2;
                var o = new Order
                {
                    Code = rOrder.Code,
                    CustomerId = customer.UserId,
                    RestaurantId = rOrder.Store.Id,
                    Status = OrderStatus.WaitingForDriver,
                    Subtotal = subtotal,
                    ShippingFee = rOrder.Ship,
                    Discount = 0,
                    Total = subtotal + rOrder.Ship,
                    PaymentMethod = rOrder.Pay,
                    PaymentStatus = rOrder.Pay == PaymentMethod.Wallet ? PaymentStatus.Paid : PaymentStatus.Unpaid,
                    DeliveryAddressId = rOrder.Addr.Id,
                    DeliveryAddressText = rOrder.Addr.AddressText,
                    DeliveryLat = rOrder.Addr.Lat,
                    DeliveryLng = rOrder.Addr.Lng,
                    DistanceKm = rOrder.Km,
                    Note = "Giao tận cổng, gọi điện trước khi tới",
                    DeliveryConfirmCode = rOrder.Pin,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-15)
                };
                db.Orders.Add(o);
                db.OrderItems.Add(new OrderItem
                {
                    OrderId = o.Id,
                    MenuItemId = rOrder.Item.Id,
                    ItemName = rOrder.Item.Name,
                    UnitPrice = rOrder.Item.Price,
                    Quantity = 2
                });
                db.OrderStatusLogs.AddRange(
                    new OrderStatusLog { OrderId = o.Id, FromStatus = "New", ToStatus = "Pending", ActorUserId = customer.UserId, ActorRole = "Customer", CreatedAt = DateTime.UtcNow.AddMinutes(-15), Reason = "Khách đặt đơn mới" },
                    new OrderStatusLog { OrderId = o.Id, FromStatus = "Preparing", ToStatus = "WaitingForDriver", ActorUserId = ownerUser.Id, ActorRole = "Restaurant", CreatedAt = DateTime.UtcNow.AddMinutes(-5), Reason = "Quán đã chế biến xong, sẵn sàng giao tài xế" }
                );
            }

            db.Notifications.Add(new Notification
            {
                UserId = customer.UserId,
                Title = "Chào mừng đến với FoodCaoLanh (ĐT18)",
                Body = "Ví nội bộ có sẵn 500.000đ, mã CAOLANH15K đang hoạt động và mỗi đơn đều có mã 6 số xác nhận nhận hàng!"
            });
        }

        await db.SaveChangesAsync();
    }
}
