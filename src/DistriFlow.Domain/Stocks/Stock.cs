using DistriFlow.Domain.Common.Errors;
using DistriFlow.Domain.Common.ValueObjects;
using DistriFlow.Domain.Distributors.ValueObjects;
using DistriFlow.Domain.Products.ValueObjects;
using DistriFlow.Domain.Stocks.ValueObjects;

namespace DistriFlow.Domain.Stocks;

public sealed class Stock
{
    public StockId Id { get; private set; }
    public DistributorId DistributorId { get; private set; }
    public ProductId ProductId { get; private set; }
    public Quantity Available { get; private set; } = null!;
    public long RowVersion { get; private set; }

    private Stock() { }

    private Stock(
        StockId id,
        DistributorId distributorId,
        ProductId productId,
        Quantity available,
        long rowVersion)
    {
        Id = id;
        DistributorId = distributorId;
        ProductId = productId;
        Available = available;
        RowVersion = rowVersion;
    }

    public static Stock Create(
        DistributorId distributorId,
        ProductId productId,
        SaleUnit saleUnit)
    {
        if (distributorId.Value == Guid.Empty)
            throw new DomainException("La distribuidora del stock es requerida.");

        if (productId.Value == Guid.Empty)
            throw new DomainException("El producto del stock es requerido.");

        return new Stock(
            StockId.New(),
            distributorId,
            productId,
            Quantity.Zero(saleUnit),
            1);
    }
}
