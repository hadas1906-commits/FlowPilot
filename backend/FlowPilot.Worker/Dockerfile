FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY backend/FlowPilot.Domain/FlowPilot.Domain.csproj backend/FlowPilot.Domain/
COPY backend/FlowPilot.Infrastructure/FlowPilot.Infrastructure.csproj backend/FlowPilot.Infrastructure/
COPY backend/FlowPilot.Worker/FlowPilot.Worker.csproj backend/FlowPilot.Worker/
RUN dotnet restore backend/FlowPilot.Worker/FlowPilot.Worker.csproj
COPY backend/ backend/
RUN dotnet publish backend/FlowPilot.Worker/FlowPilot.Worker.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:9.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "FlowPilot.Worker.dll"]
