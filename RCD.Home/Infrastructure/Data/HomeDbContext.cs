using Microsoft.EntityFrameworkCore;
using RCD.Shared.Kernel.Interfaces;
using RCD.Home.Domain.Models.Entities;
using RCD.Home.Domain.Models.Entities.Base;

namespace RCD.Home.Infrastructure.Data
{
    public class HomeDbContext : DbContext
    {
        private readonly ICurrentUserService _currentUserService;

        public HomeDbContext(DbContextOptions<HomeDbContext> options, ICurrentUserService currentUserService)
            : base(options)
        {
            _currentUserService = currentUserService;
        }

        // DbSets Entities
        public DbSet<Imagenes> Imagenes => Set<Imagenes>();
        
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
                        entry.Entity.CreadoPorId = userId;
                        entry.Entity.FechaModificacion = null;
                        entry.Entity.ModificadoPorId = null;
                        entry.Entity.Activo = true;
                        break;

                    case EntityState.Modified:
                        entry.Entity.FechaModificacion = DateTime.Now;
                        entry.Entity.ModificadoPorId = userId;
                        break;

                    case EntityState.Deleted:

                        if (entry.Entity is Imagenes)
                            break;

                        entry.State = EntityState.Modified;
                        entry.Entity.Activo = false;
                        entry.Entity.FechaModificacion = DateTime.Now;
                        entry.Entity.ModificadoPorId = userId;
                        break;
                }
            }

            return base.SaveChangesAsync(cancellationToken);
        }

        // Configuracion de modelos
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigurarImagenes(modelBuilder);
        }

        private static void ConfigurarImagenes(ModelBuilder mb)
        {
            mb.Entity<Imagenes>(e =>
            {
                e.ToTable("TBL_ROCLAND_HOME_IMAGENES");
                
                e.Property(x => x.NombreArchivo).IsRequired().HasMaxLength(260);
                e.Property(x => x.NombreOriginal).HasMaxLength(260);
                e.Property(x => x.Titulo).HasMaxLength(150);
                e.Property(x => x.EnlaceDestino).HasMaxLength(500);
                e.Property(x => x.Orden).IsRequired();
                e.Property(x => x.MostrarEnCarrusel).IsRequired();
                e.Property(x => x.MostrarEnSeccion).IsRequired();
            });
        }
    }
}
