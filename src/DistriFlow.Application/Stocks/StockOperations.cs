using DistriFlow.Application.Common.Results;
using DistriFlow.Application.Common.Security;
using DistriFlow.Application.DistributorConfigurations;
using DistriFlow.Application.Orders.Commands;
using DistriFlow.Application.Stocks.DTOs.Requests;
using DistriFlow.Domain.Common.ValueObjects;
using DistriFlow.Domain.DistributorConfigurations;
using DistriFlow.Domain.DistributorConfigurations.Enums;
using DistriFlow.Domain.Orders;
using DistriFlow.Domain.Orders.Services;
using DistriFlow.Domain.Products;
using DistriFlow.Domain.StockMovements;
using DistriFlow.Domain.StockMovements.Enums;
using DistriFlow.Domain.Stocks;
using DistriFlow.Domain.Stocks.ValueObjects;

namespace DistriFlow.Application.Stocks;

public sealed class StockOperations
{
    private readonly IStockRepository _stockRepository;
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly IDistributorConfigurationRepository _configurationRepository;
    private readonly ICurrentUserContext _currentUserContext;

    public StockOperations(
        IStockRepository stockRepository,
        IStockMovementRepository stockMovementRepository,
        IDistributorConfigurationRepository configurationRepository,
        ICurrentUserContext currentUserContext)
    {
        _stockRepository = stockRepository;
        _stockMovementRepository = stockMovementRepository;
        _configurationRepository = configurationRepository;
        _currentUserContext = currentUserContext;
    }

    internal async Task<Result<StockChange>> IncreaseAsync(
        Product product,
        IncreaseStockRequest request,
        CancellationToken cancellationToken)
    {
        var quantity = Quantity.Create(request.Amount, product.SaleUnit);
        var change = await _stockRepository.TryIncreaseAsync(
            _currentUserContext.DistributorId,
            product.Id,
            quantity,
            cancellationToken);

        if (change is null)
            return StockErrors.ChangeConflict();

        if (request.IsInitialLoad && change.PreviousQuantity != 0)
        {
            return Error.Domain(
                "stock.initial_load_not_allowed",
                "La carga inicial solo puede registrarse cuando la existencia es cero.");
        }

        var movement = StockMovement.CreateEntry(
            _currentUserContext.DistributorId, product.Id, quantity.Amount, change,
            request.IsInitialLoad, request.Reason, DateTime.UtcNow, _currentUserContext.UserId);

        await _stockMovementRepository.AddAsync(movement, cancellationToken);
        return change;
    }

    internal async Task<Result<StockChange>> AdjustAsync(
        Product product,
        AdjustStockRequest request,
        CancellationToken cancellationToken)
    {
        var stock = await _stockRepository.GetByProductIdAsync(
            _currentUserContext.DistributorId,
            product.Id,
            cancellationToken);

        if (stock is null)
            return StockErrors.NotFound();

        var resultingQuantity = Quantity.Create(
            request.Amount,
            stock.Available.Unit);

        if (resultingQuantity.Amount == stock.Available.Amount)
        {
            return Error.Domain(
                "stock.no_change",
                "El ajuste debe modificar la existencia actual.");
        }

        var change = await _stockRepository.TryAdjustAsync(
            _currentUserContext.DistributorId,
            product.Id,
            stock.Available,
            resultingQuantity,
            request.RowVersion,
            cancellationToken);

        if (change is null)
            return StockErrors.ChangeConflict();

        var movement = StockMovement.CreateAdjustment(
            _currentUserContext.DistributorId, product.Id, change,
            request.Reason, DateTime.UtcNow, _currentUserContext.UserId);

        await _stockMovementRepository.AddAsync(movement, cancellationToken);
        return change;
    }

    internal async Task<Result> DeductForOrderAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        var distributorId = _currentUserContext.DistributorId;
        var configuration = await _configurationRepository.GetByDistributorIdAsync(
            distributorId, cancellationToken);

        if (configuration is null)
            return ConfigurationErrors.NotFound();

        var allowNegative = configuration.StockPolicy == StockPolicy.AllowNegativeStock;

        foreach (var line in order.OrderLines.OrderBy(line => line.ProductId.Value))
        {
            var change = await _stockRepository.TryDecreaseAsync(
                distributorId, line.ProductId, line.Quantity, allowNegative, cancellationToken);

            if (change is null)
                return OrderErrors.InsufficientStock(line.ProductDescription);

            var movement = StockMovement.CreateOrderExit(
                distributorId, line.ProductId, line.Quantity.Amount, change,
                order.Id, order.ConfirmedAtUtc!.Value, _currentUserContext.UserId);

            await _stockMovementRepository.AddAsync(movement, cancellationToken);
        }

        return Result.Success();
    }

    internal async Task<Result> ReverseForOrderAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        var distributorId = _currentUserContext.DistributorId;
        var exits = await _stockMovementRepository.GetByReferenceAsync(
            distributorId, StockMovementReferenceType.Order, order.Id.Value, cancellationToken);

        if (!OrderStockReconciliation.MatchesConfirmation(order, exits))
            return OrderErrors.StockReversalUnavailable();

        foreach (var exit in exits.OrderBy(exit => exit.ProductId.Value))
        {
            var change = await _stockRepository.TryIncreaseAsync(
                distributorId, exit.ProductId, Quantity.Create(exit.Quantity, exit.SaleUnit), cancellationToken);

            if (change is null)
                return OrderErrors.StockNotFound(order.FindLine(exit.ProductId)!.ProductDescription);

            var movement = StockMovement.CreateOrderReversal(
                exit, change, order.CancellationReason!, order.CancelledAtUtc!.Value, _currentUserContext.UserId);

            await _stockMovementRepository.AddAsync(movement, cancellationToken);
        }

        return Result.Success();
    }
}
