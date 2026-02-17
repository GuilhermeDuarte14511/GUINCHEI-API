FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/Guinchei.Api/Guinchei.Api.csproj", "src/Guinchei.Api/"]
COPY ["src/Guinchei.Application/Guinchei.Application.csproj", "src/Guinchei.Application/"]
COPY ["src/Guinchei.Domain/Guinchei.Domain.csproj", "src/Guinchei.Domain/"]
COPY ["src/Guinchei.Infrastructure/Guinchei.Infrastructure.csproj", "src/Guinchei.Infrastructure/"]
RUN dotnet restore "src/Guinchei.Api/Guinchei.Api.csproj"

COPY . .
RUN dotnet publish "src/Guinchei.Api/Guinchei.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Guinchei.Api.dll"]
