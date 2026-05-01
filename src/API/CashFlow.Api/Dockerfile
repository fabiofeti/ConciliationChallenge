FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["src/API/CashFlow.Api/CashFlow.Api.csproj", "src/API/CashFlow.Api/"]
COPY ["src/Common/CashFlow.Common.Domain/CashFlow.Common.Domain.csproj", "src/Common/CashFlow.Common.Domain/"]
COPY ["src/Common/CashFlow.Common.Application/CashFlow.Common.Application.csproj", "src/Common/CashFlow.Common.Application/"]
COPY ["src/Common/CashFlow.Common.Infrastructure/CashFlow.Common.Infrastructure.csproj", "src/Common/CashFlow.Common.Infrastructure/"]
COPY ["src/Common/CashFlow.Common.Presentation/CashFlow.Common.Presentation.csproj", "src/Common/CashFlow.Common.Presentation/"]
COPY ["src/Modules/Transactions/CashFlow.Modules.Transactions.Domain/CashFlow.Modules.Transactions.Domain.csproj", "src/Modules/Transactions/CashFlow.Modules.Transactions.Domain/"]
COPY ["src/Modules/Transactions/CashFlow.Modules.Transactions.Application/CashFlow.Modules.Transactions.Application.csproj", "src/Modules/Transactions/CashFlow.Modules.Transactions.Application/"]
COPY ["src/Modules/Transactions/CashFlow.Modules.Transactions.Infrastructure/CashFlow.Modules.Transactions.Infrastructure.csproj", "src/Modules/Transactions/CashFlow.Modules.Transactions.Infrastructure/"]
COPY ["src/Modules/Transactions/CashFlow.Modules.Transactions.Presentation/CashFlow.Modules.Transactions.Presentation.csproj", "src/Modules/Transactions/CashFlow.Modules.Transactions.Presentation/"]
COPY ["src/Modules/Transactions/CashFlow.Modules.Transactions.IntegrationEvents/CashFlow.Modules.Transactions.IntegrationEvents.csproj", "src/Modules/Transactions/CashFlow.Modules.Transactions.IntegrationEvents/"]
COPY ["src/Modules/Consolidation/CashFlow.Modules.Consolidation.Domain/CashFlow.Modules.Consolidation.Domain.csproj", "src/Modules/Consolidation/CashFlow.Modules.Consolidation.Domain/"]
COPY ["src/Modules/Consolidation/CashFlow.Modules.Consolidation.Application/CashFlow.Modules.Consolidation.Application.csproj", "src/Modules/Consolidation/CashFlow.Modules.Consolidation.Application/"]
COPY ["src/Modules/Consolidation/CashFlow.Modules.Consolidation.Infrastructure/CashFlow.Modules.Consolidation.Infrastructure.csproj", "src/Modules/Consolidation/CashFlow.Modules.Consolidation.Infrastructure/"]
COPY ["src/Modules/Consolidation/CashFlow.Modules.Consolidation.Presentation/CashFlow.Modules.Consolidation.Presentation.csproj", "src/Modules/Consolidation/CashFlow.Modules.Consolidation.Presentation/"]

RUN dotnet restore "src/API/CashFlow.Api/CashFlow.Api.csproj"

COPY . .

RUN dotnet build "src/API/CashFlow.Api/CashFlow.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "src/API/CashFlow.Api/CashFlow.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CashFlow.Api.dll"]
