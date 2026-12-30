FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY SignalHelpdesk.sln ./
COPY src/backend/SignalHelpdesk.Domain/SignalHelpdesk.Domain.csproj src/backend/SignalHelpdesk.Domain/
COPY src/backend/SignalHelpdesk.Application/SignalHelpdesk.Application.csproj src/backend/SignalHelpdesk.Application/
COPY src/backend/SignalHelpdesk.Infrastructure/SignalHelpdesk.Infrastructure.csproj src/backend/SignalHelpdesk.Infrastructure/
COPY src/backend/SignalHelpdesk.Api/SignalHelpdesk.Api.csproj src/backend/SignalHelpdesk.Api/

RUN dotnet restore src/backend/SignalHelpdesk.Api/SignalHelpdesk.Api.csproj

COPY src/backend/ src/backend/
RUN dotnet publish src/backend/SignalHelpdesk.Api/SignalHelpdesk.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
EXPOSE 8080

USER $APP_UID
COPY --from=build /app/publish .
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} exec dotnet SignalHelpdesk.Api.dll"]
