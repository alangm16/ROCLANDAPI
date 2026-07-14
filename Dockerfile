# 1. Etapa de compilación
FROM mcr.microsoft.com/dotnet/sdk:10.0-nanoserver-ltsc2022 AS build
WORKDIR /src

# Copiar archivos de solución y proyectos para restaurar
COPY ["Rocland.slnx", "./"]
COPY ["Rocland.Api/Rocland.Api.csproj", "Rocland.Api/"]
COPY ["RCD.Shared.Kernel/RCD.Shared.Kernel.csproj", "RCD.Shared.Kernel/"]

COPY ["RCD.AccesoControl/RCD.AccesoControl.csproj", "RCD.AccesoControl/"]
COPY ["RCD.GuardiaRelevo/RCD.GuardiaRelevo.csproj", "RCD.GuardiaRelevo/"]
COPY ["RCD.TruckCheck/RCD.TruckCheck.csproj", "RCD.TruckCheck/"]
COPY ["RCD.SuperAdmin/RCD.SuperAdmin.csproj", "RCD.SuperAdmin/"]

# ... (añadir aquí otros proyectos de infraestructura/aplicación que sean dependencias)

RUN dotnet restore "Rocland.Api/Rocland.Api.csproj"

# Copiar todo el código
COPY . .

# --- PUBLICACIÓN ---

# A. Publicar el Host Principal
WORKDIR "/src/Rocland.Api"
RUN dotnet publish "Rocland.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# B. Publicar Módulo Web (en su subcarpeta Modules)
WORKDIR "/src/RCD.AccesoControl"
RUN dotnet publish "RCD.AccesoControl.csproj" -c Release -o /app/publish/Modules/AccesoControl /p:UseAppHost=false

WORKDIR "/src/RCD.GuardiaRelevo"
RUN dotnet publish "RCD.GuardiaRelevo.csproj" -c Release -o /app/publish/Modules/GuardiaRelevo /p:UseAppHost=false

WORKDIR "/src/RCD.TruckCheck"
RUN dotnet publish "RCD.TruckCheck.csproj" -c Release -o /app/publish/Modules/TruckCheck /p:UseAppHost=false

WORKDIR "/src/RCD.SuperAdmin"
RUN dotnet publish "RCD.SuperAdmin.csproj" -c Release -o /app/publish/Modules/SuperAdmin /p:UseAppHost=false

WORKDIR "/src/RCD.Home"
RUN dotnet publish "RCD.Home.csproj" -c Release -o /app/publish/Modules/Home /p:UseAppHost=false

# 2. Etapa final: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0-nanoserver-ltsc2022 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Rocland.Api.dll"]
