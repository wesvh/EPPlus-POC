# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["ExcelRunner.Api/ExcelRunner.Api.csproj", "ExcelRunner.Api/"]
COPY ["ExcelRunner.Application/ExcelRunner.Application.csproj", "ExcelRunner.Application/"]
COPY ["ExcelRunner.Infrastructure/ExcelRunner.Infrastructure.csproj", "ExcelRunner.Infrastructure/"]
COPY ["ExcelRunner.Domain/ExcelRunner.Domain.csproj", "ExcelRunner.Domain/"]
RUN dotnet restore "ExcelRunner.Api/ExcelRunner.Api.csproj"

COPY . .
WORKDIR "/src/ExcelRunner.Api"
RUN dotnet build "ExcelRunner.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ExcelRunner.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ExcelRunner.Api.dll"]
