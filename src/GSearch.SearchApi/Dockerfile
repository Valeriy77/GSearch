# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files
COPY GSearch.sln ./
COPY src/GSearch.SearchApi/GSearch.SearchApi.csproj src/GSearch.SearchApi/
COPY src/GSearch.Core/GSearch.Core.csproj src/GSearch.Core/

# Restore dependencies
RUN dotnet restore src/GSearch.SearchApi/GSearch.SearchApi.csproj

# Copy all source files
COPY src/GSearch.SearchApi/ src/GSearch.SearchApi/
COPY src/GSearch.Core/ src/GSearch.Core/

# Build the application
WORKDIR /src/src/GSearch.SearchApi
RUN dotnet build GSearch.SearchApi.csproj -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish GSearch.SearchApi.csproj -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Copy published files
COPY --from=publish /app/publish .

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "GSearch.SearchApi.dll"]
