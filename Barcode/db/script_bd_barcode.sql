-- MariaDB dump 10.19  Distrib 10.4.32-MariaDB, for Win64 (AMD64)
--
-- Host: 127.0.0.1    Database: barcode
-- ------------------------------------------------------
-- Server version	10.4.32-MariaDB

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!40101 SET NAMES utf8mb4 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Current Database: `barcode`
--

/*!40000 DROP DATABASE IF EXISTS `barcode`*/;

CREATE DATABASE /*!32312 IF NOT EXISTS*/ `barcode` /*!40100 DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci */;

USE `barcode`;

--
-- Table structure for table `egresos`
--

DROP TABLE IF EXISTS `egresos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `egresos` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `CodigoProducto` varchar(255) DEFAULT NULL,
  `ProductoId` int(11) DEFAULT NULL,
  `cantidad` int(11) NOT NULL,
  `PrecioUnitario` decimal(10,2) NOT NULL DEFAULT 0.00,
  `FechaHora` datetime DEFAULT NULL,
  `UsuarioId` int(11) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `codigo_producto` (`CodigoProducto`),
  KEY `FK_Ventas_Usuarios` (`UsuarioId`),
  KEY `FK_Egresos_Productos` (`ProductoId`),
  KEY `IX_egresos_FechaHora` (`FechaHora`),
  CONSTRAINT `FK_Egresos_Productos` FOREIGN KEY (`ProductoId`) REFERENCES `productos` (`id`),
  CONSTRAINT `FK_Ventas_Usuarios` FOREIGN KEY (`UsuarioId`) REFERENCES `usuarios` (`Id`),
  CONSTRAINT `egresos_ibfk_1` FOREIGN KEY (`CodigoProducto`) REFERENCES `productos` (`CodigoProducto`)
) ENGINE=InnoDB AUTO_INCREMENT=28 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `egresos`
--

LOCK TABLES `egresos` WRITE;
/*!40000 ALTER TABLE `egresos` DISABLE KEYS */;
INSERT INTO `egresos` VALUES (21,'123456789',20,10,20.00,'2024-11-27 13:40:20',9),(22,'987654321',22,6,12.00,'2024-11-27 13:43:36',9),(23,'555666777',21,10,20.00,'2024-11-27 14:16:38',9),(25,'123456789',20,10,20.00,'2024-11-27 15:11:17',9),(26,'555666777',21,20,20.00,'2024-11-27 16:20:08',11),(27,'465256416',25,10,10.00,'2025-02-24 22:06:23',9);
/*!40000 ALTER TABLE `egresos` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `ingresos`
--

DROP TABLE IF EXISTS `ingresos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `ingresos` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `CodigoProducto` varchar(255) DEFAULT NULL,
  `cantidad` int(11) NOT NULL,
  `FechaHora` datetime DEFAULT NULL,
  `RendijaDestino` varchar(50) DEFAULT NULL,
  `Descripcion` varchar(255) DEFAULT NULL,
  `Nombre` varchar(255) NOT NULL,
  `Precio` decimal(10,2) NOT NULL DEFAULT 0.00,
  `UsuarioId` int(11) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `codigo_producto` (`CodigoProducto`),
  KEY `FK_Ingresos_Usuarios` (`UsuarioId`),
  KEY `IX_ingresos_FechaHora` (`FechaHora`),
  CONSTRAINT `FK_Ingresos_Usuarios` FOREIGN KEY (`UsuarioId`) REFERENCES `usuarios` (`Id`),
  CONSTRAINT `ingresos_ibfk_1` FOREIGN KEY (`CodigoProducto`) REFERENCES `productos` (`CodigoProducto`)
) ENGINE=InnoDB AUTO_INCREMENT=158 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `ingresos`
--

LOCK TABLES `ingresos` WRITE;
/*!40000 ALTER TABLE `ingresos` DISABLE KEYS */;
INSERT INTO `ingresos` VALUES (22,'123456789',200,'2024-11-27 13:35:54','C','Guantes polvoreados y esterilizados','Guantes de Nitrilo para examen Cranberry',20.00,9),(23,'123456789',300,'2024-11-27 13:37:59','B','Mandil descartable cruzado de uso hospitalario','Mandil Descartable No Estéril Endomedic',15.00,9),(24,'555666777',600,'2024-11-27 13:39:40','B','Adhesivo de baja viscosidad de secado rápido ','Sellador Adhesivo de Poliuretano 3M',20.00,9),(25,'987654321',800,'2024-11-27 13:42:54','B','Mandil descartable cruzado de uso hospitalario con amarre interno y externo','Mandil Descartable No Estéril Endomedic',12.00,9),(26,'587654321707',1000,'2024-11-27 15:07:44','B','Panadol','Pastillas',3.00,9),(27,'465132165',150,'2024-11-27 16:19:28','B','prueba 1','Prueba',10.00,11),(28,'465256416',100,'2025-02-24 22:04:25','C','Inyectables de todo tipo','Inyectables',10.00,9),(29,'123456789',5,'2026-09-15 22:58:04','C','Prueba de verificacion','Guantes de Nitrilo para examen Cranberry',20.00,9),(135,'7750000000014',100,'2026-10-05 21:31:39','B','Guantes de odontólogo ','Guantes de nitrilo Cranberry azul',25.00,11),(136,'456165498',150,'2026-10-18 19:01:02','A','Inserción de prueba1','Prueba1',10.00,9);
/*!40000 ALTER TABLE `ingresos` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `posiciones`
--

DROP TABLE IF EXISTS `posiciones`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `posiciones` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `CodigoProducto` varchar(255) DEFAULT NULL,
  `rendija_origen` varchar(50) NOT NULL,
  `FechaHora` datetime DEFAULT NULL,
  `rendija_destino` varchar(50) NOT NULL,
  `UsuarioId` int(11) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `codigo_producto` (`CodigoProducto`),
  KEY `FK_Posiciones_Usuarios` (`UsuarioId`),
  CONSTRAINT `FK_Posiciones_Usuarios` FOREIGN KEY (`UsuarioId`) REFERENCES `usuarios` (`Id`),
  CONSTRAINT `posiciones_ibfk_1` FOREIGN KEY (`CodigoProducto`) REFERENCES `productos` (`CodigoProducto`)
) ENGINE=InnoDB AUTO_INCREMENT=11 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `posiciones`
--

LOCK TABLES `posiciones` WRITE;
/*!40000 ALTER TABLE `posiciones` DISABLE KEYS */;
INSERT INTO `posiciones` VALUES (7,'555666777','C','2024-11-27 13:43:51','B',9),(8,'123456789','A','2024-11-27 15:12:22','B',9),(9,'123456789','B','2024-11-27 16:22:02','C',11),(10,'465256416','B','2025-02-24 22:07:06','C',9);
/*!40000 ALTER TABLE `posiciones` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `productos`
--

DROP TABLE IF EXISTS `productos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `productos` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `CodigoProducto` varchar(255) NOT NULL,
  `nombre` varchar(255) NOT NULL,
  `descripcion` text DEFAULT NULL,
  `precio` decimal(10,2) NOT NULL,
  `StockActual` int(11) NOT NULL DEFAULT 0,
  `Rendija` varchar(50) DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `codigo_producto` (`CodigoProducto`)
) ENGINE=InnoDB AUTO_INCREMENT=33 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `productos`
--

LOCK TABLES `productos` WRITE;
/*!40000 ALTER TABLE `productos` DISABLE KEYS */;
INSERT INTO `productos` VALUES (20,'123456789','Guantes de Nitrilo para examen Cranberry','Guantes polvoreados y esterilizados',20.00,485,'C'),(21,'555666777','Sellador Adhesivo de Poliuretano 3M','Adhesivo de baja viscosidad de secado rápido ',20.00,570,'B'),(22,'987654321','Mandil Descartable No Estéril Endomedic','Mandil descartable cruzado de uso hospitalario con amarre interno y externo',12.00,794,'B'),(23,'587654321707','Pastillas','Panadol',3.00,1000,'B'),(24,'465132165','Prueba','prueba 1',10.00,150,'B'),(25,'465256416','Inyectables','Inyectables de todo tipo',10.00,90,'C'),(31,'7750000000014','Guantes de nitrilo Cranberry azul','Guantes de odontólogo ',25.00,100,'A'),(32,'456165498','Prueba1','Inserción de prueba1',10.00,150,'A');
/*!40000 ALTER TABLE `productos` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `usuarios`
--

DROP TABLE IF EXISTS `usuarios`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `usuarios` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Nombre` varchar(255) NOT NULL,
  `Correo` varchar(255) NOT NULL,
  `PasswordHash` varchar(255) NOT NULL,
  `categoria` varchar(50) NOT NULL DEFAULT 'Operario',
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_usuarios_Correo` (`Correo`)
) ENGINE=InnoDB AUTO_INCREMENT=14 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `usuarios`
--

LOCK TABLES `usuarios` WRITE;
/*!40000 ALTER TABLE `usuarios` DISABLE KEYS */;
INSERT INTO `usuarios` VALUES (9,'admin','admin@prosemedic.com','AQAAAAIAAYagAAAAEC1UuwfAsr+DbcXWK6xgLUU5kM0GFsy3vRXNMjy6K9lPa12/0EWn81JhGJy4IQTPWA==','Administrator'),(11,'papu','papu@lince.com','AQAAAAIAAYagAAAAEG6p4sD6nk5Aq74QwuQGh5VaG3MxH/GH9ym/WcsZUCMoCz+mFKUVwfI2rJu0nnXNCw==','Operario');
/*!40000 ALTER TABLE `usuarios` ENABLE KEYS */;
UNLOCK TABLES;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-10-19 20:07:57
