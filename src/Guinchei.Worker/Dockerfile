FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/Guinchei.Worker/Guinchei.Worker.csproj", "src/Guinchei.Worker/"]
COPY ["src/Guinchei.Application/Guinchei.Application.csproj", "src/Guinchei.Application/"]
COPY ["src/Guinchei.Domain/Guinchei.Domain.csproj", "src/Guinchei.Domain/"]
COPY ["src/Guinchei.Infrastructure/Guinchei.Infrastructure.csproj", "src/Guinchei.Infrastructure/"]
RUN dotnet restore "src/Guinchei.Worker/Guinchei.Worker.csproj"

COPY . .
RUN dotnet publish "src/Guinchei.Worker/Guinchei.Worker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Guinchei.Worker.dll"]
