using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities.Base;
using RCD.Shared.Kernel.Interfaces;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Data;
public class GuardiaRelevoDbContext : DbContext
{
    private readonly ICurrentUserService _currentUserService;
    public GuardiaRelevoDbContext(DbContextOptions<GuardiaRelevoDbContext> options, ICurrentUserService currentUserService)
        : base(options)
    {
        _currentUserService = currentUserService;
    }

    // ── DbSets ────────────────────────────────────────────────────────────────
    public DbSet<Perfil> Perfiles => Set<Perfil>();
    public DbSet<ConfigTurno> ConfigTurnos => Set<ConfigTurno>();
    public DbSet<ChecklistPunto> ChecklistPuntos => Set<ChecklistPunto>();
    public DbSet<Relevo> Relevos => Set<Relevo>();
    public DbSet<Participante> Participantes => Set<Participante>();
    public DbSet<ChecklistRespuesta> ChecklistRespuestas => Set<ChecklistRespuesta>();
    public DbSet<Incidencia> Incidencias => Set<Incidencia>();
    public DbSet<AsignacionBase> AsignacionesBase => Set<AsignacionBase>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUserService.GetUserId();

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.FechaCreacion = DateTime.UtcNow;
                    entry.Entity.CreadoPor = userId;
                    entry.Entity.FechaModificacion = null;
                    entry.Entity.ModificadoPor = null;
                    entry.Entity.Activo = true;
                    break;

                case EntityState.Modified:
                    entry.Entity.FechaModificacion = DateTime.UtcNow;
                    entry.Entity.ModificadoPor = userId;
                    break;

                case EntityState.Deleted:
                    // Soft delete
                    entry.State = EntityState.Modified;
                    entry.Entity.Activo = false;
                    entry.Entity.FechaModificacion = DateTime.UtcNow;
                    entry.Entity.ModificadoPor = userId;
                    break;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }


    // ── Configuración ─────────────────────────────────────────────────────────
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigurarPerfil(modelBuilder);
        ConfigurarConfigTurno(modelBuilder);
        ConfigurarChecklistPunto(modelBuilder);
        ConfigurarRelevo(modelBuilder);
        ConfigurarParticipante(modelBuilder);
        ConfigurarChecklistRespuesta(modelBuilder);
        ConfigurarIncidencia(modelBuilder);
        ConfigurarAsignacionBase(modelBuilder);
    }

    // ── Perfil ────────────────────────────────────────────────────────────────
    private static void ConfigurarPerfil(ModelBuilder mb)
    {
        mb.Entity<Perfil>(e =>
        {
            e.ToTable("TBL_ROCLAND_RELEVO_PERFILES");

            e.HasKey(x => x.Id);

            e.HasIndex(x => x.SuperAdminUsuarioId)
             .IsUnique()
             .HasDatabaseName("IX_RELEVO_PERFILES_SA");

            e.Property(x => x.NombreCompleto).HasMaxLength(150).IsRequired();
            e.Property(x => x.NumeroEmpleado).HasMaxLength(30);
            e.Property(x => x.Turno).HasMaxLength(20);
            e.Property(x => x.FechaCreacion).HasColumnType("datetime2");
            e.Property(x => x.FechaModificacion).HasColumnType("datetime2");

            e.ToTable(t => t.HasCheckConstraint(
                "CK_PERFILES_Turno",
                "Turno IS NULL OR Turno IN ('Diurno','Nocturno','Mixto')"));

            // Relaciones inversas (sin FK real a SuperAdmin)
            e.HasMany(x => x.Participantes)
             .WithOne(x => x.Perfil)
             .HasForeignKey(x => x.PerfilId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasMany(x => x.IncidenciasResueltas)
             .WithOne(x => x.ResueltaPor)
             .HasForeignKey(x => x.ResueltaPorId)
             .OnDelete(DeleteBehavior.SetNull);
        });
    }

    // ── ConfigTurno ───────────────────────────────────────────────────────────
    private static void ConfigurarConfigTurno(ModelBuilder mb)
    {
        mb.Entity<ConfigTurno>(e =>
        {
            e.ToTable("TBL_ROCLAND_RELEVO_CONFIG_TURNOS");

            e.HasKey(x => x.Id);

            e.HasIndex(x => x.Nombre)
             .IsUnique();

            e.Property(x => x.Nombre).HasMaxLength(30).IsRequired();
            e.Property(x => x.HoraInicioSaliente).HasColumnType("time");
            e.Property(x => x.HoraFinSaliente).HasColumnType("time");
            e.Property(x => x.HoraInicioEntrante).HasColumnType("time");
            e.Property(x => x.HoraFinEntrante).HasColumnType("time");
            e.Property(x => x.FechaCreacion).HasColumnType("datetime2");
            e.Property(x => x.FechaModificacion).HasColumnType("datetime2");

            e.HasMany(x => x.Relevos)
             .WithOne(x => x.ConfigTurno)
             .HasForeignKey(x => x.ConfigTurnoId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // ── ChecklistPunto ────────────────────────────────────────────────────────
    private static void ConfigurarChecklistPunto(ModelBuilder mb)
    {
        mb.Entity<ChecklistPunto>(e =>
        {
            e.ToTable("TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS");

            e.HasKey(x => x.Id);

            e.Property(x => x.Categoria).HasMaxLength(100).IsRequired();
            e.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            e.Property(x => x.Descripcion).HasMaxLength(300);
            e.Property(x => x.FechaCreacion).HasColumnType("datetime2");
            e.Property(x => x.FechaModificacion).HasColumnType("datetime2");

            e.HasMany(x => x.Respuestas)
             .WithOne(x => x.Punto)
             .HasForeignKey(x => x.PuntoId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasMany(x => x.Incidencias)
             .WithOne(x => x.Punto)
             .HasForeignKey(x => x.PuntoId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // ── Relevo ────────────────────────────────────────────────────────────────
    private static void ConfigurarRelevo(ModelBuilder mb)
    {
        mb.Entity<Relevo>(e =>
        {
            e.ToTable("TBL_ROCLAND_RELEVO_RELEVOS");

            e.HasKey(x => x.Id);

            e.HasIndex(x => new { x.ConfigTurnoId, x.Fecha })
             .IsUnique()
             .HasDatabaseName("UQ_RELEVO_TurnoDia");

            e.HasIndex(x => x.Fecha)
             .HasDatabaseName("IX_RELEVO_RELEVOS_Fecha");

            e.Property(x => x.Estado).HasMaxLength(20).IsRequired();
            e.Property(x => x.Fecha).HasColumnType("date");
            e.Property(x => x.FechaCreacion).HasColumnType("datetime2");
            e.Property(x => x.FechaModificacion).HasColumnType("datetime2");

            e.ToTable(t => t.HasCheckConstraint(
                "CK_RELEVOS_Estado",
                "Estado IN ('Pendiente','EnCurso','Completado','Incompleto')"));

            e.HasMany(x => x.Participantes)
             .WithOne(x => x.Relevo)
             .HasForeignKey(x => x.RelevoId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasMany(x => x.Incidencias)
             .WithOne(x => x.Relevo)
             .HasForeignKey(x => x.RelevoId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // ── Participante ──────────────────────────────────────────────────────────
    private static void ConfigurarParticipante(ModelBuilder mb)
    {
        mb.Entity<Participante>(e =>
        {
            e.ToTable("TBL_ROCLAND_RELEVO_PARTICIPANTES");

            e.HasKey(x => x.Id);

            e.HasIndex(x => new { x.RelevoId, x.Rol })
             .IsUnique()
             .HasDatabaseName("UQ_PARTICIPANTE_RelevoRol");

            e.HasIndex(x => x.RelevoId)
             .HasDatabaseName("IX_RELEVO_PART_Relevo");

            e.Property(x => x.Rol).HasMaxLength(20).IsRequired();
            e.Property(x => x.Estado).HasMaxLength(20).IsRequired();
            e.Property(x => x.FirmaBase64).HasColumnType("nvarchar(max)");
            e.Property(x => x.Observaciones).HasMaxLength(500);
            e.Property(x => x.FechaInicio).HasColumnType("datetime2");
            e.Property(x => x.FechaFin).HasColumnType("datetime2");
            e.Property(x => x.FechaCreacion).HasColumnType("datetime2");
            e.Property(x => x.FechaModificacion).HasColumnType("datetime2");

            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_PART_Rol", "Rol IN ('Saliente','Entrante')");
                t.HasCheckConstraint("CK_PART_Estado", "Estado IN ('Pendiente','EnCurso','Completado','Expirado')");
            });

            e.HasMany(x => x.Respuestas)
             .WithOne(x => x.Participante)
             .HasForeignKey(x => x.ParticipanteId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // ── ChecklistRespuesta ────────────────────────────────────────────────────
    private static void ConfigurarChecklistRespuesta(ModelBuilder mb)
    {
        mb.Entity<ChecklistRespuesta>(e =>
        {
            e.ToTable("TBL_ROCLAND_RELEVO_CHECKLIST_RESPUESTAS");

            e.HasKey(x => x.Id);

            e.HasIndex(x => new { x.ParticipanteId, x.PuntoId })
             .IsUnique()
             .HasDatabaseName("UQ_RESP_ParticipantePunto");

            e.Property(x => x.Comentario).HasMaxLength(500);
            e.Property(x => x.FechaRespuesta).HasColumnType("datetime2");

            // Las FK se configuran desde los lados Participante y ChecklistPunto
        });
    }

    // ── Incidencia ────────────────────────────────────────────────────────────
    private static void ConfigurarIncidencia(ModelBuilder mb)
    {
        mb.Entity<Incidencia>(e =>
        {
            e.ToTable("TBL_ROCLAND_RELEVO_INCIDENCIAS");

            e.HasKey(x => x.Id);

            e.HasIndex(x => x.Estado)
             .HasDatabaseName("IX_RELEVO_INC_Estado");

            e.HasIndex(x => x.RelevoId)
             .HasDatabaseName("IX_RELEVO_INC_Relevo");

            e.Property(x => x.TipoOrigen).HasMaxLength(20).IsRequired();
            e.Property(x => x.Descripcion).HasMaxLength(500);
            e.Property(x => x.MimeType).HasMaxLength(50);
            e.Property(x => x.Foto).HasColumnType("varbinary(max)");
            e.Property(x => x.Estado).HasMaxLength(20).IsRequired();
            e.Property(x => x.NotaResolucion).HasMaxLength(500);
            e.Property(x => x.FechaResolucion).HasColumnType("datetime2");
            e.Property(x => x.FechaCreacion).HasColumnType("datetime2");
            e.Property(x => x.FechaModificacion).HasColumnType("datetime2");

            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_INC_TipoOrigen", "TipoOrigen IN ('NoOk','Discrepancia')");
                t.HasCheckConstraint("CK_INC_Estado", "Estado IN ('Abierta','Resuelta')");
            });
        });
    }

    private static void ConfigurarAsignacionBase(ModelBuilder mb)
    {
        mb.Entity<AsignacionBase>(e =>
        {
            e.ToTable("TBL_ROCLAND_RELEVO_ASIGNACION_BASE");

            e.HasKey(x => x.Id);

            e.HasIndex(x => new { x.ConfigTurnoId, x.Rol, x.FechaVigenciaDesde })
             .IsUnique()
             .HasDatabaseName("UQ_AsignacionBase_TurnoRolFecha");

            e.HasIndex(x => new { x.ConfigTurnoId, x.Rol })
             .HasDatabaseName("IX_AsigBase_TurnoRol");

            e.Property(x => x.Rol).HasMaxLength(20).IsRequired();
            e.Property(x => x.FechaVigenciaDesde).HasColumnType("date");
            e.Property(x => x.FechaVigenciaHasta).HasColumnType("date");
            e.Property(x => x.FechaCreacion).HasColumnType("datetime2");

            // Relaciones
            e.HasOne(x => x.ConfigTurno)
             .WithMany(t => t.Asignaciones)
             .HasForeignKey(x => x.ConfigTurnoId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Perfil)
             .WithMany(p => p.AsignacionesBase)
             .HasForeignKey(x => x.PerfilId)
             .OnDelete(DeleteBehavior.Restrict);

            // Restricción CHECK (opcional, ya existe en BD)
            e.ToTable(t => t.HasCheckConstraint("CK_ASIG_Rol", "Rol IN ('Saliente','Entrante')"));
        });
    }
}