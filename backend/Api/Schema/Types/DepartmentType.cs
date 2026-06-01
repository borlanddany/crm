using CRM.Application.DTOs;
using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using HotChocolate.Types;
using Microsoft.EntityFrameworkCore;

namespace CRM.Api.Schema.Types;

public sealed class DepartmentType : ObjectType<DepartmentDto>
{
    protected override void Configure(IObjectTypeDescriptor<DepartmentDto> descriptor)
    {
        descriptor.Field("employees")
            .Type<ListType<ObjectType<EmployeeDto>>>()
            .Resolve(async ctx =>
            {
                var deptId = ctx.Parent<DepartmentDto>().Id;
                var repo = ctx.Service<IEmployeeRepository>();
                return await repo.GetAll()
                    .Where(e => e.DepartmentId == deptId)
                    .ProjectToEmployeeDtos()
                    .ToListAsync(ctx.RequestAborted);
            });

        descriptor.Field("clients")
            .Type<ListType<ObjectType<ClientDto>>>()
            .Resolve(async ctx =>
            {
                var deptId = ctx.Parent<DepartmentDto>().Id;
                var repo = ctx.Service<IClientRepository>();
                return await repo.GetAll()
                    .Where(c => c.DepartmentId == deptId)
                    .ProjectToClientDtos()
                    .ToListAsync(ctx.RequestAborted);
            });
    }
}
