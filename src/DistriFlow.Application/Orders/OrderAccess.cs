using DistriFlow.Application.Common.Security;
using DistriFlow.Domain.Orders;
using DistriFlow.Domain.Users.ValueObjects;

namespace DistriFlow.Application.Orders;

internal static class OrderAccess
{
    internal static UserId? OwnerFilter(ICurrentUserContext user, Guid? requestedOwner = null)
    {
        if (user.Role != Role.Administrator)
            return user.UserId;

        return requestedOwner.HasValue ? UserId.From(requestedOwner.Value) : null;
    }

    internal static bool CanAccess(ICurrentUserContext user, Order order)
    {
        var owner = OwnerFilter(user);
        return order.DistributorId == user.DistributorId
            && (!owner.HasValue || order.SalesRepId == owner.Value);
    }
}
