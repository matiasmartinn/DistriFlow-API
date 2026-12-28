# Glosario de DistriFlow

> El dominio se documenta en **español** (lenguaje del negocio). El código se escribe en **inglés**.
> Esta tabla es la fuente de verdad para traducir cada término del dominio a su nombre en código.
> No inventar nombres nuevos: si un concepto del dominio aparece acá, usar exactamente este nombre en inglés.

## Conceptos principales

| Dominio (ES)        | Código (EN)   | Notas |
|---------------------|---------------|-------|
| Distribuidora       | `Distributor` | Tenant. Raíz de aislamiento; todo cuelga de `DistributorId`. |
| Usuario             | `User`        | Opera el sistema dentro de una distribuidora. |
| Producto            | `Product`     | Ítem del catálogo de la distribuidora. |
| Lista de precios    | `PriceList`   | Precios por producto, reutilizable entre clientes. |
| Cliente (comercio)  | `Customer`    | Comercio al que se le vende. No es usuario del sistema. |
| Pedido              | `Order`       | Aggregate CORE. Toma y ciclo de vida del pedido. |
| Stock               | `Stock`       | Cantidad disponible de un producto en una distribuidora en un momento dado. |

## Entidades y objetos de valor

| Dominio (ES)         | Código (EN)     | Tipo | Notas |
|----------------------|-----------------|------|-------|
| Línea de pedido      | `OrderLine`     | Entidad interna de `Order` | No se accede fuera de su raíz. |
| Precio de producto   | `ProductPrice`  | Entidad/VO dentro de `PriceList` | productId + precio. |
| Datos de contacto    | `ContactInfo`   | Value Object | email, teléfono. |
| Dirección            | `Address`       | Value Object | street + `CityId` + zip code opcional; provincia derivada de ciudad. Opcional. |
| Unidad de venta      | `SaleUnit`      | Value Object | Una por producto; sin conversiones unidad↔bulto/caja en v1. |
| Precio / dinero      | `Money`         | Value Object | monto + (moneda futura). Precio ≥ 0. |
| Cantidad             | `Quantity`      | Value Object | cantidad + unidad. > 0 en líneas. |
| Código / SKU         | `Sku`           | Value Object | opcional, único por distribuidora. |

## Movimientos de stock

**Movimiento de stock** (`StockMovement`)

Registro de una variación del **Stock** de un producto, con su causa, cantidad, saldo anterior y saldo resultante. La creación de un producto con saldo cero queda fuera del registro. El primer ingreso de mercadería cuenta como movimiento.

Un **ajuste** es una corrección del saldo. También hay movimientos por ingreso de mercadería, salida al confirmar un pedido y reversión al cancelar un pedido confirmado.

## Roles y estados

| Dominio (ES)    | Código (EN)     | Notas |
|-----------------|-----------------|-------|
| Rol             | `Role`          | Value Object. |
| Administrador   | `Administrator` | Gestiona catálogo, precios, stock, usuarios y puede operar pedidos de su distribuidora. |
| Preventista     | `SalesRep`      | Toma y opera sus pedidos en el campo. |
| Estado de pedido| `OrderStatus`   | Value Object. |
| Borrador        | `Draft`         | Estado de `Order`. Único estado editable. |
| Confirmado      | `Confirmed`     | Pedido fijado con los precios capturados al agregar cada línea. |
| Cancelado       | `Cancelled`     | No se reabre ni modifica. |
| Activo          | `Active`        | Estado genérico. |
| Inactivo        | `Inactive`      | Estado genérico. |
| Discontinuado   | `Discontinued`  | Estado de `Product`. No se agrega a pedidos nuevos. |
| Suspendida      | `Suspended`     | Estado de `Distributor`. No puede operar. |

## Catálogos (geográficos)

| Dominio (ES) | Código (EN) | Notas |
|--------------|-------------|-------|
| Provincia    | `Province`  | Catálogo estático. |
| Ciudad / Localidad | `City` | Catálogo, pertenece a una provincia. |
