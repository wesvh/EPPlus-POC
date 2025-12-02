using ExcelRunner.Domain.Models;

namespace ExcelRunner.Application.Contracts;

public interface IExcelTemplateEngine
{
    Task<ExcelExecutionResult> ExecuteAsync(
        IDictionary<string, object?> inputs,
        bool includeDetail,
        CancellationToken cancellationToken);
}
