using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using HotChocolate;
using HotChocolate.Authorization;
using HotChocolate.Types;

namespace CRM.Api.Schema;

// Lambda resolvers bypass HotChocolate's reflection-based parameter inspection
// (ExtendedType.Members.FromMethod / ParameterInfoComparer), which uses
// MemberInfo.MetadataToken — unavailable in NativeAOT.
public sealed class QueryType : ObjectType
{
    protected override void Configure(IObjectTypeDescriptor descriptor)
    {
        descriptor.Name(OperationTypeNames.Query);

        // UseProjection() is intentionally omitted: HC's EF projection provider
        // looks up the root type in EF's IModel. DTOs are not EF entities, so it
        // throws before any SQL runs. Filtering and sorting push WHERE / ORDER BY
        // to the database via the IQueryable<DTO> chain without needing projection.
        descriptor.Field("clients")
            .Resolve(ctx => ctx.Service<IClientRepository>().GetAll().ProjectToClientDtos())
            .UseFiltering()
            .UseSorting()
            .Authorize();

        descriptor.Field("products")
            .Resolve(ctx => ctx.Service<IProductRepository>().GetAll().ProjectToProductDtos())
            .UseFiltering()
            .UseSorting()
            .Authorize();

        descriptor.Field("tickets")
            .Resolve(ctx => ctx.Service<ITicketRepository>().GetAll().ProjectToTicketDtos())
            .UseFiltering()
            .UseSorting()
            .Authorize();

        descriptor.Field("employees")
            .Resolve(ctx => ctx.Service<IEmployeeRepository>().GetAll().ProjectToEmployeeDtos())
            .UseFiltering()
            .UseSorting()
            .Authorize();

        descriptor.Field("departments")
            .Resolve(ctx => ctx.Service<IDepartmentRepository>().GetAll().ProjectToDepartmentDtos())
            .UseFiltering()
            .UseSorting()
            .Authorize();
    }
}
