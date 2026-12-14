# syntax=docker/dockerfile:1
# Migrator image (ADR-0011): a self-contained efbundle plus the SQL script from the same build.
# Connection comes from ConnectionStrings__Migrator at run time.
FROM mcr.microsoft.com/dotnet/sdk:10.0.405-noble@sha256:aff8e56307cc2389d1b07d60a2d9512402361d445be6e24630e1edf89ae50bcd AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY .config/ .config/
COPY src/Directory.Build.props src/
COPY src/SporAkademi.Domain/SporAkademi.Domain.csproj src/SporAkademi.Domain/packages.lock.json src/SporAkademi.Domain/
COPY src/SporAkademi.Application/SporAkademi.Application.csproj src/SporAkademi.Application/packages.lock.json src/SporAkademi.Application/
COPY src/SporAkademi.Infrastructure/SporAkademi.Infrastructure.csproj src/SporAkademi.Infrastructure/packages.lock.json src/SporAkademi.Infrastructure/
RUN dotnet tool restore && dotnet restore src/SporAkademi.Infrastructure/SporAkademi.Infrastructure.csproj --locked-mode -r linux-x64
COPY src/SporAkademi.Domain/ src/SporAkademi.Domain/
COPY src/SporAkademi.Application/ src/SporAkademi.Application/
COPY src/SporAkademi.Infrastructure/ src/SporAkademi.Infrastructure/
RUN dotnet tool run dotnet-ef migrations bundle --project src/SporAkademi.Infrastructure --startup-project src/SporAkademi.Infrastructure \
      --self-contained -r linux-x64 -o /out/efbundle \
 && dotnet tool run dotnet-ef migrations script --idempotent --project src/SporAkademi.Infrastructure --startup-project src/SporAkademi.Infrastructure \
      --no-build -o /out/migrations.sql

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0.16-noble-chiseled@sha256:2a1a9082e490c69c4b0700970a78f1a1435eedaa3671fb2046b788046690485a
WORKDIR /migrator
COPY --from=build /out/ ./
USER $APP_UID
ENTRYPOINT ["/migrator/efbundle"]
