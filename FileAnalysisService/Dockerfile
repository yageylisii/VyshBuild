FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["FileAnalysisService.Models/FileAnalysisService.Models.csproj", "FileAnalysisService.Models/"]
COPY ["FileAnalysisService.UseCases/FileAnalysisService.UseCases.csproj", "FileAnalysisService.UseCases/"]
COPY ["FileAnalysisService.Infrastructure/FileAnalysisService.Infrastructure.csproj", "FileAnalysisService.Infrastructure/"]
COPY ["FileAnalysisService.Presentation/FileAnalysisService.Presentation.csproj", "FileAnalysisService.Presentation/"]
COPY ["FileAnalysisService.Host/FileAnalysisService.Host.csproj", "FileAnalysisService.Host/"]

RUN dotnet restore "FileAnalysisService.Host/FileAnalysisService.Host.csproj"

COPY . .

WORKDIR "/src/FileAnalysisService.Host"
RUN dotnet publish -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS publish
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "FileAnalysisService.Host.dll"]
