using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using CRM.Application.Models;
using CRM.Domain.Entities;
using CRM.Domain.Enums;
using CRM.Persistence;
using CRM.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CRM.Benchmarks.Benchmarks;

/// <summary>
/// Measures repository read operations (GetAll, GetByIdAsync) over an EF Core InMemory database.
/// Write benchmarks (ExecuteUpdate/ExecuteDelete) are omitted — those EF bulk operations are
/// not supported by the InMemory provider.
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class RepositoryBenchmarks
{
    private DbContextOptions<AppDbContext> _options = null!;

    private ClientRepository     _clients     = null!;
    private TicketRepository     _tickets     = null!;
    private ProductRepository    _products    = null!;
    private EmployeeRepository   _employees   = null!;
    private DepartmentRepository _departments = null!;

    [GlobalSetup]
    public async Task Setup()
    {
        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"repo-bench-{Guid.NewGuid()}")
            .Options;

        await using (var db = new AppDbContext(_options))
        {
            db.Departments.AddRange(Enumerable.Range(1, 5).Select(i =>
                new Department { Id = i, Name = $"Dept {i}" }));

            db.Clients.AddRange(Enumerable.Range(1, 100).Select(i =>
                new Client { Id = i, Name = $"Client {i}", Email = $"c{i}@crm.local", DepartmentId = (i % 5) + 1 }));

            db.Employees.AddRange(Enumerable.Range(1, 20).Select(i =>
                new Employee { Id = i, Name = $"Emp {i}", Email = $"e{i}@crm.local", Role = "Developer", DepartmentId = (i % 5) + 1 }));

            db.Products.AddRange(Enumerable.Range(1, 50).Select(i =>
                new Product { Id = i, Name = $"Prod {i}", Sku = $"SKU-{i:0000}", OwnerClientId = (i % 100) + 1 }));

            db.SupportTickets.AddRange(Enumerable.Range(1, 200).Select(i =>
                new SupportTicket
                {
                    Id = i, ClientId = (i % 100) + 1, Subject = $"Ticket {i}",
                    Description = $"Description {i}", Status = (TicketStatus)(i % 3),
                    AssignedToEmployeeId = i % 5 == 0 ? null : (i % 20) + 1,
                }));

            await db.SaveChangesAsync();
        }

        _clients     = new ClientRepository(new AppDbContext(_options));
        _tickets     = new TicketRepository(new AppDbContext(_options));
        _products    = new ProductRepository(new AppDbContext(_options));
        _employees   = new EmployeeRepository(new AppDbContext(_options));
        _departments = new DepartmentRepository(new AppDbContext(_options));
    }

    // ── GetAll ────────────────────────────────────────────────────────────────

    [Benchmark]
    public List<ClientModel> Client_GetAll()
        => _clients.GetAll().ToList();

    [Benchmark]
    public List<SupportTicketModel> Ticket_GetAll()
        => _tickets.GetAll().ToList();

    [Benchmark]
    public List<ProductModel> Product_GetAll()
        => _products.GetAll().ToList();

    [Benchmark]
    public List<EmployeeModel> Employee_GetAll()
        => _employees.GetAll().ToList();

    [Benchmark]
    public List<DepartmentModel> Department_GetAll()
        => _departments.GetAll().ToList();

    // ── GetByIdAsync ──────────────────────────────────────────────────────────

    [Benchmark]
    public Task<ClientModel?> Client_GetById()
        => _clients.GetByIdAsync(50);

    [Benchmark]
    public Task<SupportTicketModel?> Ticket_GetById()
        => _tickets.GetByIdAsync(100);

    [Benchmark]
    public Task<ProductModel?> Product_GetById()
        => _products.GetByIdAsync(25);

    [Benchmark]
    public Task<EmployeeModel?> Employee_GetById()
        => _employees.GetByIdAsync(10);

    [Benchmark]
    public Task<DepartmentModel?> Department_GetById()
        => _departments.GetByIdAsync(3);
}
