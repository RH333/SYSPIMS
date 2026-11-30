-- =====================================================================================
--  SYSPIMS - Migración 01: seguridad del acceso y corrección del modelo de datos
--  Base de datos: barcode (MySQL / MariaDB)
--
--  Ejecutar UNA sola vez y con un respaldo previo:
--      mysqldump -u root -p barcode > barcode_respaldo_antes_migracion_01.sql
--      mysql -u root -p barcode < migracion_01_seguridad_y_modelo.sql
--
--  Qué hace:
--   1. Unifica la identidad en la tabla `usuarios` y elimina la tabla `logins`.
--   2. Renombra `usuarios.Password` a `PasswordHash` y la amplía para alojar el hash.
--   3. Convierte `ingresos.Precio` de texto a decimal.
--   4. Agrega `egresos.PrecioUnitario` para conservar el valor histórico de cada salida.
--   5. Agrega `productos.Rendija` como ubicación actual del producto.
--   6. Agrega los índices que faltaban.
-- =====================================================================================

-- ATENCIÓN: MySQL y MariaDB hacen commit implícito en cada sentencia DDL
-- (ALTER TABLE, DROP TABLE). Este script NO puede revertirse con ROLLBACK:
-- la única vuelta atrás es el respaldo indicado arriba. Verifíquelo antes de ejecutar.

-- -------------------------------------------------------------------------------------
-- 1. Identidad unificada
-- -------------------------------------------------------------------------------------
-- Antes la contraseña vivía duplicada en `usuarios` y en `logins`, y al editar un
-- usuario solo se actualizaba una de las dos tablas.

-- Traslada a `usuarios` cualquier cuenta que exista únicamente en `logins`.
INSERT INTO `usuarios` (`Nombre`, `Correo`, `Password`, `categoria`)
SELECT l.`username`, l.`username`, l.`password`,
       CASE WHEN l.`EsAdmin` = 1 THEN 'Administrator' ELSE 'Operario' END
FROM `logins` l
WHERE NOT EXISTS (SELECT 1 FROM `usuarios` u WHERE u.`Correo` = l.`username`);

DROP TABLE IF EXISTS `logins`;

-- -------------------------------------------------------------------------------------
-- 2. Contraseñas cifradas
-- -------------------------------------------------------------------------------------
-- El hash de PasswordHasher (PBKDF2) ocupa unos 84 caracteres en Base64.
ALTER TABLE `usuarios`
    CHANGE COLUMN `Password` `PasswordHash` VARCHAR(255) NOT NULL;

-- Correo único: es la credencial de inicio de sesión.
UPDATE `usuarios` SET `Correo` = CONCAT('sin-correo-', `Id`) WHERE `Correo` IS NULL OR `Correo` = '';
ALTER TABLE `usuarios`
    MODIFY COLUMN `Correo` VARCHAR(255) NOT NULL,
    MODIFY COLUMN `categoria` VARCHAR(50) NOT NULL DEFAULT 'Operario';
-- Falla a propósito si hubiera correos repetidos: conviene resolverlos a mano
-- antes que perder silenciosamente una cuenta.
SELECT COUNT(*) INTO @correos_duplicados
FROM (SELECT `Correo` FROM `usuarios` GROUP BY `Correo` HAVING COUNT(*) > 1) d;
SET @sql := IF(@correos_duplicados > 0,
    'SELECT ''Hay correos duplicados en usuarios: resuélvalos antes de continuar'' AS error_migracion',
    'ALTER TABLE `usuarios` ADD UNIQUE INDEX `IX_usuarios_Correo` (`Correo`)');
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

-- NOTA: las contraseñas existentes quedan en texto plano hasta el primer inicio de
-- sesión de cada usuario. La aplicación detecta ese caso, valida la contraseña y la
-- reemplaza por su hash automáticamente (ver LoginController.ContraseñaValidaAsync).
-- Una vez que todos los usuarios hayan entrado al menos una vez, puede verificarse con:
--     SELECT Id, Correo FROM usuarios WHERE PasswordHash NOT LIKE 'AQAAAA%';
-- y eliminarse ese bloque de compatibilidad del código.

-- -------------------------------------------------------------------------------------
-- 3. Precio de ingreso numérico
-- -------------------------------------------------------------------------------------
-- Estaba declarado como VARCHAR, de modo que la validación de rango no se aplicaba y
-- el valor debía convertirse a mano en cada lectura.
UPDATE `ingresos` SET `Precio` = '0' WHERE `Precio` IS NULL OR `Precio` = '';
ALTER TABLE `ingresos`
    MODIFY COLUMN `Precio` DECIMAL(10,2) NOT NULL DEFAULT 0.00;

ALTER TABLE `ingresos`
    MODIFY COLUMN `Nombre` VARCHAR(255) NOT NULL,
    MODIFY COLUMN `RendijaDestino` VARCHAR(50) NULL;

-- -------------------------------------------------------------------------------------
-- 4. Valor histórico de cada salida
-- -------------------------------------------------------------------------------------
-- El reporte de ventas tomaba el precio vigente del producto, por lo que un cambio de
-- precio reescribía el histórico ya cerrado.
ALTER TABLE `egresos`
    ADD COLUMN `PrecioUnitario` DECIMAL(10,2) NOT NULL DEFAULT 0.00 AFTER `cantidad`;

-- Carga inicial: se usa el precio actual del producto como mejor aproximación
-- disponible para los movimientos ya registrados.
UPDATE `egresos` e
    JOIN `productos` p ON p.`id` = e.`ProductoId`
SET e.`PrecioUnitario` = p.`precio`
WHERE e.`PrecioUnitario` = 0.00;

-- -------------------------------------------------------------------------------------
-- 5. Ubicación como dato del producto
-- -------------------------------------------------------------------------------------
-- Antes la rendija se leía del último ingreso y el módulo de posiciones modificaba ese
-- registro histórico para "mover" el producto.
ALTER TABLE `productos`
    ADD COLUMN `Rendija` VARCHAR(50) NULL AFTER `StockActual`;

-- Se toma como ubicación inicial la del ingreso más reciente de cada producto.
UPDATE `productos` p
    JOIN (
        SELECT i.`CodigoProducto`, i.`RendijaDestino`
        FROM `ingresos` i
        JOIN (
            SELECT `CodigoProducto`, MAX(`FechaHora`) AS ultima
            FROM `ingresos`
            GROUP BY `CodigoProducto`
        ) u ON u.`CodigoProducto` = i.`CodigoProducto` AND u.`ultima` = i.`FechaHora`
        GROUP BY i.`CodigoProducto`, i.`RendijaDestino`
    ) x ON x.`CodigoProducto` = p.`CodigoProducto`
SET p.`Rendija` = x.`RendijaDestino`;

-- Si el módulo de posiciones ya registró movimientos, el último manda.
UPDATE `productos` p
    JOIN (
        SELECT s.`CodigoProducto`, s.`rendija_destino`
        FROM `posiciones` s
        JOIN (
            SELECT `CodigoProducto`, MAX(`FechaHora`) AS ultima
            FROM `posiciones`
            GROUP BY `CodigoProducto`
        ) t ON t.`CodigoProducto` = s.`CodigoProducto` AND t.`ultima` = s.`FechaHora`
        GROUP BY s.`CodigoProducto`, s.`rendija_destino`
    ) y ON y.`CodigoProducto` = p.`CodigoProducto`
SET p.`Rendija` = y.`rendija_destino`;

-- -------------------------------------------------------------------------------------
-- 6. Restricciones e índices
-- -------------------------------------------------------------------------------------
-- `rendija_origen` era un ENUM('A','B','C'), incompatible con rendijas nuevas.
ALTER TABLE `posiciones`
    MODIFY COLUMN `rendija_origen` VARCHAR(50) NOT NULL,
    MODIFY COLUMN `rendija_destino` VARCHAR(50) NOT NULL;

ALTER TABLE `productos`
    MODIFY COLUMN `CodigoProducto` VARCHAR(255) NOT NULL,
    MODIFY COLUMN `StockActual` INT NOT NULL DEFAULT 0;

-- Índices para las consultas de los reportes.
-- Se crean solo si no existen, para que el script tolere una segunda ejecución.
SET @existe := (SELECT COUNT(*) FROM information_schema.statistics
                WHERE table_schema = DATABASE() AND table_name = 'ingresos'
                  AND index_name = 'IX_ingresos_FechaHora');
SET @sql := IF(@existe = 0,
    'ALTER TABLE `ingresos` ADD INDEX `IX_ingresos_FechaHora` (`FechaHora`)', 'DO 0');
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.statistics
                WHERE table_schema = DATABASE() AND table_name = 'egresos'
                  AND index_name = 'IX_egresos_FechaHora');
SET @sql := IF(@existe = 0,
    'ALTER TABLE `egresos` ADD INDEX `IX_egresos_FechaHora` (`FechaHora`)', 'DO 0');
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

-- =====================================================================================
--  Verificación posterior
-- =====================================================================================
-- SELECT Id, Nombre, Correo, categoria,
--        CASE WHEN PasswordHash LIKE 'AQAAAA%' THEN 'cifrada' ELSE 'PENDIENTE' END AS estado
-- FROM usuarios;
--
-- SHOW COLUMNS FROM ingresos LIKE 'Precio';        -- debe ser decimal(10,2)
-- SHOW COLUMNS FROM egresos  LIKE 'PrecioUnitario';
-- SHOW COLUMNS FROM productos LIKE 'Rendija';
-- SHOW TABLES LIKE 'logins';                        -- no debe devolver filas
