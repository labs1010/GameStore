namespace Catalog.Domain;
public abstract class AuditedEntity
{
    public long Id { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public string CreatedBy { get; private set; } = "catalog";
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;
    public string UpdatedBy { get; private set; } = "catalog";
    public bool IsDeleted { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    protected void Touch() { UpdatedAt = DateTime.UtcNow; UpdatedBy = "catalog"; }
    protected void EnsureActive() { if (IsDeleted) throw new DomainException("Entity is deleted."); }
    public void SoftDelete() { EnsureActive(); IsDeleted = true; Touch(); }
    protected static string ValidName(string name) => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 150
        ? name.Trim() : throw new DomainException("Name must contain 1–150 characters.");
}
