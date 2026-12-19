FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY backend/FlowPilot.Domain/FlowPilot.Domain.csproj backend/FlowPilot.Domain/
COPY backend/FlowPilot.Infrastructure/FlowPilot.Infrastructure.csproj backend/FlowPilot.Infrastructure/
COPY backend/FlowPilot.Api/FlowPilot.Api.csproj backend/FlowPilot.Api/
RUN dotnet restore backend/FlowPilot.Api/FlowPilot.Api.csproj
COPY backend/ backend/
RUN dotnet publish backend/FlowPilot.Api/FlowPilot.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "FlowPilot.Api.dll"]
