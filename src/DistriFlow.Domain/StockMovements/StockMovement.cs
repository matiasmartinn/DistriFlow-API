using DistriFlow.Domain.Common.Errors;
using DistriFlow.Domain.Common.ValueObjects;
using DistriFlow.Domain.Distributors.ValueObjects;
using DistriFlow.Domain.Orders.ValueObjects;
using DistriFlow.Domain.Products.ValueObjects;
using DistriFlow.Domain.StockMovements.Enums;
using DistriFlow.Domain.StockMovements.ValueObjects;
using DistriFlow.Domain.Stocks.ValueObjects;
using DistriFlow.Domain.Users.ValueObjects;

namespace DistriFlow.Domain.StockMovements;

public sealed class StockMovement
{
    public StockMovementId Id { get; private set; }
    public DistributorId DistributorId { get; private set; }
    public ProductId ProductId { get; private set; }
    public StockMovementType Type { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal PreviousQuantity { get; private set; }
    public decimal ResultingQuantity { get; private set; }
    public SaleUnit SaleUnit { get; private set; } = null!;
    public StockMovementReferenceType ReferenceType { get; private set; }
    public Guid? ReferenceId { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public UserId CreatedByUserId { get; private set; }

    private StockMovement() { }

    private StockMovement(
        StockMovementId id,
        DistributorId distributorId,
        ProductId productId,
        StockMovementType type,
        decimal quantity,
        decimal previousQuantity,
        decimal resultingQuantity,
        SaleUnit saleUnit,
        StockMovementReferenceType referenceType,
        Guid? referenceId,
        string? reason,
        DateTime createdAtUtc,
        UserId createdByUserId)
    {
        Id = id;
        DistributorId = distributorId;
        ProductId = productId;
        Type = type;
        Quantity = quantity;
        PreviousQuantity = previousQuantity;
        ResultingQuantity = resultingQuantity;
        SaleUnit = saleUnit;
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        Reason = reason;
        CreatedAtUtc = createdAtUtc;
        CreatedByUserId = createdByUserId;
    }

    public static StockMovement CreateEntry(
        DistributorId distributorId,
        ProductId productId,
        decimal quantity,
        StockChange change,
        bool isInitialLoad,
        string? reason,
        DateTime createdAtUtc,
        UserId createdByUserId)
    {
        var reference = isInitialLoad
            ? StockMovementReferenceType.InitialLoad
            : StockMovementReferenceType.ManualEntry;

        return Create(distributorId, productId, StockMovementType.Entry,
            quantity, change, reference, null, reason, createdAtUtc, createdByUserId);
    }

    public static StockMovement CreateAdjustment(
        DistributorId distributorId,
        ProductId productId,
        StockChange change,
        string reason,
        DateTime createdAtUtc,
        UserId createdByUserId)
    {
        var difference = change.ResultingQuantity - change.PreviousQuantity;
        var type = difference > 0
            ? StockMovementType.AdjustmentIncrease
            : StockMovementType.AdjustmentDecrease;

        return Create(distributorId, productId, type, Math.Abs(difference), change,
            StockMovementReferenceType.ManualAdjustment, null, reason, createdAtUtc, createdByUserId);
    }

    public static StockMovement CreateOrderExit(
        DistributorId distributorId,
        ProductId productId,
        decimal quantity,
        StockChange change,
        OrderId orderId,
        DateTime confirmedAtUtc,
        UserId confirmedByUserId)
    {
        return Create(distributorId, productId, StockMovementType.Exit,
            quantity, change, StockMovementReferenceType.Order, orderId.Value,
            null, confirmedAtUtc, confirmedByUserId);
    }

    public static StockMovement CreateOrderReversal(
        StockMovement exit,
        StockChange change,
        string reason,
        DateTime cancelledAtUtc,
        UserId cancelledByUserId)
    {
        if (exit.Type != StockMovementType.Exit || exit.SaleUnit != change.SaleUnit)
            throw new DomainException("La reversa debe coincidir con la salida del pedido.");

        return Create(exit.DistributorId, exit.ProductId, StockMovementType.OrderCancellationReversal,
            exit.Quantity, change, StockMovementReferenceType.OrderCancellation, exit.ReferenceId,
            reason, cancelledAtUtc, cancelledByUserId);
    }

    private static StockMovement Create(
        DistributorId distributorId,
        ProductId productId,
        StockMovementType type,
        decimal quantity,
        StockChange change,
        StockMovementReferenceType referenceType,
        Guid? referenceId,
        string? reason,
        DateTime createdAtUtc,
        UserId createdByUserId)
    {
        if (distributorId.Value == Guid.Empty)
            throw new DomainException("La distribuidora del movimiento es requerida.");

        if (productId.Value == Guid.Empty)
            throw new DomainException("El producto del movimiento es requerido.");

        if (quantity <= 0)
            throw new DomainException("La cantidad del movimiento debe ser mayor a cero.");

        if (createdAtUtc.Kind != DateTimeKind.Utc)
            throw new DomainException("La fecha del movimiento debe estar expresada en UTC.");

        if (createdByUserId.Value == Guid.Empty)
            throw new DomainException("El usuario responsable del movimiento es requerido.");

        if (type is StockMovementType.Exit or StockMovementType.OrderCancellationReversal
            && (!referenceId.HasValue || referenceId == Guid.Empty))
            throw new DomainException("La referencia del movimiento es requerida.");

        EnsureReason(type, reason);
        EnsureQuantities(type, quantity, change.PreviousQuantity, change.ResultingQuantity);

        var normalizedReason = string.IsNullOrWhiteSpace(reason)
            ? null
            : reason.Trim();

        if (normalizedReason?.Length > 500)
            throw new DomainException("El motivo del movimiento no puede superar 500 caracteres.");

        return new StockMovement(
            StockMovementId.New(),
            distributorId,
            productId,
            type,
            quantity,
            change.PreviousQuantity,
            change.ResultingQuantity,
            change.SaleUnit,
            referenceType,
            referenceId,
            normalizedReason,
            createdAtUtc,
            createdByUserId);
    }

    private static void EnsureReason(StockMovementType type, string? reason)
    {
        if ((type is StockMovementType.AdjustmentIncrease
                or StockMovementType.AdjustmentDecrease)
            && string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("El motivo del ajuste de stock es requerido.");
        }
    }

    private static void EnsureQuantities(
        StockMovementType type,
        decimal quantity,
        decimal previousQuantity,
        decimal resultingQuantity)
    {
        var expectedResult = type is StockMovementType.Entry
            or StockMovementType.AdjustmentIncrease
            or StockMovementType.OrderCancellationReversal
                ? previousQuantity + quantity
                : previousQuantity - quantity;

        if (expectedResult != resultingQuantity)
            throw new DomainException("Las cantidades del movimiento de stock son inconsistentes.");
    }
}
