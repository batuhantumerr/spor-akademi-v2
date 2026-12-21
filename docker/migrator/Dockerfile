# syntax=docker/dockerfile:1
# Migrator image (ADR-0011): a self-contained efbundle plus the SQL script from the same build.
# Connection comes from ConnectionStrings__Migrator at run time.
FROM mcr.microsoft.com/dotnet/sdk:10.0.405-noble@sha256:75e4e163eab3277548a21815b44d3ac4aef3ecfd86150ab7543ba9074555dc2e AS build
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

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0.16-noble-chiseled@sha256:60f122b04983d628ade272415da828786a987d929162c9e73c7e7baf6a8c2871
WORKDIR /migrator
COPY --from=build /out/ ./
USER $APP_UID
ENTRYPOINT ["/migrator/efbundle"]
