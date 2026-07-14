-- 1. Ver los usuarios globales del sistema
SELECT Id, NombreCompleto, Username 
FROM TBL_ROCLAND_SUPERADMIN_USUARIOS;

-- 2. Ver los perfiles asignados al módulo de Guardia Relevo
SELECT Id, SuperAdminUsuarioId, Turno, NumeroEmpleado 
FROM TBL_ROCLAND_RELEVO_PERFILES;

-- 3. Ver cómo están configurados los turnos y sus ventanas de tiempo
SELECT Id, Nombre, HoraInicioSaliente, HoraFinSaliente, HoraInicioEntrante, HoraFinEntrante 
FROM TBL_ROCLAND_RELEVO_CONFIG_TURNOS;

-- 4. Ver los puntos del checklist que van a contestar
SELECT Id, Nombre, Categoria, Orden 
FROM TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS;

-- 5. (Opcional) Ver si se creó bien tu relevo y participante en las pruebas de hoy
SELECT * FROM TBL_ROCLAND_RELEVO_RELEVOS WHERE Fecha = CAST(GETDATE() AS DATE);
SELECT * FROM TBL_ROCLAND_RELEVO_PARTICIPANTES;

/* 1. ASIGNAR LOS PERFILES CORRECTOS A LOS GUARDIAS (CORREGIDO) */

-- Asegurar que Alan (UsuarioId 2 - alangm16) sea el Guardia Nocturno
IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_RELEVO_PERFILES WHERE SuperAdminUsuarioId = 2)
BEGIN
    INSERT INTO TBL_ROCLAND_RELEVO_PERFILES (SuperAdminUsuarioId, NombreCompleto, Turno, Activo, FechaCreacion, CreadoPor)
    VALUES (2, 'Alan Yahir Gómez Mireles', 'Nocturno', 1, GETDATE(), 1);
END
ELSE
BEGIN
    UPDATE TBL_ROCLAND_RELEVO_PERFILES 
    SET Turno = 'Nocturno', NombreCompleto = 'Alan Yahir Gómez Mireles' 
    WHERE SuperAdminUsuarioId = 2;
END

-- Asegurar que Arturo (UsuarioId 3 - artmar) sea el Guardia Diurno
IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_RELEVO_PERFILES WHERE SuperAdminUsuarioId = 3)
BEGIN
    INSERT INTO TBL_ROCLAND_RELEVO_PERFILES (SuperAdminUsuarioId, NombreCompleto, Turno, Activo, FechaCreacion, CreadoPor)
    VALUES (3, 'Arturo Roberto Martínez Márquez', 'Diurno', 1, GETDATE(), 1);
END
ELSE
BEGIN
    UPDATE TBL_ROCLAND_RELEVO_PERFILES 
    SET Turno = 'Diurno', NombreCompleto = 'Arturo Roberto Martínez Márquez' 
    WHERE SuperAdminUsuarioId = 3;
END

/* 2. LIMPIAR LAS PRUEBAS DE HOY PARA INICIAR FRESCOS */

-- Borramos respuestas, participantes y el relevo de hoy para evitar conflictos con el bypass
DELETE FROM TBL_ROCLAND_RELEVO_CHECKLIST_RESPUESTAS 
WHERE ParticipanteId IN (
    SELECT Id FROM TBL_ROCLAND_RELEVO_PARTICIPANTES 
    WHERE RelevoId IN (SELECT Id FROM TBL_ROCLAND_RELEVO_RELEVOS WHERE Fecha = CAST(GETDATE() AS DATE))
);

DELETE FROM TBL_ROCLAND_RELEVO_PARTICIPANTES 
WHERE RelevoId IN (SELECT Id FROM TBL_ROCLAND_RELEVO_RELEVOS WHERE Fecha = CAST(GETDATE() AS DATE));

DELETE FROM TBL_ROCLAND_RELEVO_RELEVOS 
WHERE Fecha = CAST(GETDATE() AS DATE);


---

-- 1. Ver el relevo activo de hoy y su estado
SELECT Id, ConfigTurnoId, Fecha, Estado 
FROM TBL_ROCLAND_RELEVO_RELEVOS 
WHERE Fecha = CAST(GETDATE() AS DATE);

-- 2. Ver a TODOS los participantes que se ataron a ese relevo
SELECT 
    p.Id AS ParticipanteId, 
    p.RelevoId,
    perf.NombreCompleto AS Guardia,
    p.Rol, 
    p.Estado, 
    p.FechaInicio, 
    p.FechaFin
FROM TBL_ROCLAND_RELEVO_PARTICIPANTES p
JOIN TBL_ROCLAND_RELEVO_PERFILES perf ON p.PerfilId = perf.Id
WHERE p.RelevoId IN (SELECT Id FROM TBL_ROCLAND_RELEVO_RELEVOS WHERE Fecha = CAST(GETDATE() AS DATE));

-- 3. Ver cuántas respuestas guardó cada participante
SELECT 
    ParticipanteId, 
    COUNT(*) AS TotalRespuestas
FROM TBL_ROCLAND_RELEVO_CHECKLIST_RESPUESTAS
WHERE ParticipanteId IN (
    SELECT Id FROM TBL_ROCLAND_RELEVO_PARTICIPANTES 
    WHERE RelevoId IN (SELECT Id FROM TBL_ROCLAND_RELEVO_RELEVOS WHERE Fecha = CAST(GETDATE() AS DATE))
)
GROUP BY ParticipanteId;

DELETE FROM TBL_ROCLAND_RELEVO_CHECKLIST_RESPUESTAS;
DELETE FROM TBL_ROCLAND_RELEVO_PARTICIPANTES;
DELETE FROM TBL_ROCLAND_RELEVO_RELEVOS;

select * from TBL_ROCLAND_RELEVO_PERFILES

select * from TBL_ROCLAND_SUPERADMIN_USUARIOS

insert into TBL_ROCLAND_RELEVO_PERFILES (SuperAdminUsuarioId, NombreCompleto, Turno, Activo, FechaCreacion, CreadoPor)
values (1, 'SuperAdmin', null, 1, GETDATE(), 1)


---------

SELECT Id, Nombre, 
       HoraInicioSaliente, HoraFinSaliente,
       HoraInicioEntrante, HoraFinEntrante,
       Activo
FROM TBL_ROCLAND_RELEVO_CONFIG_TURNOS;

SELECT Id, NombreCompleto, NumeroEmpleado, Turno, Activo
FROM TBL_ROCLAND_RELEVO_PERFILES;

SELECT ab.Id, ct.Nombre AS Turno, ab.Rol, p.NombreCompleto AS Guardia,
       ab.FechaVigenciaDesde, ab.FechaVigenciaHasta, ab.Activo
FROM TBL_ROCLAND_RELEVO_ASIGNACION_BASE ab
JOIN TBL_ROCLAND_RELEVO_CONFIG_TURNOS ct ON ab.ConfigTurnoId = ct.Id
JOIN TBL_ROCLAND_RELEVO_PERFILES p ON ab.PerfilId = p.Id
ORDER BY ct.Nombre, ab.Rol;

SELECT r.Id, r.Fecha, ct.Nombre AS Turno, r.Estado
FROM TBL_ROCLAND_RELEVO_RELEVOS r
JOIN TBL_ROCLAND_RELEVO_CONFIG_TURNOS ct ON r.ConfigTurnoId = ct.Id
ORDER BY r.Fecha DESC, ct.Nombre;

SELECT r.Id AS RelevoId, r.Fecha, ct.Nombre AS Turno,
       part.Rol, p.NombreCompleto AS Guardia, part.Estado,
       part.FechaInicio, part.FechaFin
FROM TBL_ROCLAND_RELEVO_PARTICIPANTES part
JOIN TBL_ROCLAND_RELEVO_RELEVOS r ON part.RelevoId = r.Id
JOIN TBL_ROCLAND_RELEVO_CONFIG_TURNOS ct ON r.ConfigTurnoId = ct.Id
JOIN TBL_ROCLAND_RELEVO_PERFILES p ON part.PerfilId = p.Id
ORDER BY r.Fecha DESC, ct.Nombre, part.Rol;

-- Ver la hora UTC actual en el servidor
SELECT GETUTCDATE() AS HoraUTC;


SELECT 
    GETDATE() AS HoraLocalServidor,
    GETUTCDATE() AS HoraUTC,
    CAST(GETDATE() AS DATE) AS FechaLocalHoy,
    CAST(GETUTCDATE() AS DATE) AS FechaUTCHoy;

    SELECT Id, Nombre, 
       HoraInicioSaliente, HoraFinSaliente,
       HoraInicioEntrante, HoraFinEntrante,
       Activo
FROM TBL_ROCLAND_RELEVO_CONFIG_TURNOS;

SELECT r.Id, r.Fecha, r.ConfigTurnoId, r.Estado, ct.Nombre AS Turno
FROM TBL_ROCLAND_RELEVO_RELEVOS r
JOIN TBL_ROCLAND_RELEVO_CONFIG_TURNOS ct ON r.ConfigTurnoId = ct.Id
WHERE ct.Nombre = 'Nocturno' AND r.Fecha = CAST(GETUTCDATE() AS DATE);

SELECT p.Id AS ParticipanteId, p.RelevoId, p.PerfilId, 
       p.Rol, p.Estado, p.FechaInicio, p.FechaFin
FROM TBL_ROCLAND_RELEVO_PARTICIPANTES p
JOIN TBL_ROCLAND_RELEVO_RELEVOS r ON p.RelevoId = r.Id
JOIN TBL_ROCLAND_RELEVO_CONFIG_TURNOS ct ON r.ConfigTurnoId = ct.Id
WHERE ct.Nombre = 'Nocturno' AND r.Fecha = CAST(GETUTCDATE() AS DATE);

SELECT ab.Id, ab.ConfigTurnoId, ab.Rol, ab.PerfilId, 
       pf.NombreCompleto, ab.FechaVigenciaDesde, ab.FechaVigenciaHasta, ab.Activo
FROM TBL_ROCLAND_RELEVO_ASIGNACION_BASE ab
JOIN TBL_ROCLAND_RELEVO_PERFILES pf ON ab.PerfilId = pf.Id
WHERE ab.PerfilId = 5 
  AND ab.ConfigTurnoId = (SELECT Id FROM TBL_ROCLAND_RELEVO_CONFIG_TURNOS WHERE Nombre = 'Nocturno')
  AND ab.Activo = 1
  AND CAST(GETUTCDATE() AS DATE) >= ab.FechaVigenciaDesde
  AND (ab.FechaVigenciaHasta IS NULL OR CAST(GETUTCDATE() AS DATE) <= ab.FechaVigenciaHasta);

  SELECT Id, NombreCompleto, Activo FROM TBL_ROCLAND_RELEVO_PERFILES;

  DECLARE @HoraUTC TIME = CAST(GETUTCDATE() AS TIME);
SELECT Id, Nombre,
       CASE 
           WHEN @HoraUTC >= HoraInicioSaliente AND @HoraUTC <= HoraFinSaliente THEN 'Saliente'
           WHEN @HoraUTC >= HoraInicioEntrante AND @HoraUTC <= HoraFinEntrante THEN 'Entrante'
           ELSE 'Ninguno'
       END AS RolActivo
FROM TBL_ROCLAND_RELEVO_CONFIG_TURNOS
WHERE Activo = 1
  AND (
      (@HoraUTC >= HoraInicioSaliente AND @HoraUTC <= HoraFinSaliente)
      OR (@HoraUTC >= HoraInicioEntrante AND @HoraUTC <= HoraFinEntrante)
  );

  UPDATE TBL_ROCLAND_RELEVO_CONFIG_TURNOS
SET HoraInicioSaliente = '23:00',
    HoraFinSaliente    = '23:30',
    HoraInicioEntrante = '23:30',
    HoraFinEntrante     = '00:00'
WHERE Nombre = 'Nocturno';


-------------------------


-- 1. Ver la hora UTC actual del servidor
SELECT GETUTCDATE();

-- 2. Ver el turno nocturno con sus horarios UTC
SELECT * FROM TBL_ROCLAND_RELEVO_CONFIG_TURNOS WHERE Nombre = 'Nocturno';

-- 3. Ver los relevos nocturnos para la fecha UTC de hoy
SELECT r.Id, r.Fecha, r.Estado, ct.Nombre
FROM TBL_ROCLAND_RELEVO_RELEVOS r
JOIN TBL_ROCLAND_RELEVO_CONFIG_TURNOS ct ON r.ConfigTurnoId = ct.Id
WHERE ct.Nombre = 'Nocturno' AND r.Fecha = CAST(GETUTCDATE() AS DATE);

-- 4. Ver los participantes del relevo nocturno (Alan como Entrante)
SELECT p.*, pf.NombreCompleto
FROM TBL_ROCLAND_RELEVO_PARTICIPANTES p
JOIN TBL_ROCLAND_RELEVO_RELEVOS r ON p.RelevoId = r.Id
JOIN TBL_ROCLAND_RELEVO_PERFILES pf ON p.PerfilId = pf.Id
WHERE pf.NombreCompleto LIKE '%Alan%' AND r.Fecha = CAST(GETUTCDATE() AS DATE);

UPDATE TBL_ROCLAND_RELEVO_PARTICIPANTES
SET Estado = 'EnCurso', FechaInicio = GETUTCDATE()
WHERE Id = (SELECT p.Id FROM TBL_ROCLAND_RELEVO_PARTICIPANTES p
            JOIN TBL_ROCLAND_RELEVO_RELEVOS r ON p.RelevoId = r.Id
            JOIN TBL_ROCLAND_RELEVO_PERFILES pf ON p.PerfilId = pf.Id
            WHERE pf.NombreCompleto LIKE '%Alan%' AND r.Fecha = CAST(GETUTCDATE() AS DATE)
            AND p.Rol = 'Entrante');

            -- Cambiar estado del participante de Alan a 'EnCurso' y registrar la hora de inicio
UPDATE TBL_ROCLAND_RELEVO_PARTICIPANTES
SET Estado = 'EnCurso', FechaInicio = GETUTCDATE()
WHERE Id = 8;  -- participanteId de Alan en el relevo nocturno