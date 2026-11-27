using System.ComponentModel.DataAnnotations;
using Orders.Domain;

namespace Orders.Bll;

public class CreateCustomerDto
{
    [Required, StringLength(150)] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
}
public class VersionDto
{
    [Required, MinLength(8), MaxLength(8)] public byte[] RowVersion { get; set; } = [];
}
public sealed class UpdateCustomerDto : CreateCustomerDto
{
    [Required, MinLength(8), MaxLength(8)] public byte[] RowVersion { get; set; } = [];
}
public class CreateOrderItemDto
{
    [Range(1, long.MaxValue)] public long GameId { get; set; }
    [Range(1, int.MaxValue)] public int Quantity { get; set; }
}
public sealed class AddOrderItemDto : CreateOrderItemDto
{
    [Required, MinLength(8), MaxLength(8)] public byte[] RowVersion { get; set; } = [];
}
public sealed class CreateOrderDto
{
    [Range(1, long.MaxValue)] public long CustomerId { get; set; }
    [Required, MinLength(1)] public List<CreateOrderItemDto> Items { get; set; } = [];
}
public sealed class UpdateOrderDto : VersionDto
{
    [Required, EmailAddress, StringLength(254)] public string ContactEmail { get; set; } = "";
    [StringLength(500)] public string? Comment { get; set; }
}
public sealed class ChangeOrderStatusDto : VersionDto
{
    [Required] public OrderStatus? Status { get; set; }
}

public class CustomerDto
{
    public long Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public byte[] RowVersion { get; set; } = [];
}

public class OrderSummaryDto
{
    public long Id { get; set; }
    public long CustomerId { get; set; }
    public DateTime OrderDate { get; set; }
    public OrderStatus Status { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public class OrderDto : OrderSummaryDto
{
    public OrderDetailDto? Details { get; set; }
    public List<OrderItemDto> Items { get; set; } = [];
    public List<OrderStatusHistoryDto> History { get; set; } = [];
}

public class OrderDetailDto
{
    public long OrderId { get; set; }
    public string ContactEmail { get; set; } = "";
    public string? Comment { get; set; }
}

public class OrderItemDto
{
    public long OrderId { get; set; }
    public long GameId { get; set; }
    public string GameName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}

public class GameSnapshotDto
{
    public long GameId { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}

public class OrderStatusHistoryDto
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public OrderStatus OldStatus { get; set; }
    public OrderStatus NewStatus { get; set; }
    public DateTime ChangedAt { get; set; }
    public string ChangedBy { get; set; } = "";
}
