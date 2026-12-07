
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore dependencies
COPY ["AutoCare.csproj", "./"]
RUN dotnet restore "AutoCare.csproj"

# Copy and publish application
COPY . .
RUN dotnet publish "AutoCare.csproj" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 10000

# Use Render's PORT environment variable
ENTRYPOINT ["sh", "-c", "dotnet AutoCare.dll --urls http://0.0.0.0:${PORT:-10000}"]
