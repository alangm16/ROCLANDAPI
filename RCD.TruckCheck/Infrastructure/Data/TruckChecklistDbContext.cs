using DocumentFormat.OpenXml.InkML;
using Microsoft.EntityFrameworkCore;
using RCD.Shared.Kernel.Interfaces;
using RCD.TruckCheck.Domain.Models.Entities;
using RCD.TruckCheck.Application.DTOs.ViewsDtos;

namespace RCD.TruckCheck.Infrastructure.Data
{
    public class TruckChecklistDbContext : DbContext
    {
        private readonly ICurrentUserService _currentUserService;

        public TruckChecklistDbContext(DbContextOptions<TruckChecklistDbContext> options, ICurrentUserService currentUserService)
            : base(options)
        {
            _currentUserService = currentUserService;
        }

        // DbSets
        public DbSet<Checklist> Checklists => Set<Checklist>();
        public DbSet<Chofer> Choferes => Set<Chofer>();
        public DbSet<Sucursal> Sucursales => Set<Sucursal>();
        public DbSet<Vehiculo> Vehiculos => Set<Vehiculo>();
        public DbSet<Zonas_Danio> ZonasDanios => Set<Zonas_Danio>();
        public DbSet<Checklist_Danios> ChecklistDanios => Set<Checklist_Danios>();
        public DbSet<TruckPuedeEntrar> TrucksPuedenEntrar => Set<TruckPuedeEntrar>();
        public DbSet<TruckPuedeSalir> TrucksPuedenSalir => Set<TruckPuedeSalir>();

        // Interceptor para Auditoría y Autocompletado
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var entries = ChangeTracker.Entries<Checklist>()
                .Where(e => e.State == EntityState.Added);

            foreach (var entry in entries)
            {
                // 1. Asigna fecha de creación automáticamente
                entry.Entity.FechaCreacion = DateTime.Now;

                // 2. Si la fecha de la transacción no fue seteada desde el frontend/controlador, usa la hora actual
                if (entry.Entity.FechaHora == default)
                {
                    entry.Entity.FechaHora = DateTime.Now;
                }

                // 3. Asignación automática del guardia usando tu ICurrentUserService
                if (entry.Entity.IdGuardia == 0)
                {
                    int? userId = _currentUserService.GetUserId();

                    if (userId.HasValue)
                    {
                        entry.Entity.IdGuardia = userId.Value;
                    }
                    else
                    {
                        // Dependiendo de tus reglas de negocio, podrías lanzar una excepción aquí 
                        // si es estrictamente obligatorio que un guardia esté logueado para guardar.
                        throw new UnauthorizedAccessException("No se pudo identificar al guardia en sesión para registrar el checklist.");
                    }
                }
            }

            return base.SaveChangesAsync(cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigurarVehiculo(modelBuilder);
            ConfigurarSucursal(modelBuilder);
            ConfigurarChofer(modelBuilder);
            ConfigurarChecklist(modelBuilder);
            ConfigurarZonasDanio(modelBuilder);
            ConfigurarChecklistDanios(modelBuilder);
            ConfigurarVistasDisponibles(modelBuilder);
        }

        private static void ConfigurarVehiculo(ModelBuilder mb)
        {
            mb.Entity<Vehiculo>(e =>
            {
                e.ToTable("TBL_ROCLAND_TRUCK_VEHICULOS");
                e.HasKey(x => x.Id);

                e.Property(x => x.Placas).HasMaxLength(20).IsRequired();
                e.Property(x => x.Activo).HasDefaultValue(true);

                // CONSTRAINT ÚNICO para placas
                e.HasIndex(x => x.Placas)
                 .IsUnique()
                 .HasDatabaseName("UQ_TRUCK_VEHICULOS_Placas");
            });
        }

        private static void ConfigurarSucursal(ModelBuilder mb)
        {
            mb.Entity<Sucursal>(e =>
            {
                e.ToTable("TBL_ROCLAND_TRUCK_SUCURSALES");
                e.HasKey(x => x.Id);

                e.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
                e.Property(x => x.Activo).HasDefaultValue(true);
            });
        }

        private static void ConfigurarChofer(ModelBuilder mb)
        {
            mb.Entity<Chofer>(e =>
            {
                e.ToTable("TBL_ROCLAND_TRUCK_CHOFERES");
                e.HasKey(x => x.Id);

                e.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
                e.Property(x => x.Activo).HasDefaultValue(true);

                // CONSTRAINT ÚNICO para nombre del chofer
                e.HasIndex(x => x.Nombre)
                 .IsUnique()
                 .HasDatabaseName("UQ_TRUCK_CHOFERES_Nombre");
            });
        }

        private static void ConfigurarChecklist(ModelBuilder mb)
        {
            mb.Entity<Checklist>(e =>
            {
                e.ToTable("TBL_ROCLAND_TRUCK_CHECKLIST", t =>
                {
                    t.HasTrigger("TR_TRUCK_CHECKLIST_AutoChofer");
                });

                e.HasKey(x => x.Id);

                e.Property(x => x.TipoRegistro).HasMaxLength(10).IsRequired();
                e.Property(x => x.NombreChofer).HasMaxLength(150).IsRequired();
                e.Property(x => x.Observacion).HasMaxLength(500);

                e.Property(x => x.FechaHora).HasDefaultValueSql("SYSUTCDATETIME()");
                e.Property(x => x.FechaCreacion).HasDefaultValueSql("SYSUTCDATETIME()");

                e.HasIndex(x => x.IdVehiculo).HasDatabaseName("IX_TRUCK_CHECKLIST_IdVehiculo");
                e.HasIndex(x => x.IdSucursal).HasDatabaseName("IX_TRUCK_CHECKLIST_IdSucursal");
                e.HasIndex(x => x.IdGuardia).HasDatabaseName("IX_TRUCK_CHECKLIST_IdGuardia");

                e.HasIndex(x => x.FechaHora)
                 .IsDescending()
                 .HasDatabaseName("IX_TRUCK_CHECKLIST_FechaHora");

                e.HasOne(c => c.Sucursal)
                    .WithMany(s => s.Checklists)
                    .HasForeignKey(c => c.IdSucursal)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(c => c.Vehiculo)
                    .WithMany(v => v.Checklists)
                    .HasForeignKey(c => c.IdVehiculo)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(c => c.Chofer)
                    .WithMany(ch => ch.Checklists)
                    .HasForeignKey(c => c.IdChofer)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }

        private static void ConfigurarZonasDanio(ModelBuilder mb)
        {
            mb.Entity<Zonas_Danio>(e =>
            {
                e.ToTable("TBL_ROCLAND_TRUCK_ZONAS_DANIO");
                e.HasKey(x => x.Id);
                e.Property(x => x.Nombre).HasMaxLength(50).IsRequired();
                e.Property(x => x.Activo).HasDefaultValue(true);
            });
        }

        private static void ConfigurarChecklistDanios(ModelBuilder mb)
        {
            mb.Entity<Checklist_Danios>(e =>
            {
                e.ToTable("TBL_ROCLAND_TRUCK_CHECKLIST_DANIOS");
                e.HasKey(x => x.Id);

                e.Property(x => x.Notas).HasMaxLength(250);

                // Relación con Checklist (Con Delete en Cascada para coincidir con SQL)
                e.HasOne(cd => cd.Checklist)
                 .WithMany(c => c.DaniosReportados) // Asumiendo que agregaste esta colección en Checklist.cs
                 .HasForeignKey(cd => cd.IdChecklist)
                 .OnDelete(DeleteBehavior.Cascade)
                 .HasConstraintName("FK_Danios_Checklist");

                // Relación con la Zona de Daño
                e.HasOne(cd => cd.ZonaDanio)
                 .WithMany(z => z.ChecklistsConDanio)
                 .HasForeignKey(cd => cd.IdZonaDanio)
                 .OnDelete(DeleteBehavior.Restrict) // Restrict para evitar borrar zonas en uso
                 .HasConstraintName("FK_Danios_Zona");
            });
        }

        private static void ConfigurarVistasDisponibles(ModelBuilder mb)
        {
            mb.Entity<TruckPuedeEntrar>(e =>
            {
                e.ToView("VW_TRUCK_CAMIONES_PUEDEN_ENTRAR");
                e.HasNoKey();
            });

            mb.Entity<TruckPuedeSalir>(e =>
            {
                e.ToView("VW_TRUCK_CAMIONES_PUEDEN_SALIR");
                e.HasNoKey();
            });
        }
    }
}