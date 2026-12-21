# syntax=docker/dockerfile:1
# Notifications worker image (P5-04, DEC-630): the API's base images and hardening (chiseled-extra for ICU + tzdata,
# non-root, digest-pinned); no demo seeder, no API code. Build from the repository root.
FROM mcr.microsoft.com/dotnet/sdk:10.0.405-noble@sha256:75e4e163eab3277548a21815b44d3ac4aef3ecfd86150ab7543ba9074555dc2e AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Directory.Build.props src/
COPY src/SporAkademi.Domain/SporAkademi.Domain.csproj src/SporAkademi.Domain/packages.lock.json src/SporAkademi.Domain/
COPY src/SporAkademi.Application/SporAkademi.Application.csproj src/SporAkademi.Application/packages.lock.json src/SporAkademi.Application/
COPY src/SporAkademi.Infrastructure/SporAkademi.Infrastructure.csproj src/SporAkademi.Infrastructure/packages.lock.json src/SporAkademi.Infrastructure/
COPY src/SporAkademi.Notifications/SporAkademi.Notifications.csproj src/SporAkademi.Notifications/packages.lock.json src/SporAkademi.Notifications/
RUN dotnet restore src/SporAkademi.Notifications/SporAkademi.Notifications.csproj --locked-mode -r linux-x64
COPY src/ src/
RUN dotnet publish src/SporAkademi.Notifications/SporAkademi.Notifications.csproj -c Release -r linux-x64 --self-contained false --no-restore -o /app

# Same runtime tag as the API image (keep the two in step: CVE fixes land in the shared framework).
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble-chiseled-extra@sha256:d423e62cc92855b5bfcd0ddde7d03d11731d5e689ec82f7e93a1756302a400a8
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "SporAkademi.Notifications.dll"]
