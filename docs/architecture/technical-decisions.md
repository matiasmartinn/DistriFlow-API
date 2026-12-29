# Technical decisions

See [technical foundations](technical-foundations.md) for dependencies, persistence and error handling. [Business decisions](../product/open-decisions.md) define product behavior.

- **Order access.** Pass the authenticated distributor to every repository lookup and apply owner filters before counting or paging. Return 404 for inaccessible orders and 409 for an inaccessible idempotent replay.
- **Inventory.** [StockOperations](../../src/DistriFlow.Application/Stocks/StockOperations.cs) pairs each balance change with a movement in the caller's transaction. A failure on any line must roll back the entire operation. Initial zero stock requires no movement.
- **Pricing.** [EffectivePriceResolver](../../src/DistriFlow.Application/PriceLists/EffectivePriceResolver.cs) loads the effective list and distributor policy for both customer quotes and draft lines. [OrderLinePricing](../../src/DistriFlow.Domain/Orders/Services/OrderLinePricing.cs) applies the configured fallback. Capture the price when adding the line and preserve it on confirmation.
- **Order dates.** [OrderCalendar](../../src/DistriFlow.Application/Orders/Queries/OrderCalendar.cs) uses the distributor's time zone. A local day includes its first valid instant and excludes the next day's start. Explicit UTC filters retain their inclusive upper bound.
- **Application structure.** Orders separate commands and queries within Application. Follow the nearest module for simpler services. Use explicit DTO mapping and keep business rules out of controllers.
