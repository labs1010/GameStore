using AutoMapper;
using Orders.Domain;
using Orders.Dal;

namespace Orders.Bll;

public interface ICustomerService
{
    Task<CustomerDto> GetAsync(long id, CancellationToken ct);
    Task<List<CustomerDto>> AllAsync(CancellationToken ct);
    Task<CustomerDto> CreateAsync(CreateCustomerDto dto, CancellationToken ct);
    Task UpdateAsync(long id, UpdateCustomerDto dto, CancellationToken ct);
    Task DeleteAsync(long id, VersionDto dto, CancellationToken ct);
}
public sealed class CustomerService(IUnitOfWork work, IMapper mapper) : ICustomerService
{
    private async Task<Customer> FindAsync(long id, CancellationToken ct) =>
        await work.Customers.GetByIdAsync(id, ct) ?? throw new NotFoundException("Покупця не знайдено.");
    private async Task CheckEmailAsync(string email, long? owner, CancellationToken ct)
    {
        var found = await work.Customers.FindByEmailAsync(email, ct);
        if (found is not null && found.Id != owner) throw new BusinessConflictException("Пошта вже зайнята.");
    }
    public async Task<CustomerDto> GetAsync(long id, CancellationToken ct) =>
        mapper.Map<CustomerDto>(await FindAsync(id, ct));
    public async Task<List<CustomerDto>> AllAsync(CancellationToken ct) =>
        mapper.Map<List<CustomerDto>>(await work.Customers.GetAllAsync(ct));
    public async Task<CustomerDto> CreateAsync(CreateCustomerDto dto, CancellationToken ct)
    {
        await CheckEmailAsync(dto.Email, null, ct);
        var id = await work.Customers.AddAsync(dto.FullName, dto.Email, ct);
        return await GetAsync(id, ct);
    }
    public async Task UpdateAsync(long id, UpdateCustomerDto dto, CancellationToken ct)
    {
        await FindAsync(id, ct);
        await CheckEmailAsync(dto.Email, id, ct);
        await ChangeAsync(id, dto.RowVersion, dto.FullName, dto.Email, false, ct);
    }
    public async Task DeleteAsync(long id, VersionDto dto, CancellationToken ct)
    {
        var customer = await FindAsync(id, ct);
        await ChangeAsync(id, dto.RowVersion, customer.FullName, customer.Email, true, ct);
    }
    private async Task ChangeAsync(long id, byte[] version, string name, string email, bool delete, CancellationToken ct)
    {
        if (!await work.Customers.ChangeAsync(id, version, name, email, delete, ct))
            throw new BusinessConflictException("Покупця вже змінено.");
    }
}
