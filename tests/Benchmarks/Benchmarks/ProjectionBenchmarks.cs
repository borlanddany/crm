using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using CRM.Application.Mapping;
using CRM.Application.Models;
using CRM.Domain.Entities;
using CRM.Domain.Enums;

namespace CRM.Benchmarks.Benchmarks;

/// <summary>
/// Measures Mapperly's generated <c>IQueryable</c> <c>Select()</c> projection over
/// in-memory LINQ sequences — purely evaluates the compile-time expression tree.
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class ProjectionBenchmarks
{
    private IQueryable<Client>        _clients100    = null!;
    private IQueryable<Client>        _clients1000   = null!;
    private IQueryable<SupportTicket> _tickets100    = null!;
    private IQueryable<SupportTicket> _tickets1000   = null!;
    private IQueryable<Employee>      _employees100  = null!;
    private IQueryable<Department>    _departments20 = null!;
    private IQueryable<Product>       _products100   = null!;

    [GlobalSetup]
    public void Setup()
    {
        _clients100    = Enumerable.Range(1, 100) .Select(MakeClient).AsQueryable();
        _clients1000   = Enumerable.Range(1, 1000).Select(MakeClient).AsQueryable();
        _tickets100    = Enumerable.Range(1, 100) .Select(MakeTicket).AsQueryable();
        _tickets1000   = Enumerable.Range(1, 1000).Select(MakeTicket).AsQueryable();
        _employees100  = Enumerable.Range(1, 100) .Select(MakeEmployee).AsQueryable();
        _departments20 = Enumerable.Range(1, 20)  .Select(MakeDepartment).AsQueryable();
        _products100   = Enumerable.Range(1, 100) .Select(MakeProduct).AsQueryable();
    }

    private static Client MakeClient(int i) => new()
    {
        Id           = i,
        Name         = $"Client {i}",
        Email        = $"c{i}@example.com",
        Phone        = i % 3 == 0 ? $"+1-555-{i:0000}" : null,
        Company      = i % 5 == 0 ? $"Corp {i}" : null,
        DepartmentId = (i % 5) + 1,
    };

    private static SupportTicket MakeTicket(int i) => new()
    {
        Id                   = i,
        ClientId             = (i % 100) + 1,
        ProductId            = i % 7 == 0 ? null : (i % 50) + 1,
        Subject              = $"Ticket {i}",
        Description          = $"Description for ticket {i}",
        Status               = (TicketStatus)(i % 3),
        AssignedToEmployeeId = i % 4 == 0 ? null : (i % 20) + 1,
    };

    private static Employee MakeEmployee(int i) => new()
    {
        Id           = i,
        Name         = $"Employee {i}",
        Email        = $"e{i}@crm.local",
        DepartmentId = (i % 5) + 1,
        Role         = i % 2 == 0 ? "Developer" : "Manager",
    };

    private static Department MakeDepartment(int i) => new()
    {
        Id   = i,
        Name = $"Department {i}",
    };

    private static Product MakeProduct(int i) => new()
    {
        Id          = i,
        Name        = $"Product {i}",
        Sku         = $"SKU-{i:0000}",
        OwnerClientId = (i % 100) + 1,
    };

    [Benchmark] public List<ClientModel>       Client_Project_100()      => _clients100.ProjectToClientModels().ToList();
    [Benchmark] public List<ClientModel>       Client_Project_1000()     => _clients1000.ProjectToClientModels().ToList();
    [Benchmark] public List<SupportTicketModel> Ticket_Project_100()     => _tickets100.ProjectToTicketModels().ToList();
    [Benchmark] public List<SupportTicketModel> Ticket_Project_1000()    => _tickets1000.ProjectToTicketModels().ToList();
    [Benchmark] public List<EmployeeModel>     Employee_Project_100()    => _employees100.ProjectToEmployeeModels().ToList();
    [Benchmark] public List<DepartmentModel>   Department_Project_20()   => _departments20.ProjectToDepartmentModels().ToList();
    [Benchmark] public List<ProductModel>      Product_Project_100()     => _products100.ProjectToProductModels().ToList();
}
