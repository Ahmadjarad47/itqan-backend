using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Programs.Common;

internal static class ProgramMapping
{
    public static ProgramResponse ToResponse(this Program program) =>
        new(program.Id, program.Code, program.Name, program.Description, program.Version);
}
