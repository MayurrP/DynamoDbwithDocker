# ---- Build Stage ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project file and restore packages
COPY RegionpocApi.csproj .
RUN dotnet restore

# Copy rest of the source code
COPY . .

# Publish the application in Release mode
RUN dotnet publish RegionpocApi.csproj -c Release -o /app/publish

# ---- Runtime Stage ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Copy published output from the build stage
COPY --from=build /app/publish .

# Expose port 8080 (ASP.NET Core default in containers)
EXPOSE 8080

ENTRYPOINT ["dotnet", "RegionpocApi.dll"]
