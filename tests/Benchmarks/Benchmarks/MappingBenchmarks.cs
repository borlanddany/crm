using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using CRM.Application.DTOs;
using CRM.Application.Mapping;
using CRM.Application.Models;
using CRM.Domain.Entities;
using CRM.Domain.Enums;

namespace CRM.Benchmarks.Benchmarks;

/// <summary>
/// Measures Mapperly source-generated mapping methods (compile-time static code, zero reflection).
/// Each benchmark is a single method call — measures per-invocation cost and allocation.
/// </summary>
[MemoryDiagnoser]
[RankColumn]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class MappingBenchmarks
{
    private Client _client = null!;
    private ClientModel _clientModel = null!;
    private SupportTicket _ticket = null!;
    private SupportTicketModel _ticketModel = null!;
    private Employee _employee = null!;
    private Department _department = null!;
    private Product _product = null!;

    [GlobalSetup]
    public void Setup()
    {
        _client = new Client
        {
            Id = 1, Name = "Acme Corp", Email = "acme@example.com",
            Phone = "+1-555-0001", Company = "Acme Corporation", DepartmentId = 2,
        };
        _clientModel = new ClientModel
        {
            Id = 1, Name = "Acme Corp", Email = "acme@example.com", DepartmentId = 2,
        };
        _ticket = new SupportTicket
        {
            Id = 1, ClientId = 1, ProductId = 2,
            Subject = "Login issue", Description = "Cannot log in",
            Status = TicketStatus.Open, AssignedToEmployeeId = 3,
        };
        _ticketModel = new SupportTicketModel
        {
            Id = 1, ClientId = 1, ProductId = 2,
            Subject = "Login issue", Description = "Cannot log in",
            Status = TicketStatus.Open,
        };
        _employee = new Employee
        {
            Id = 5, Name = "Alice Smith", Email = "alice@crm.local",
            DepartmentId = 1, Role = "Manager",
        };
        _department = new Department { Id = 1, Name = "Sales" };
        _product = new Product
        {
            Id = 3, Name = "CRM Pro", Sku = "CRM-001", OwnerClientId = 1,
        };
    }

    [Benchmark] public ClientModel        Client_ToModel()          => _client.ToModel();
    [Benchmark] public Client             ClientModel_ToEntity()    => _clientModel.ToEntity();
    [Benchmark] public SupportTicketModel Ticket_ToModel()          => _ticket.ToModel();
    [Benchmark] public SupportTicket      TicketModel_ToEntity()    => _ticketModel.ToEntity();
    [Benchmark] public SupportTicketDto   TicketModel_ToDto()       => _ticketModel.ToDto();
    [Benchmark] public EmployeeModel      Employee_ToModel()        => _employee.ToModel();
    [Benchmark] public DepartmentModel    Department_ToModel()      => _department.ToModel();
    [Benchmark] public ProductModel       Product_ToModel()         => _product.ToModel();
}
