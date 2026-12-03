/*M!999999\- enable the sandbox mode */ 
-- MariaDB dump 10.19  Distrib 10.11.10-MariaDB, for linux-systemd (x86_64)
--
-- Host: 127.0.0.1    Database: leave_management
-- ------------------------------------------------------
-- Server version	10.11.10-MariaDB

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
-- Table structure for table `Departments`
--

DROP TABLE IF EXISTS `Departments`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `Departments` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Name` varchar(80) NOT NULL,
  `Code` varchar(10) NOT NULL,
  `Description` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_Departments_Code` (`Code`)
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `Employees`
--

DROP TABLE IF EXISTS `Employees`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `Employees` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `EmployeeCode` varchar(20) NOT NULL,
  `FirstName` varchar(60) NOT NULL,
  `LastName` varchar(60) NOT NULL,
  `Email` varchar(120) NOT NULL,
  `Phone` varchar(30) DEFAULT NULL,
  `Position` varchar(80) NOT NULL,
  `HireDate` datetime(6) NOT NULL,
  `DepartmentId` int(11) NOT NULL,
  `Username` varchar(40) NOT NULL,
  `PasswordHash` varchar(200) NOT NULL,
  `Role` varchar(20) NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_Employees_EmployeeCode` (`EmployeeCode`),
  UNIQUE KEY `IX_Employees_Username` (`Username`),
  KEY `IX_Employees_DepartmentId` (`DepartmentId`),
  CONSTRAINT `FK_Employees_Departments_DepartmentId` FOREIGN KEY (`DepartmentId`) REFERENCES `Departments` (`Id`)
) ENGINE=InnoDB AUTO_INCREMENT=13 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `LeaveBalances`
--

DROP TABLE IF EXISTS `LeaveBalances`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `LeaveBalances` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `EmployeeId` int(11) NOT NULL,
  `LeaveTypeId` int(11) NOT NULL,
  `Year` int(11) NOT NULL,
  `Entitlement` decimal(6,1) NOT NULL,
  `Used` decimal(6,1) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_LeaveBalances_EmployeeId_LeaveTypeId_Year` (`EmployeeId`,`LeaveTypeId`,`Year`),
  KEY `IX_LeaveBalances_LeaveTypeId` (`LeaveTypeId`),
  CONSTRAINT `FK_LeaveBalances_Employees_EmployeeId` FOREIGN KEY (`EmployeeId`) REFERENCES `Employees` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_LeaveBalances_LeaveTypes_LeaveTypeId` FOREIGN KEY (`LeaveTypeId`) REFERENCES `LeaveTypes` (`Id`)
) ENGINE=InnoDB AUTO_INCREMENT=61 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `LeaveRequests`
--

DROP TABLE IF EXISTS `LeaveRequests`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `LeaveRequests` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `EmployeeId` int(11) NOT NULL,
  `LeaveTypeId` int(11) NOT NULL,
  `StartDate` datetime(6) NOT NULL,
  `EndDate` datetime(6) NOT NULL,
  `Days` int(11) NOT NULL,
  `Reason` varchar(500) NOT NULL,
  `Status` varchar(20) NOT NULL,
  `FiledAt` datetime(6) NOT NULL,
  `ReviewedById` int(11) DEFAULT NULL,
  `ReviewedAt` datetime(6) DEFAULT NULL,
  `ReviewRemarks` varchar(300) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_LeaveRequests_EmployeeId` (`EmployeeId`),
  KEY `IX_LeaveRequests_LeaveTypeId` (`LeaveTypeId`),
  KEY `IX_LeaveRequests_ReviewedById` (`ReviewedById`),
  CONSTRAINT `FK_LeaveRequests_Employees_EmployeeId` FOREIGN KEY (`EmployeeId`) REFERENCES `Employees` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_LeaveRequests_Employees_ReviewedById` FOREIGN KEY (`ReviewedById`) REFERENCES `Employees` (`Id`),
  CONSTRAINT `FK_LeaveRequests_LeaveTypes_LeaveTypeId` FOREIGN KEY (`LeaveTypeId`) REFERENCES `LeaveTypes` (`Id`)
) ENGINE=InnoDB AUTO_INCREMENT=11 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `LeaveTypes`
--

DROP TABLE IF EXISTS `LeaveTypes`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `LeaveTypes` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Name` varchar(60) NOT NULL,
  `Description` varchar(255) DEFAULT NULL,
  `DefaultDays` int(11) NOT NULL,
  `IsPaid` tinyint(1) NOT NULL,
  `RequiresDocument` tinyint(1) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_LeaveTypes_Name` (`Name`)
) ENGINE=InnoDB AUTO_INCREMENT=7 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `OvertimeRequests`
--

DROP TABLE IF EXISTS `OvertimeRequests`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `OvertimeRequests` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `EmployeeId` int(11) NOT NULL,
  `Date` datetime(6) NOT NULL,
  `Hours` decimal(5,2) NOT NULL,
  `Reason` varchar(500) NOT NULL,
  `Status` varchar(20) NOT NULL,
  `FiledAt` datetime(6) NOT NULL,
  `ReviewedById` int(11) DEFAULT NULL,
  `ReviewedAt` datetime(6) DEFAULT NULL,
  `ReviewRemarks` varchar(300) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_OvertimeRequests_EmployeeId` (`EmployeeId`),
  KEY `IX_OvertimeRequests_ReviewedById` (`ReviewedById`),
  CONSTRAINT `FK_OvertimeRequests_Employees_EmployeeId` FOREIGN KEY (`EmployeeId`) REFERENCES `Employees` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_OvertimeRequests_Employees_ReviewedById` FOREIGN KEY (`ReviewedById`) REFERENCES `Employees` (`Id`)
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `UndertimeRequests`
--

DROP TABLE IF EXISTS `UndertimeRequests`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `UndertimeRequests` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `EmployeeId` int(11) NOT NULL,
  `Date` datetime(6) NOT NULL,
  `FromTime` time(6) NOT NULL,
  `ToTime` time(6) NOT NULL,
  `Hours` decimal(5,2) NOT NULL,
  `Reason` varchar(500) NOT NULL,
  `Status` varchar(20) NOT NULL,
  `FiledAt` datetime(6) NOT NULL,
  `ReviewedById` int(11) DEFAULT NULL,
  `ReviewedAt` datetime(6) DEFAULT NULL,
  `ReviewRemarks` varchar(300) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_UndertimeRequests_EmployeeId` (`EmployeeId`),
  KEY `IX_UndertimeRequests_ReviewedById` (`ReviewedById`),
  CONSTRAINT `FK_UndertimeRequests_Employees_EmployeeId` FOREIGN KEY (`EmployeeId`) REFERENCES `Employees` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_UndertimeRequests_Employees_ReviewedById` FOREIGN KEY (`ReviewedById`) REFERENCES `Employees` (`Id`)
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping routines for database 'leave_management'
--
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-12-02  2:04:18
