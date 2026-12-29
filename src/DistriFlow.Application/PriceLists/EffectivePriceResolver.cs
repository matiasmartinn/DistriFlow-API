using DistriFlow.Application.Common.Results;
using DistriFlow.Application.Common.Security;
using DistriFlow.Application.DistributorConfigurations;
using DistriFlow.Domain.Customers;
using DistriFlow.Domain.DistributorConfigurations;
using DistriFlow.Domain.Orders.Services;
using DistriFlow.Domain.Orders.ValueObjects;
using DistriFlow.Domain.PriceLists;
using DistriFlow.Domain.Products;

namespace DistriFlow.Application.PriceLists;

public sealed class EffectivePriceResolver(
    IPriceListRepository priceListRepository,
    IDistributorConfigurationRepository configurationRepository,
    ICurrentUserContext currentUserContext)
{
    internal async Task<Result<OrderLinePrice>> ResolveAsync(
        Customer customer,
        Product product,
        CancellationToken cancellationToken)
    {
        PriceList? priceList = null;
        if (customer.PriceListId.HasValue)
        {
            priceList = await priceListRepository.GetEffectiveBySeriesIdAsync(
                currentUserContext.DistributorId,
                customer.PriceListId.Value,
                DateTime.UtcNow,
                cancellationToken);
        }

        var configuration = await configurationRepository.GetByDistributorIdAsync(
            currentUserContext.DistributorId,
            cancellationToken);

        if (configuration is null)
            return ConfigurationErrors.NotFound();

        return OrderLinePricing.Resolve(
            priceList,
            configuration.PriceFallbackPolicy,
            product);
    }
}
