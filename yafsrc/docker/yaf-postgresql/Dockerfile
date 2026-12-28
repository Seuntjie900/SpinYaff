#See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
WORKDIR /app
EXPOSE 89
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY ["ServiceStack/Directory.Build.props", "ServiceStack/"]
COPY ["SpinYaff/SpinYaff-PostgreSQL.csproj", "SpinYaff/"]

COPY ["SpinYaff-PostgreSQL.slnx", ""]
COPY ["SpinYaff.Core/SpinYaff.Core.csproj", "SpinYaff.Core/"]
COPY ["Tests/SpinYaff.Tests/SpinYaff.Tests.csproj", "Tests/SpinYaff.Tests/"]
COPY ["ServiceStack/ServiceStack.OrmLite/ServiceStack.OrmLite.Core.csproj", "ServiceStack/ServiceStack.OrmLite/"]
COPY ["SpinYaff.Configuration/SpinYaff.Configuration.csproj", "SpinYaff.Configuration/"]
COPY ["SpinYaff.Types/SpinYaff.Types.csproj", "SpinYaff.Types/"]
COPY ["SpinYaff.Data/SpinYaff.Data.Legacy/SpinYaff.Data.Legacy.csproj", "SpinYaff.Data/SpinYaff.Data.Legacy/"]
COPY ["ServiceStack/ServiceStack.OrmLite.PostgreSQL/ServiceStack.OrmLite.PostgreSQL.Core.csproj", "ServiceStack/ServiceStack.OrmLite.PostgreSQL/"]
COPY ["WebEssentials.PWA/WebEssentials.AspNetCore.Pwa.csproj", "WebEssentials.PWA/"]
COPY ["SpinYaff.Web/SpinYaff.Web.csproj", "SpinYaff.Web/"]
COPY . .
WORKDIR "/src/SpinYaff"

# install NodeJS
# see https://github.com/nodesource/distributions/blob/master/README.md#deb
RUN apt-get update -yq 
RUN apt-get install curl gnupg -yq 
RUN curl -sL https://deb.nodesource.com/setup_24.x | bash -
RUN apt-get install -y nodejs
# the nodejs of Ubuntu comes without npm (the nodesource packages are not used on the Ubuntu release of the sdk image)
RUN command -v npm || apt-get install -y npm

RUN npm install

FROM build AS publish
RUN dotnet publish "SpinYaff-PostgreSQL.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final

# pg_dump for the database backup (Admin > Database > Backup): the newest version of the PostgreSQL apt repository,
# pg_dump must be the same or a newer version than the PostgreSQL server
RUN apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates postgresql-common \
    && /usr/share/postgresql-common/pgdg/apt.postgresql.org.sh -y \
    && apt-get install -y --no-install-recommends postgresql-client \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=publish /app/publish .

# asks /health (the database answers), the state is shown by "docker ps"
COPY docker/healthcheck.sh /healthcheck.sh
HEALTHCHECK --interval=30s --timeout=15s --start-period=60s --retries=3 CMD ["bash", "/healthcheck.sh"]

ENTRYPOINT ["dotnet", "SpinYaff.dll"]