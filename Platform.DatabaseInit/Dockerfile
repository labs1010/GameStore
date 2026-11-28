FROM mcr.microsoft.com/dotnet/sdk:9.0.308 AS build
WORKDIR /src
COPY ["global.json", "./"]
COPY ["Directory.Build.props", "./"]
COPY ["Platform.Caching/Platform.Caching.csproj", "Platform.Caching/"]
COPY ["Platform.DatabaseInit/Platform.DatabaseInit.csproj", "Platform.DatabaseInit/"]
COPY ["Services/Catalog/Catalog.Dal/Catalog.Dal.csproj", "Services/Catalog/Catalog.Dal/"]
COPY ["Services/Catalog/Catalog.Domain/Catalog.Domain.csproj", "Services/Catalog/Catalog.Domain/"]
COPY ["Services/Reviews/Reviews.Application/Reviews.Application.csproj", "Services/Reviews/Reviews.Application/"]
COPY ["Services/Reviews/Reviews.Domain/Reviews.Domain.csproj", "Services/Reviews/Reviews.Domain/"]
COPY ["Services/Reviews/Reviews.Infrastructure/Reviews.Infrastructure.csproj", "Services/Reviews/Reviews.Infrastructure/"]
RUN dotnet restore "Platform.DatabaseInit/Platform.DatabaseInit.csproj"
COPY . .
RUN dotnet build "Platform.DatabaseInit/Platform.DatabaseInit.csproj" -c Release --no-restore
FROM build AS publish
RUN dotnet publish "Platform.DatabaseInit/Platform.DatabaseInit.csproj" -c Release --no-restore -o /app/publish /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080 8081
USER app
ENTRYPOINT ["dotnet", "Platform.DatabaseInit.dll"]
