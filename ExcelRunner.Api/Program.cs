using ExcelRunner.Application.Dtos;
using ExcelRunner.Application.Extensions;
using ExcelRunner.Domain.Configuration;
using ExcelRunner.Infrastructure.Extensions;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ExcelTemplateSettings>(
    builder.Configuration.GetSection(ExcelTemplateSettings.SectionName));

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .SelectMany(kvp => kvp.Value?.Errors.Select(e => new FieldErrorDto
            {
                Field = kvp.Key,
                Message = e.ErrorMessage
            }) ?? Enumerable.Empty<FieldErrorDto>())
            .ToList();

        return new BadRequestObjectResult(ApiResponse<object>.Fail(errors, "Payload invalido"));
    };
});

builder.Services.AddApplicationLayer();
builder.Services.AddExcelInfrastructure();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
