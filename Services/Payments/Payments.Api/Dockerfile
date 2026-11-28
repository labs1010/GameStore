FROM mcr.microsoft.com/dotnet/sdk:9.0.308 AS build
WORKDIR /src
COPY ["global.json", "./"]
COPY ["Directory.Build.props", "./"]
COPY ["Platform.Caching/Platform.Caching.csproj", "Platform.Caching/"]
COPY ["Platform.Security/Platform.Security.csproj", "Platform.Security/"]
COPY ["Platform.ServiceDefaults/Platform.ServiceDefaults.csproj", "Platform.ServiceDefaults/"]
COPY ["Services/Payments/Payments.Api/Payments.Api.csproj", "Services/Payments/Payments.Api/"]
RUN dotnet restore "Services/Payments/Payments.Api/Payments.Api.csproj"
COPY . .
RUN dotnet build "Services/Payments/Payments.Api/Payments.Api.csproj" -c Release --no-restore
FROM build AS publish
RUN dotnet publish "Services/Payments/Payments.Api/Payments.Api.csproj" -c Release --no-restore -o /app/publish /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080 8081
USER app
ENTRYPOINT ["dotnet", "Payments.Api.dll"]
