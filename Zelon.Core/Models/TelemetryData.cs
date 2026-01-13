using System;

namespace Zelon.Core.Models
{
    /// <summary>
    /// Modelo de datos de telemetría del agente ZECS para enviar al servidor central.
    /// </summary>
    public class TelemetryData
    {
        /// <summary>
        /// Versión del agente ZECS instalado
        /// </summary>
        public string AgentVersion { get; set; }

        /// <summary>
        /// Nombre del equipo (hostname)
        /// </summary>
        public string Hostname { get; set; }

        /// <summary>
        /// Sistema operativo y versión (ej: "Windows 10 Pro 22H2")
        /// </summary>
        public string OS { get; set; }

        /// <summary>
        /// Estado actual de encriptación ("Encrypted", "Mounted", "Error")
        /// </summary>
        public string EncryptionStatus { get; set; }

        /// <summary>
        /// Último heartbeat (latido) recibido del agente
        /// </summary>
        public DateTime LastHeartbeat { get; set; }

        /// <summary>
        /// Indica si el equipo tiene TPM (Trusted Platform Module)
        /// </summary>
        public bool TPM_Available { get; set; }

        /// <summary>
        /// Versión de TPM si está disponible (ej: "2.0")
        /// </summary>
        public string TPM_Version { get; set; }

        /// <summary>
        /// Indica si el usuario tiene MFA configurado
        /// </summary>
        public bool MFA_Enabled { get; set; }

        /// <summary>
        /// Usuario de Windows actualmente autenticado
        /// </summary>
        public string CurrentUser { get; set; }

        /// <summary>
        /// Letra de unidad del vault montado (ej: "Z") o null si no está montado
        /// </summary>
        public string MountedDrive { get; set; }

        /// <summary>
        /// Tamaño total del vault en GB
        /// </summary>
        public double VaultSizeGB { get; set; }

        /// <summary>
        /// Espacio usado en el vault en GB
        /// </summary>
        public double VaultUsedGB { get; set; }

        /// <summary>
        /// Constructor por defecto
        /// </summary>
        public TelemetryData()
        {
            LastHeartbeat = DateTime.UtcNow;
            AgentVersion = "1.0.0";
        }

        /// <summary>
        /// Serializa a formato JSON para envío al servidor
        /// </summary>
        public string ToJson()
        {
            // Usar System.Text.Json o Newtonsoft.Json en producción
            return $@"{{
  ""AgentVersion"": ""{AgentVersion}"",
  ""Hostname"": ""{Hostname}"",
  ""OS"": ""{OS}"",
  ""EncryptionStatus"": ""{EncryptionStatus}"",
  ""LastHeartbeat"": ""{LastHeartbeat:yyyy-MM-ddTHH:mm:ssZ}"",
  ""TPM_Available"": {TPM_Available.ToString().ToLower()},
  ""TPM_Version"": ""{TPM_Version ?? "N/A"}"",
  ""MFA_Enabled"": {MFA_Enabled.ToString().ToLower()},
  ""CurrentUser"": ""{CurrentUser}"",
  ""MountedDrive"": ""{MountedDrive ?? "null"}"",
  ""VaultSizeGB"": {VaultSizeGB},
  ""VaultUsedGB"": {VaultUsedGB}
}}";
        }
    }
}
