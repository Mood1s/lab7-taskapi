FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Lab6.csproj", "./"]
RUN dotnet restore "Lab6.csproj"

COPY . .
RUN dotnet publish "Lab6.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 80

ENTRYPOINT ["sh", "-c", "dotnet Lab6.dll --urls http://+:${PORT:-80}"]
