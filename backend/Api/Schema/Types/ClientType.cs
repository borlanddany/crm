using CRM.Application.DTOs;
using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using HotChocolate.Types;
using Microsoft.EntityFrameworkCore;

namespace CRM.Api.Schema.Types;

public sealed class ClientType : ObjectType<ClientDto>
{
    protected override void Configure(IObjectTypeDescriptor<ClientDto> descriptor)
    {
        descriptor.Field("department")
            .Type<ObjectType<DepartmentDto>>()
            .Resolve(async ctx =>
            {
                var deptId = ctx.Parent<ClientDto>().DepartmentId;
                var repo = ctx.Service<IDepartmentRepository>();
                return await repo.GetAll()
                    .Where(d => d.Id == deptId)
                    .ProjectToDepartmentDtos()
                    .FirstOrDefaultAsync(ctx.RequestAborted);
            });

        descriptor.Field("tickets")
            .Type<ListType<ObjectType<SupportTicketDto>>>()
            .Resolve(async ctx =>
            {
                var clientId = ctx.Parent<ClientDto>().Id;
                var repo = ctx.Service<ITicketRepository>();
                return await repo.GetAll()
                    .Where(t => t.ClientId == clientId)
                    .ProjectToTicketDtos()
                    .ToListAsync(ctx.RequestAborted);
            });
    }
}
