using FoodCaoLanh.Application.DTOs;
using FoodCaoLanh.Application.Interfaces;
using FoodCaoLanh.Domain.Entities;
using FoodCaoLanh.Domain.Exceptions;

namespace FoodCaoLanh.Application.Services;

public sealed class CustomerService : ICustomerService
{
    private readonly IUnitOfWork _uow;
    public CustomerService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<CustomerAddress>> ListAddressesAsync(Guid customerId, CancellationToken ct = default) =>
        (await _uow.CustomerAddresses.ListAsync(a => a.CustomerId == customerId, ct))
            .OrderByDescending(a => a.IsDefault)
            .ToList();

    public async Task<CustomerAddress> AddAddressAsync(Guid customerId, AddressRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.AddressText))
            throw new DomainException(422, "invalid_address", "Địa chỉ giao hàng không được trống.");
        if (req.IsDefault)
            await _uow.ClearDefaultAddressesAsync(customerId, ct);

        var addr = new CustomerAddress
        {
            CustomerId = customerId,
            Label = string.IsNullOrWhiteSpace(req.Label) ? "Địa chỉ mới" : req.Label.Trim(),
            AddressText = req.AddressText.Trim(),
            Lat = req.Lat == 0 ? 10.4550 : req.Lat,
            Lng = req.Lng == 0 ? 105.6320 : req.Lng,
            IsDefault = req.IsDefault
        };
        _uow.CustomerAddresses.Add(addr);
        await _uow.SaveChangesAsync(ct);
        return addr;
    }

    public async Task DeleteAddressAsync(Guid customerId, Guid id, CancellationToken ct = default)
    {
        var list = await _uow.CustomerAddresses.ListAsync(a => a.Id == id && a.CustomerId == customerId, ct);
        var addr = list.FirstOrDefault() ?? throw new DomainException(404, "not_found", "Không tìm thấy địa chỉ.");
        _uow.CustomerAddresses.Remove(addr);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<object> GetWalletAsync(Guid userId, CancellationToken ct = default)
    {
        var w = await _uow.GetWalletWithTransactionsAsync(userId, ct);
        if (w == null)
        {
            w = new Wallet { UserId = userId, Balance = 0 };
            _uow.Wallets.Add(w);
            await _uow.SaveChangesAsync(ct);
        }
        return new
        {
            w.Balance,
            transactions = w.Transactions.OrderByDescending(t => t.CreatedAt).Take(20).Select(t => new
            {
                t.Id, t.Amount, type = t.Type.ToString(), t.OrderId, t.Note, t.CreatedAt
            })
        };
    }

    public async Task<object> TopUpWalletAsync(Guid userId, decimal amount, CancellationToken ct = default)
    {
        var w = await _uow.Wallets.FindByIdAsync(userId, ct);
        if (w == null)
        {
            w = new Wallet { UserId = userId, Balance = 0 };
            _uow.Wallets.Add(w);
        }
        var tx = w.TopUp(amount);
        _uow.WalletTransactions.Add(tx);
        await _uow.SaveChangesAsync(ct);
        return await GetWalletAsync(userId, ct);
    }

    public async Task<List<Coupon>> ListActiveCouponsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _uow.Coupons.ListAsync(c => c.IsActive && c.ExpiresAt > now && c.UsedCount < c.UsageLimit, ct);
    }
}
