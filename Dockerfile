# Usa un'immagine base di ASP.NET Core Runtime
FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS base
WORKDIR /app
EXPOSE 80

# Usa l'immagine per il build
FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src
COPY ["BillManagerApi.csproj", "./"]
RUN dotnet restore "./BillManagerApi.csproj"
COPY . .
WORKDIR "/src/"
RUN dotnet build "BillManagerApi.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "BillManagerApi.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "BillManagerApi.dll"]