using ExcelRunner.Application.Dtos;
using ExcelRunner.Domain.Models;

namespace ExcelRunner.Application.Contracts;

public interface ITemplateRunner
{
    Task<ExcelExecutionResult> RunAsync(RunRequestDto request, CancellationToken cancellationToken);
}
