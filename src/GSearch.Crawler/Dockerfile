# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files
COPY GSearch.sln ./
COPY src/GSearch.Crawler/GSearch.Crawler.csproj src/GSearch.Crawler/
COPY src/GSearch.Core/GSearch.Core.csproj src/GSearch.Core/

# Restore dependencies
RUN dotnet restore src/GSearch.Crawler/GSearch.Crawler.csproj

# Copy all source files
COPY src/GSearch.Crawler/ src/GSearch.Crawler/
COPY src/GSearch.Core/ src/GSearch.Core/

# Build the application
WORKDIR /src/src/GSearch.Crawler
RUN dotnet build GSearch.Crawler.csproj -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish GSearch.Crawler.csproj -c Release -o /app/publish /p:UseAppHost=false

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

ENTRYPOINT ["dotnet", "GSearch.Crawler.dll"]
