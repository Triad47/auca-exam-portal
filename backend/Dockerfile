FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/AucaExamPortal.Domain/AucaExamPortal.Domain.csproj src/AucaExamPortal.Domain/
COPY src/AucaExamPortal.Application/AucaExamPortal.Application.csproj src/AucaExamPortal.Application/
COPY src/AucaExamPortal.Infrastructure/AucaExamPortal.Infrastructure.csproj src/AucaExamPortal.Infrastructure/
COPY src/AucaExamPortal.Web/AucaExamPortal.Web.csproj src/AucaExamPortal.Web/
RUN dotnet restore src/AucaExamPortal.Web/AucaExamPortal.Web.csproj

COPY src/ src/
RUN dotnet publish src/AucaExamPortal.Web/AucaExamPortal.Web.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The app runs without root access and writes to these persistent volumes.
RUN mkdir /keys /result-checkpoints && chown app /keys /result-checkpoints
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "AucaExamPortal.Web.dll"]
