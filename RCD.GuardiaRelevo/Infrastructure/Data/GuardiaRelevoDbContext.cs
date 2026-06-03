using Microsoft.EntityFrameworkCore;
using RCD.Shared.Kernel.Interfaces;
using RCD.GuardiaRelevo.Domain.Models.Entities;
using RCD.GuardiaRelevo.Domain.Models.Entities.Base;
using RCD.GuardiaRelevo.Domain.Models.Views;
namespace RCD.GuardiaRelevo.Infrastructure.Data
{
    public class GuardiaRelevoDbContext : DbContext
    {
        private readonly ICurrentUserService _currentUserService;

        public GuardiaRelevoDbContext(DbContextOptions<GuardiaRelevoDbContext> options, ICurrentUserService currentUserService)
            : base(options)
        {
            _currentUserService = currentUserService;
        }

        // DbSets Entities
        public DbSet<Checklist> Checklists => Set<Checklist>();
        public DbSet<ChecklistPuntos> ChecklistPuntos => Set<ChecklistPuntos>();
        public DbSet<Fotos> Fotos => Set<Fotos>();
        public DbSet<Incidencias> Incidencias => Set<Incidencias>();
        public DbSet<Puntos> Puntos => Set<Puntos>();

        // DbSets Views
        public DbSet<ChecklistView> ChecklistViews => Set<ChecklistView>();
        public DbSet<IncidenciasView> IncidenciasViews => Set<IncidenciasView>();

        // ── SaveChanges con auditoría ─────────────────────────────────────────────
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var userId = _currentUserService.GetUserId();

            foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.FechaCreacion = DateTime.Now;
                        entry.Entity.CreadoPor = userId;
                        entry.Entity.FechaModificacion = null;
                        entry.Entity.ModificadoPor = null;
                        entry.Entity.Activo = true;
                        break;

                    case EntityState.Modified:
                        entry.Entity.FechaModificacion = DateTime.Now;
                        entry.Entity.ModificadoPor = userId;
                        break;

                    case EntityState.Deleted:
                        entry.State = EntityState.Modified;
                        entry.Entity.Activo = false;
                        entry.Entity.FechaModificacion = DateTime.Now;
                        entry.Entity.ModificadoPor = userId;
                        break;
                }
            }

            return base.SaveChangesAsync(cancellationToken);
        }

        // Configuracion de modelos
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigurarChecklist(modelBuilder);
            ConfigurarChecklistPuntos(modelBuilder);
            ConfigurarFotos(modelBuilder);
            ConfigurarIncidencias(modelBuilder);
            ConfigurarPuntos(modelBuilder);

            ConfigurarVistas(modelBuilder);
        }

        private static void ConfigurarChecklist(ModelBuilder mb)
        {
            mb.Entity<Checklist>(e =>
            {
                e.ToTable("TBL_ROCLAND_RELEVO_CHECKLIST"); // Nombre real dn BD
                e.HasKey(x => x.Id); // Clave primaria

                // Opcional: Configurar longitud maxima, si es requerido, etc.
                e.Property(x => x.IdGuardia).IsRequired();
                e.Property(x => x.FechaHora).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()"); // Valor por defecto en SQL Server
                e.Property(x => x.TipoRondin).HasMaxLength(3).IsRequired();
                e.Property(x => x.Observacion).HasMaxLength(500);
                e.Property(x => x.Firma).HasColumnType("VARBINARY(MAX)"); // Para almacenar la firma como un blob

                e.HasIndex(x => x.IdGuardia); // Índice para optimizar consultas por IdGuardia
            });
        }

        private static void ConfigurarChecklistPuntos(ModelBuilder mb)
        {
            mb.Entity<ChecklistPuntos>(e =>
            {
                e.ToTable("TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS");
                e.HasKey(x => x.Id);

                e.Property(x => x.IdChecklist).IsRequired();
                e.Property(x => x.IdPunto).IsRequired();
                e.Property(x => x.Estado).IsRequired();

                e.HasIndex(x => new { x.IdChecklist, x.IdPunto }).IsUnique();

                e.HasOne<Checklist>()
                .WithMany()
                .HasForeignKey(x => x.IdChecklist)
                .OnDelete(DeleteBehavior.Cascade);

                e.HasOne<Puntos>()
                .WithMany()
                .HasForeignKey(X => X.IdPunto)
                .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigurarFotos(ModelBuilder mb)
        {
            mb.Entity<Fotos>(e =>
            {
                e.ToTable("TBL_ROCLAND_RELEVO_FOTOS");
                e.HasKey(x => x.Id);

                e.Property(x => x.IdChecklist).IsRequired();
                e.Property(x => x.Foto).HasColumnType("VARBINARY(MAX)").IsRequired();
                e.Property(x => x.MimeType).HasMaxLength(20).IsRequired();
                e.Property(x => x.FechaCreacion).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");

                e.HasOne<Checklist>() .WithMany() .HasForeignKey(x => x.IdChecklist).OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigurarIncidencias(ModelBuilder mb)
        {
            mb.Entity<Incidencias>(e =>
            {
                e.ToTable("TBL_ROCLAND_RELEVO_INCIDENCIAS");
                e.HasKey(x => x.Id);

                e.Property(x => x.IdChecklistSaliente).IsRequired();
                e.Property(x => x.IdChecklistEntrante).IsRequired();
                e.Property(x => x.IdPunto).IsRequired();
                e.Property(x => x.FechaDeteccion).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");
                e.Property(x => x.Resuelta).IsRequired().HasDefaultValue(false);
                e.Property(x => x.FechaResolucion).IsRequired(false);

                e.HasIndex(x => x.IdChecklistSaliente);
                e.HasIndex(x => x.IdChecklistEntrante);
                e.HasIndex(x => x.IdPunto);

                e.HasOne<Checklist>().WithMany().HasForeignKey(x => x.IdChecklistSaliente).OnDelete(DeleteBehavior.Restrict);
                e.HasOne<Checklist>().WithMany().HasForeignKey(x => x.IdChecklistEntrante).OnDelete(DeleteBehavior.Restrict);
                e.HasOne<Puntos>().WithMany().HasForeignKey(x => x.IdPunto).OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigurarPuntos(ModelBuilder mb)
        {
            mb.Entity<Puntos>(e =>
            {
                e.ToTable("TBL_ROCLAND_RELEVO_PUNTOS"); // Nombre real en BD
                e.HasKey(x => x.Id); // Clave primaria

                // Columnas propias
                e.Property(x => x.Categoria).IsRequired().HasMaxLength(100); // Si es requerido y longitud máxima
                e.Property(x => x.Nombre).IsRequired().HasMaxLength(150); // Si es requerido y longitud máxima
                e.Property(x => x.Descripcion).HasMaxLength(300);
                e.Property(x => x.Orden).IsRequired().HasDefaultValue(0); // Si es requerido y valor por defecto

            });
        }

        private static void ConfigurarVistas(ModelBuilder mb)
        {
            mb.Entity<ChecklistView>(e =>
            {
                e.ToView("VW_ROCLAND_RELEVO_CHECKLIST");
                e.HasNoKey();
            });

            mb.Entity<IncidenciasView>(e =>
            {
                e.ToView("VW_ROCLAND_RELEVO_INCIDENCIAS");
                e.HasNoKey();
            });
        }
    }
}
