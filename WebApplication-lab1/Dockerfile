FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5015

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
COPY . /src
WORKDIR /src
RUN dotnet restore "./WebApplication-lab1.csproj"
RUN dotnet build "./WebApplication-lab1.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "./WebApplication-lab1.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish ./
ENTRYPOINT ["dotnet", "WebApplication-lab1.dll"]
