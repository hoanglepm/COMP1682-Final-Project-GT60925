# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY SecurePR.sln .
COPY src/SecurePR.Core/SecurePR.Core.csproj src/SecurePR.Core/
COPY src/SecurePR.Infrastructure/SecurePR.Infrastructure.csproj src/SecurePR.Infrastructure/
COPY src/SecurePR.Application/SecurePR.Application.csproj src/SecurePR.Application/
COPY src/SecurePR.Api/SecurePR.Api.csproj src/SecurePR.Api/
COPY tests/SecurePR.Tests/SecurePR.Tests.csproj tests/SecurePR.Tests/

RUN dotnet restore SecurePR.sln

COPY src/ src/
COPY tests/ tests/

RUN dotnet publish src/SecurePR.Api/SecurePR.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0-slim AS runtime
WORKDIR /app

RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser

COPY --from=build /app/publish .

RUN chown -R appuser:appgroup /app
USER appuser

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

HEALTHCHECK --interval=30s --timeout=10s --start-period=15s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "SecurePR.Api.dll"]
