# syntax=docker/dockerfile:1
# Build:    docker build -t starter-api .
# Migrate:  docker run --rm --env-file .env starter-api migrate      (once per version, before it starts)
# Run:      docker run --rm -p 127.0.0.1:8080:8080 --env-file .env starter-api
# The settings are in .env.example. A missing signing key stops the start before anything touches the database.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app
# The project files alone first: the packages are downloaded again only when one of these changes.
COPY global.json nuget.config Directory.Build.props Directory.Packages.props ./
COPY src/Starter.Domain/*.csproj src/Starter.Domain/
COPY src/Starter.Application/*.csproj src/Starter.Application/
COPY src/Starter.Infrastructure/*.csproj src/Starter.Infrastructure/
COPY src/Starter.Api/*.csproj src/Starter.Api/
RUN dotnet restore src/Starter.Api
COPY .editorconfig ./
COPY src/ src/
RUN dotnet publish src/Starter.Api -c Release --no-restore -o /out

# The full image, not "chiseled" or "alpine": those come without the time zones and languages the API needs.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out ./
# The local containers' passwords are of no use in an image.
RUN rm -f appsettings.Development.json
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Starter.Api.dll"]
