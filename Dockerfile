FROM node:22.22.0-bookworm-slim AS frontend
WORKDIR /work/frontend
COPY frontend/package*.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0.404 AS backend
WORKDIR /work
COPY global.json Directory.Build.props Lexora.slnx ./
COPY src/Lexora.Domain/*.csproj src/Lexora.Domain/packages.lock.json src/Lexora.Domain/
COPY src/Lexora.Application/*.csproj src/Lexora.Application/packages.lock.json src/Lexora.Application/
COPY src/Lexora.Infrastructure/*.csproj src/Lexora.Infrastructure/packages.lock.json src/Lexora.Infrastructure/
COPY src/Lexora.Api/*.csproj src/Lexora.Api/packages.lock.json src/Lexora.Api/
COPY tests/Lexora.Tests/*.csproj tests/Lexora.Tests/packages.lock.json tests/Lexora.Tests/
RUN dotnet restore Lexora.slnx --locked-mode
COPY src/ src/
COPY tests/ tests/
RUN dotnet build Lexora.slnx -c Release --no-restore

FROM backend AS checks
COPY .config/ .config/
RUN dotnet tool restore
ENTRYPOINT ["dotnet", "test", "Lexora.slnx", "-c", "Release", "--no-build"]

FROM backend AS publish
RUN dotnet publish src/Lexora.Api -c Release -o /out --no-build

FROM mcr.microsoft.com/dotnet/aspnet:10.0.15 AS workspace
WORKDIR /app
COPY --from=publish /out .
COPY --from=frontend /work/frontend/dist/ wwwroot/
RUN mkdir -p /var/lib/lexora/keys /var/lib/lexora/files && chown -R app:app /var/lib/lexora
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Lexora.Api.dll"]
