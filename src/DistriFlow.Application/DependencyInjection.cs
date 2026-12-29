using DistriFlow.Application.Auth;
using DistriFlow.Application.Customers;
using DistriFlow.Application.Distributors;
using DistriFlow.Application.DistributorConfigurations;
using DistriFlow.Application.Orders.Commands;
using DistriFlow.Application.Orders.Queries;
using DistriFlow.Application.PriceLists;
using DistriFlow.Application.Products;
using DistriFlow.Application.Stocks;
using DistriFlow.Application.Users;
using Microsoft.Extensions.DependencyInjection;

namespace DistriFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IDistributorService, DistributorService>();
        services.AddScoped<
            IDistributorConfigurationService,
            DistributorConfigurationService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOrderDraftService, OrderDraftService>();
        services.AddScoped<IOrderLifecycleService, OrderLifecycleService>();
        services.AddScoped<OrderIdempotency>();
        services.AddScoped<IOrderQueryService, OrderQueryService>();
        services.AddScoped<EffectivePriceResolver>();
        services.AddScoped<IPriceListService, PriceListService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<StockOperations>();
        services.AddScoped<IStockService, StockService>();
        services.AddScoped<IUserService, UserService>();

        return services;
    }
}
