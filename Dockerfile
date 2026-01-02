# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution file
COPY VaultGuard.sln ./

# Copy project files
COPY VaultGuard.Api/*.csproj ./VaultGuard.Api/
COPY VaultGuard.Domain/*.csproj ./VaultGuard.Domain/
COPY VaultGuard.Infrastructure/*.csproj ./VaultGuard.Infrastructure/
COPY VaultGuard.Services/*.csproj ./VaultGuard.Services/

# Restore dependencies
RUN dotnet restore VaultGuard.sln

# Copy all source code
COPY . .

# Build the application
WORKDIR /src/VaultGuard.Api
RUN dotnet build VaultGuard.Api.csproj -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish VaultGuard.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Create non-root user for security
RUN groupadd -r vaultguard && useradd -r -g vaultguard vaultguard

# Copy published application
COPY --from=publish /app/publish .

# Create logs directory and set permissions
RUN mkdir -p /app/logs && chown -R vaultguard:vaultguard /app

# Switch to non-root user
USER vaultguard

# Expose port
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=40s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Entry point
ENTRYPOINT ["dotnet", "VaultGuard.Api.dll"]
