using CRM.Application.DTOs;
using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using HotChocolate.Types;
using Microsoft.EntityFrameworkCore;

namespace CRM.Api.Schema.Types;

public sealed class EmployeeType : ObjectType<EmployeeDto>
{
    protected override void Configure(IObjectTypeDescriptor<EmployeeDto> descriptor)
    {
        descriptor.Field("department")
            .Type<ObjectType<DepartmentDto>>()
            .Resolve(async ctx =>
            {
                var deptId = ctx.Parent<EmployeeDto>().DepartmentId;
                var repo = ctx.Service<IDepartmentRepository>();
                return await repo.GetAll()
                    .Where(d => d.Id == deptId)
                    .ProjectToDepartmentDtos()
                    .FirstOrDefaultAsync(ctx.RequestAborted);
            });

        descriptor.Field("assignedTickets")
            .Type<ListType<ObjectType<SupportTicketDto>>>()
            .Resolve(async ctx =>
            {
                var employeeId = ctx.Parent<EmployeeDto>().Id;
                var repo = ctx.Service<ITicketRepository>();
                return await repo.GetAll()
                    .Where(t => t.AssignedToEmployeeId == employeeId)
                    .ProjectToTicketDtos()
                    .ToListAsync(ctx.RequestAborted);
            });
    }
}
