using DocumentFormat.OpenXml.InkML;
using Microsoft.EntityFrameworkCore;
using RCD.Shared.Kernel.Interfaces;
using RCD.SuperAdmin.Domain.Entities;
using RCD.TruckCheck.Application.DTOs.ViewsDtos;
using RCD.TruckCheck.Domain.Models.Entities;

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
        public DbSet<RoclandTruckChecklistDto> ChecklistView => Set<RoclandTruckChecklistDto>();
        public DbSet<TiposMantenimiento> TiposMantenimiento => Set<TiposMantenimiento>();
        public DbSet<ProgramasMantenimiento> ProgramasMantenimiento => Set<ProgramasMantenimiento>();
        public DbSet<Mantenimiento> Mantenimientos => Set<Mantenimiento>();
        public DbSet<TruckViajeDto> TruckViajes => Set<TruckViajeDto>();
        public DbSet<TruckRendimientoDto> TruckRendimiento => Set<TruckRendimientoDto>();
        public DbSet<TruckAlertaMantenimientoDto> TruckAlertasMantenimiento
                => Set<TruckAlertaMantenimientoDto>();
        public DbSet<TruckAlertaKmAnomaloDto> TruckAlertasKmAnomalo
                => Set<TruckAlertaKmAnomaloDto>();

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var entries = ChangeTracker.Entries<Checklist>()
                .Where(e => e.State == EntityState.Added);

            foreach (var entry in entries)
            {
                entry.Entity.FechaCreacion = DateTime.Now;
                if (entry.Entity.FechaHora == default)
                {
                    entry.Entity.FechaHora = DateTime.Now;
                }
                if (entry.Entity.IdGuardia == 0)
                {
                    int? userId = _currentUserService.GetUserId();
                    if (userId.HasValue)
                    {
                        entry.Entity.IdGuardia = userId.Value;
                    }
                    else
                    {
                        throw new UnauthorizedAccessException("No se pudo identificar al guardia en sesión para registrar el checklist.");
                    }
                }
            }

            return base.SaveChangesAsync(cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ═══════════════════════════════════════════════════════
            // Ignorar entidades de otros contextos (SuperAdmin)
            // ═══════════════════════════════════════════════════════
            modelBuilder.Ignore<ProyectoUsuarioRol>();

            ConfigurarVehiculo(modelBuilder);
            ConfigurarSucursal(modelBuilder);
            ConfigurarChofer(modelBuilder);
            ConfigurarChecklist(modelBuilder);
            ConfigurarZonasDanio(modelBuilder);
            ConfigurarChecklistDanios(modelBuilder);
            ConfigurarTiposMantenimiento(modelBuilder);
            ConfigurarProgramasMantenimiento(modelBuilder);
            ConfigurarMantenimientos(modelBuilder);
            ConfigurarVistasDisponibles(modelBuilder);
        }

        private static void ConfigurarVehiculo(ModelBuilder mb)
        {
            mb.Entity<Vehiculo>(e =>
            {
                e.ToTable("TBL_ROCLAND_TRUCK_VEHICULOS");
                e.HasKey(x => x.Id);

                e.Property(x => x.Placas).HasMaxLength(20).IsRequired();
                e.Property(x => x.UltimoKilometraje).HasMaxLength(7).IsRequired();
                e.Property(x => x.Activo).HasDefaultValue(true);

                e.Property(x => x.Marca).HasMaxLength(20);
                e.Property(x => x.Modelo).HasMaxLength(20);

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

                e.Property(x => x.FechaHora);
                e.Property(x => x.FechaCreacion);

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

                e.HasOne(cd => cd.Checklist)
                 .WithMany(c => c.DaniosReportados)
                 .HasForeignKey(cd => cd.IdChecklist)
                 .OnDelete(DeleteBehavior.Cascade)
                 .HasConstraintName("FK_Danios_Checklist");

                e.HasOne(cd => cd.ZonaDanio)
                 .WithMany(z => z.ChecklistsConDanio)
                 .HasForeignKey(cd => cd.IdZonaDanio)
                 .OnDelete(DeleteBehavior.Restrict)
                 .HasConstraintName("FK_Danios_Zona");
            });
        }

        private static void ConfigurarTiposMantenimiento(ModelBuilder mb)
        {
            mb.Entity<TiposMantenimiento>(e =>
            {
                e.ToTable("TBL_ROCLAND_TRUCK_TIPOS_MANTENIMIENTO");
                e.HasKey(x => x.Id);

                e.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
                e.Property(x => x.Activo).HasDefaultValue(true);

                e.HasIndex(x => x.Nombre)
                 .IsUnique()
                 .HasDatabaseName("UQ_TIPOS_MANT_Nombre");
            });
        }

        private static void ConfigurarProgramasMantenimiento(ModelBuilder mb)
        {
            mb.Entity<ProgramasMantenimiento>(e =>
            {
                e.ToTable("TBL_ROCLAND_TRUCK_PROGRAMAS_MANTENIMIENTO");

                e.HasKey(x => x.Id);

                e.Property(x => x.IntervaloKm);
                e.Property(x => x.IntervaloDias);

                e.Property(x => x.Activo)
                    .HasDefaultValue(true);

                e.HasIndex(x => new { x.IdVehiculo, x.IdTipoMantenimiento })
                    .IsUnique()
                    .HasDatabaseName("UQ_PROG_MANT_Vehiculo_Tipo");

                e.HasOne(x => x.Vehiculo)
                    .WithMany(v => v.ProgramasMantenimiento)
                    .HasForeignKey(x => x.IdVehiculo)
                    .HasConstraintName("FK_PROG_MANT_Vehiculo")
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.TipoMantenimiento)
                    .WithMany(t => t.ProgramasMantenimiento)
                    .HasForeignKey(x => x.IdTipoMantenimiento)
                    .HasConstraintName("FK_PROG_MANT_Tipo")
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasCheckConstraint(
                    "CK_PROG_MANT_AlMenosUnIntervalo",
                    "[IntervaloKm] IS NOT NULL OR [IntervaloDias] IS NOT NULL"
                );
            });
        }

        private static void ConfigurarMantenimientos(ModelBuilder mb)
        {
            mb.Entity<Mantenimiento>(e =>
            {
                e.ToTable("TBL_ROCLAND_TRUCK_MANTENIMIENTOS");

                e.HasKey(x => x.Id);

                e.Property(x => x.FechaRealizacion)
                    .IsRequired();

                e.Property(x => x.KmAlMomento)
                    .IsRequired();

                e.Property(x => x.Costo)
                    .HasColumnType("decimal(10,2)");

                e.Property(x => x.Taller)
                    .HasMaxLength(100);

                e.Property(x => x.Observaciones)
                    .HasMaxLength(500);

                e.Property(x => x.FechaCreacion)
                    .HasDefaultValueSql("GETDATE()");

                // ═══════════════════════════════════════════════════════
                // Ignorar la navegación a Usuario (Supervisor)
                // ═══════════════════════════════════════════════════════

                e.HasOne(x => x.Vehiculo)
                    .WithMany(v => v.Mantenimientos)
                    .HasForeignKey(x => x.IdVehiculo)
                    .HasConstraintName("FK_MANT_Vehiculo")
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.TipoMantenimiento)
                    .WithMany(t => t.Mantenimientos)
                    .HasForeignKey(x => x.IdTipoMantenimiento)
                    .HasConstraintName("FK_MANT_Tipo")
                    .OnDelete(DeleteBehavior.Restrict);

                // La relación con Supervisor ya no se configura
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

            mb.Entity<RoclandTruckChecklistDto>(e =>
            {
                e.ToView("VW_ROCLAND_TRUCK_CHECKLIST");
                e.HasNoKey();
            });

            mb.Entity<TruckViajeDto>(e =>
            {
                e.ToView("VW_TRUCK_VIAJES");
                e.HasNoKey();
            });

            mb.Entity<TruckRendimientoDto>(e =>
            {
                e.ToView("VW_TRUCK_RENDIMIENTO");
                e.HasNoKey();
            });

            mb.Entity<TruckAlertaMantenimientoDto>(e =>
            {
                e.ToView("VW_TRUCK_ALERTAS_MANTENIMIENTO");
                e.HasNoKey();
            });

            mb.Entity<TruckAlertaKmAnomaloDto>(e =>
            {
                e.ToView("VW_TRUCK_ALERTAS_KM_ANOMALO");
                e.HasNoKey();
            });
        }
    }
}