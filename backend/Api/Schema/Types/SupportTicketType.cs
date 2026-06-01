using CRM.Application.DTOs;
using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using HotChocolate.Types;
using Microsoft.EntityFrameworkCore;

namespace CRM.Api.Schema.Types;

public sealed class SupportTicketType : ObjectType<SupportTicketDto>
{
    protected override void Configure(IObjectTypeDescriptor<SupportTicketDto> descriptor)
    {
        descriptor.Field("client")
            .Type<ObjectType<ClientDto>>()
            .Resolve(async ctx =>
            {
                var clientId = ctx.Parent<SupportTicketDto>().ClientId;
                var repo = ctx.Service<IClientRepository>();
                return await repo.GetAll()
                    .Where(c => c.Id == clientId)
                    .ProjectToClientDtos()
                    .FirstOrDefaultAsync(ctx.RequestAborted);
            });

        descriptor.Field("product")
            .Type<ObjectType<ProductDto>>()
            .Resolve(async ctx =>
            {
                var productId = ctx.Parent<SupportTicketDto>().ProductId;
                if (productId is null) return null;
                var repo = ctx.Service<IProductRepository>();
                return await repo.GetAll()
                    .Where(p => p.Id == productId)
                    .ProjectToProductDtos()
                    .FirstOrDefaultAsync(ctx.RequestAborted);
            });

        descriptor.Field("assignedTo")
            .Type<ObjectType<EmployeeDto>>()
            .Resolve(async ctx =>
            {
                var employeeId = ctx.Parent<SupportTicketDto>().AssignedToEmployeeId;
                if (employeeId is null) return null;
                var repo = ctx.Service<IEmployeeRepository>();
                return await repo.GetAll()
                    .Where(e => e.Id == employeeId)
                    .ProjectToEmployeeDtos()
                    .FirstOrDefaultAsync(ctx.RequestAborted);
            });
    }
}
