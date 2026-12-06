FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["FileStoringService.Models/FileStoringService.Models.csproj", "FileStoringService.Models/"]
COPY ["FileStoringService.UseCases/FileStoringService.UseCases.csproj", "FileStoringService.UseCases/"]
COPY ["FileStoringService.Infrastructure/FileStoringService.Infrastructure.csproj", "FileStoringService.Infrastructure/"]
COPY ["FileStoringService.Presentation/FileStoringService.Presentation.csproj", "FileStoringService.Presentation/"]
COPY ["FileStoringService.Host/FileStoringService.Host.csproj", "FileStoringService.Host/"]

RUN dotnet restore "FileStoringService.Host/FileStoringService.Host.csproj"

COPY . .

WORKDIR "/src/FileStoringService.Host"
RUN dotnet publish -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS publish
WORKDIR /app
RUN mkdir -p /app/storage && chmod 777 /app/storage
COPY --from=build /out .
ENTRYPOINT ["dotnet", "FileStoringService.Host.dll"]
