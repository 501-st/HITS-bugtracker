FROM node:22-bookworm-slim AS frontend
WORKDIR /src/frontend
COPY frontend/package.json frontend/yarn.lock frontend/.yarnrc.yml ./
RUN corepack enable && yarn install --immutable
COPY frontend/ ./
RUN yarn build

FROM mcr.microsoft.com/dotnet/sdk:10.0.404 AS build
WORKDIR /src
COPY global.json ./
COPY BugTracker.Api/BugTracker.Api.csproj BugTracker.Api/
COPY BugTracker.Domain/BugTracker.Domain.csproj BugTracker.Domain/
COPY BugTracker.Persistence/BugTracker.Persistence.csproj BugTracker.Persistence/
RUN dotnet restore BugTracker.Api/BugTracker.Api.csproj
COPY BugTracker.Api/ BugTracker.Api/
COPY BugTracker.Domain/ BugTracker.Domain/
COPY BugTracker.Persistence/ BugTracker.Persistence/
RUN dotnet publish BugTracker.Api/BugTracker.Api.csproj -c Release --no-restore -o /app/publish -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
COPY --from=build /app/publish ./
COPY --from=frontend /src/frontend/dist/ ./wwwroot/
USER $APP_UID
ENTRYPOINT ["dotnet", "BugTracker.Api.dll"]