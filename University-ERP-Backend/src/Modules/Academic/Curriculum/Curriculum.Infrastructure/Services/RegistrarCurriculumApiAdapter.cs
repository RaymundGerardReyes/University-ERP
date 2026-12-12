namespace Curriculum.Infrastructure.Services;

using Contracts.PublicApiContracts.Academic;
using Curriculum.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed class RegistrarCurriculumApiAdapter(CurriculumDbContext dbContext) : IRegistrarCurriculumApi
{
    public async Task<DegreeProgramDto> GetDegreeProgramAsync(
        string programCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(programCode))
        {
            throw new ArgumentException("Program code is required.", nameof(programCode));
        }

        var normalized = programCode.Trim().ToUpperInvariant();
        var program = await dbContext.AcademicPrograms
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code.ToUpper() == normalized, cancellationToken);

        if (program is null)
        {
            throw new KeyNotFoundException($"Degree program '{programCode}' was not found.");
        }

        return new DegreeProgramDto(
            program.Code,
            program.Name,
            program.College,
            program.TotalUnits,
            program.IsActive);
    }

    public async Task<IReadOnlyCollection<DegreeProgramDto>> GetAllActiveProgramsAsync(
        CancellationToken cancellationToken = default)
    {
        var programs = await dbContext.AcademicPrograms
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Code)
            .ToListAsync(cancellationToken);

        return programs
            .Select(p => new DegreeProgramDto(
                p.Code,
                p.Name,
                p.College,
                p.TotalUnits,
                p.IsActive))
            .ToList();
    }
}
