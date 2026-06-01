using CRM.Application.DTOs;
using CRM.Application.Models;
using CRM.Domain.Entities;
using Riok.Mapperly.Abstractions;

namespace CRM.Application.Mapping;

[Mapper]
public static partial class CrmMapper
{
    // ── Entity → Model ────────────────────────────────────────────────────────
    // Navigation properties are intentionally excluded from flat Models.
    // Mapperly uses these object-mapping methods to configure IQueryable projections.

    [MapperIgnoreSource(nameof(Client.Department))]
    [MapperIgnoreSource(nameof(Client.Products))]
    [MapperIgnoreSource(nameof(Client.SupportTickets))]
    public static partial ClientModel ToModel(this Client entity);

    [MapperIgnoreSource(nameof(Product.OwnerClient))]
    [MapperIgnoreSource(nameof(Product.SupportTickets))]
    public static partial ProductModel ToModel(this Product entity);

    [MapperIgnoreSource(nameof(Employee.Department))]
    [MapperIgnoreSource(nameof(Employee.AssignedTickets))]
    public static partial EmployeeModel ToModel(this Employee entity);

    [MapperIgnoreSource(nameof(Department.Employees))]
    [MapperIgnoreSource(nameof(Department.Clients))]
    public static partial DepartmentModel ToModel(this Department entity);

    [MapperIgnoreSource(nameof(SupportTicket.Client))]
    [MapperIgnoreSource(nameof(SupportTicket.Product))]
    [MapperIgnoreSource(nameof(SupportTicket.AssignedToEmployee))]
    public static partial SupportTicketModel ToModel(this SupportTicket entity);

    // ── Model → Entity ────────────────────────────────────────────────────────

    [MapperIgnoreTarget(nameof(Client.Department))]
    [MapperIgnoreTarget(nameof(Client.Products))]
    [MapperIgnoreTarget(nameof(Client.SupportTickets))]
    public static partial Client ToEntity(this ClientModel model);

    [MapperIgnoreTarget(nameof(SupportTicket.Client))]
    [MapperIgnoreTarget(nameof(SupportTicket.Product))]
    [MapperIgnoreTarget(nameof(SupportTicket.AssignedToEmployee))]
    public static partial SupportTicket ToEntity(this SupportTicketModel model);

    // ── Model → DTO ───────────────────────────────────────────────────────────

    public static partial SupportTicketDto ToDto(this SupportTicketModel model);

    // ── IQueryable projections — EF Core translates to SQL ───────────────────
    // Configuration is inherited from the corresponding ToModel() methods above.

    public static partial IQueryable<ClientModel>        ProjectToClientModels(this IQueryable<Client> q);
    public static partial IQueryable<ProductModel>       ProjectToProductModels(this IQueryable<Product> q);
    public static partial IQueryable<EmployeeModel>      ProjectToEmployeeModels(this IQueryable<Employee> q);
    public static partial IQueryable<DepartmentModel>    ProjectToDepartmentModels(this IQueryable<Department> q);
    public static partial IQueryable<SupportTicketModel> ProjectToTicketModels(this IQueryable<SupportTicket> q);

    public static partial IQueryable<ClientDto>        ProjectToClientDtos(this IQueryable<ClientModel> q);
    public static partial IQueryable<ProductDto>       ProjectToProductDtos(this IQueryable<ProductModel> q);
    public static partial IQueryable<EmployeeDto>      ProjectToEmployeeDtos(this IQueryable<EmployeeModel> q);
    public static partial IQueryable<DepartmentDto>    ProjectToDepartmentDtos(this IQueryable<DepartmentModel> q);
    public static partial IQueryable<SupportTicketDto> ProjectToTicketDtos(this IQueryable<SupportTicketModel> q);
}
