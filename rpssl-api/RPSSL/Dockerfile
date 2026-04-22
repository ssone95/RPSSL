FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Packages.props RPSSL.slnx ./
COPY src/RPSSL.Api/RPSSL.Api.csproj src/RPSSL.Api/
COPY src/RPSSL.Api.AppConfiguration/RPSSL.Api.AppConfiguration.csproj src/RPSSL.Api.AppConfiguration/
COPY src/RPSSL.Application/RPSSL.Application.csproj src/RPSSL.Application/
COPY src/RPSSL.Core/RPSSL.Core.csproj src/RPSSL.Core/
COPY src/RPSSL.Infrastructure/RPSSL.Infrastructure.csproj src/RPSSL.Infrastructure/

RUN dotnet restore src/RPSSL.Api/RPSSL.Api.csproj

COPY . .
RUN dotnet publish src/RPSSL.Api/RPSSL.Api.csproj \
    --no-restore \
    -c Release \
    -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:5144
EXPOSE 5144

ENTRYPOINT ["dotnet", "RPSSL.Api.dll"]
