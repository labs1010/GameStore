namespace Orders.Domain;

public enum OrderStatus { Draft, Submitted, Paid, Completed, Cancelled }

public abstract class AuditRecord
{
    public long Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public bool IsDeleted { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public class Customer : AuditRecord
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
}

public class Order : AuditRecord
{
    public long CustomerId { get; set; }
    public OrderStatus Status { get; set; }
    public DateTime OrderDate { get; set; }
    public OrderDetail? Details { get; set; }
    public List<OrderItem> Items { get; set; } = [];
    public List<OrderStatusHistory> History { get; set; } = [];
}

public class OrderDetail
{
    public long OrderId { get; set; }
    public string ContactEmail { get; set; } = "";
    public string? Comment { get; set; }
}

public class OrderItem
{
    public long OrderId { get; set; }
    public long GameId { get; set; }
    public string GameName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}

public class GameSnapshot
{
    public long GameId { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public byte[] SourceVersion { get; set; } = [];
    public bool IsDeleted { get; set; }
}

public class OrderStatusHistory
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public OrderStatus OldStatus { get; set; }
    public OrderStatus NewStatus { get; set; }
    public DateTime ChangedAt { get; set; }
    public string ChangedBy { get; set; } = "";
}
