# ERP101 API image. Build context = repository root.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first (cached until a project file or package version changes).
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Erp101.Domain/Erp101.Domain.csproj src/Erp101.Domain/
COPY src/Erp101.Application/Erp101.Application.csproj src/Erp101.Application/
COPY src/Erp101.Infrastructure/Erp101.Infrastructure.csproj src/Erp101.Infrastructure/
COPY src/Erp101.Api/Erp101.Api.csproj src/Erp101.Api/
RUN dotnet restore src/Erp101.Api/Erp101.Api.csproj

COPY src/ src/
RUN dotnet publish src/Erp101.Api/Erp101.Api.csproj -c Release --no-restore -o /app

# Full (non-alpine) runtime image: it ships ICU, needed for Arabic culture (InvariantGlobalization=false).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Erp101.Api.dll"]
