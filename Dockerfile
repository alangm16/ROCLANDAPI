# 1. Etapa de compilación
FROM mcr.microsoft.com/dotnet/sdk:10.0-nanoserver-ltsc2022 AS build
WORKDIR /src

# Copiar archivos de solución y proyectos para restaurar
COPY ["Rocland.slnx", "./"]
COPY ["Rocland.Api/Rocland.Api.csproj", "Rocland.Api/"]
COPY ["RCD.Shared.Kernel/RCD.Shared.Kernel.csproj", "RCD.Shared.Kernel/"]

COPY ["RCD.Web.AccesoControl.Module/RCD.Web.AccesoControl.Module.csproj", "RCD.Web.AccesoControl.Module/"]
COPY ["RCD.Mob.AccesoControl.Module/RCD.Mob.AccesoControl.Module.csproj", "RCD.Mob.AccesoControl.Module/"]

COPY ["RCD.Web.GuardiaRelevo.Module/RCD.Web.GuardiaRelevo.Module.csproj", "RCD.Web.GuardiaRelevo.Module/"]
COPY ["RCD.Mob.GuardiaRelevo.Module/RCD.Mob.GuardiaRelevo.Module.csproj", "RCD.Mob.GuardiaRelevo.Module/"]

COPY ["RCD.Web.TruckCheck.Module/RCD.Web.TruckCheck.Module.csproj", "RCD.Web.TruckCheck.Module/"]
COPY ["RCD.Mob.TruckCheck.Module/RCD.Mob.TruckCheck.Module.csproj", "RCD.Mob.TruckCheck.Module/"]

COPY ["RCD.SuperAdmin.Module/RCD.SuperAdmin.Module.csproj", "RCD.SuperAdmin.Module/"]
# ... (añadir aquí otros proyectos de infraestructura/aplicación que sean dependencias)

RUN dotnet restore "Rocland.Api/Rocland.Api.csproj"

# Copiar todo el código
COPY . .

# --- PUBLICACIÓN ---

# A. Publicar el Host Principal
WORKDIR "/src/Rocland.Api"
RUN dotnet publish "Rocland.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# B. Publicar Módulo Web (en su subcarpeta Modules)
WORKDIR "/src/RCD.Web.AccesoControl.Module"
RUN dotnet publish "RCD.Web.AccesoControl.Module.csproj" -c Release -o /app/publish/Modules/AccesoControl /p:UseAppHost=false

# C. Publicar Módulo Mobile
WORKDIR "/src/RCD.Mob.AccesoControl.Module"
RUN dotnet publish "RCD.Mob.AccesoControl.Module.csproj" -c Release -o /app/publish/Modules/AccesoControlMobile /p:UseAppHost=false

WORKDIR "/src/RCD.Web.GuardiaRelevo.Module"
RUN dotnet publish "RCD.Web.GuardiaRelevo.Module.csproj" -c Release -o /app/publish/Modules/GuardiaRelevo /p:UseAppHost=false

WORKDIR "/src/RCD.Mob.GuardiaRelevo.Module"
RUN dotnet publish "RCD.Mob.GuardiaRelevo.Module.csproj" -c Release -o /app/publish/Modules/GuardiaRelevoMobile /p:UseAppHost=false

WORKDIR "/src/RCD.Web.TruckCheck.Module"
RUN dotnet publish "RCD.Web.TruckCheck.Module.csproj" -c Release -o /app/publish/Modules/TruckCheck /p:UseAppHost=false

WORKDIR "/src/RCD.Mob.TruckCheck.Module"
RUN dotnet publish "RCD.Mob.TruckCheck.Module.csproj" -c Release -o /app/publish/Modules/TruckCheckMobile /p:UseAppHost=false

WORKDIR "/src/RCD.SuperAdmin.Module"
RUN dotnet publish "RCD.SuperAdmin.Module.csproj" -c Release -o /app/publish/Modules/SuperAdmin /p:UseAppHost=false

# 2. Etapa final: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0-nanoserver-ltsc2022 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Rocland.Api.dll"]
