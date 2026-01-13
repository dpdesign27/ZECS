using System;
using System.ServiceProcess;
using System.Threading;
using Zelon.Core.Services;
using Zelon.Core.Interfaces;

namespace Zelon.Agent.Service
{
    /// <summary>
    /// Servicio de Windows principal de ZECS.
    /// Se ejecuta con privilegios SYSTEM para controlar el montaje/desmontaje del vault.
    /// </summary>
    public partial class ZelonSecurityService : ServiceBase
    {
        private SessionMonitor _sessionMonitor;
        private IVaultManager _vaultManager;
        private Timer _heartbeatTimer;
        private const char VAULT_DRIVE_LETTER = 'Z';

        public ZelonSecurityService()
        {
            ServiceName = "ZECSAgent";
            CanStop = true;
            CanPauseAndContinue = false;
            AutoLog = true;

            // Inicializar componentes
            _vaultManager = new VaultService();
        }

        /// <summary>
        /// Punto de entrada cuando el servicio se inicia
        /// </summary>
        protected override void OnStart(string[] args)
        {
            try
            {
                LogEvent("Iniciando ZECS Agent Service...");

                // Iniciar monitor de sesión de Windows
                _sessionMonitor = new SessionMonitor();
                _sessionMonitor.SessionLocked += OnSessionLocked;
                _sessionMonitor.SessionUnlocked += OnSessionUnlocked;
                _sessionMonitor.Start();

                // Iniciar timer de heartbeat (cada 5 minutos)
                _heartbeatTimer = new Timer(SendHeartbeat, null, TimeSpan.Zero, TimeSpan.FromMinutes(5));

                // Asegurar que el vault esté desmontado al iniciar
                if (_vaultManager.IsMounted(VAULT_DRIVE_LETTER))
                {
                    LogEvent($"Vault detectado montado en inicio. Desmontando {VAULT_DRIVE_LETTER}:");
                    _vaultManager.Unmount(VAULT_DRIVE_LETTER, force: true);
                }

                LogEvent("ZECS Agent Service iniciado exitosamente");
            }
            catch (Exception ex)
            {
                LogError($"Error al iniciar servicio: {ex.Message}", ex);
                throw;
            }
        }

        /// <summary>
        /// Punto de entrada cuando el servicio se detiene
        /// </summary>
        protected override void OnStop()
        {
            try
            {
                LogEvent("Deteniendo ZECS Agent Service...");

                // Detener monitor de sesión
                if (_sessionMonitor != null)
                {
                    _sessionMonitor.Stop();
                    _sessionMonitor.SessionLocked -= OnSessionLocked;
                    _sessionMonitor.SessionUnlocked -= OnSessionUnlocked;
                    _sessionMonitor.Dispose();
                }

                // Detener heartbeat
                _heartbeatTimer?.Dispose();

                // CRÍTICO: Desmontar vault si está montado
                if (_vaultManager.IsMounted(VAULT_DRIVE_LETTER))
                {
                    LogEvent("Desmontando vault antes de detener servicio");
                    _vaultManager.Unmount(VAULT_DRIVE_LETTER, force: true);
                }

                LogEvent("ZECS Agent Service detenido");
            }
            catch (Exception ex)
            {
                LogError($"Error al detener servicio: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Manejador del evento de bloqueo de sesión (CRÍTICO para Auto-Lock)
        /// </summary>
        private void OnSessionLocked(object sender, EventArgs e)
        {
            try
            {
                LogEvent("Sesión bloqueada detectada - Activando Auto-Lock");

                // INMEDIATAMENTE desmontar el vault
                if (_vaultManager.IsMounted(VAULT_DRIVE_LETTER))
                {
                    bool success = _vaultManager.Unmount(VAULT_DRIVE_LETTER, force: true);
                    
                    if (success)
                    {
                        LogEvent($"Vault {VAULT_DRIVE_LETTER}: desmontado exitosamente (Auto-Lock)");
                    }
                    else
                    {
                        LogError($"ADVERTENCIA: Fallo al desmontar vault en Auto-Lock", null);
                    }
                }
            }
            catch (Exception ex)
            {
                LogError($"Error en OnSessionLocked: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Manejador del evento de desbloqueo de sesión
        /// </summary>
        private void OnSessionUnlocked(object sender, EventArgs e)
        {
            try
            {
                LogEvent("Sesión desbloqueada detectada");
                
                // NOTA: NO montar automáticamente el vault aquí
                // El vault solo se monta después de validación MFA exitosa desde el Lock Screen
                // Esta es política de Zero Trust

                LogEvent("Esperando validación MFA para montar vault...");
            }
            catch (Exception ex)
            {
                LogError($"Error en OnSessionUnlocked: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Monta el vault después de autenticación MFA exitosa (llamado por Lock Screen via IPC)
        /// </summary>
        public void MountVaultAfterMfa(string username, string password)
        {
            try
            {
                LogEvent($"Solicitud de montaje de vault para usuario: {username}");

                if (_vaultManager.IsMounted(VAULT_DRIVE_LETTER))
                {
                    LogEvent($"Vault ya está montado en {VAULT_DRIVE_LETTER}:");
                    return;
                }

                bool success = _vaultManager.Mount(VAULT_DRIVE_LETTER, password);

                if (success)
                {
                    LogEvent($"Vault montado exitosamente en {VAULT_DRIVE_LETTER}: para {username}");
                }
                else
                {
                    LogError($"Fallo al montar vault para {username}", null);
                }
            }
            catch (Exception ex)
            {
                LogError($"Error montando vault: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Envía telemetría al servidor central (heartbeat)
        /// </summary>
        private void SendHeartbeat(object state)
        {
            try
            {
                var telemetry = new Core.Models.TelemetryData
                {
                    AgentVersion = "1.0.0",
                    Hostname = Environment.MachineName,
                    OS = GetOSVersion(),
                    EncryptionStatus = _vaultManager.IsMounted(VAULT_DRIVE_LETTER) ? "Mounted" : "Encrypted",
                    LastHeartbeat = DateTime.UtcNow,
                    TPM_Available = CheckTPM(),
                    CurrentUser = Environment.UserName,
                    MountedDrive = _vaultManager.IsMounted(VAULT_DRIVE_LETTER) ? VAULT_DRIVE_LETTER.ToString() : null
                };

                // TODO: Enviar a endpoint del servidor central
                // await httpClient.PostAsync("https://zecs-central.zelondev.com/api/heartbeat", telemetry);
                
                LogEvent($"Heartbeat enviado - Estado: {telemetry.EncryptionStatus}");
            }
            catch (Exception ex)
            {
                LogError($"Error enviando heartbeat: {ex.Message}", ex);
            }
        }

        #region Métodos Auxiliares

        private string GetOSVersion()
        {
            var os = Environment.OSVersion;
            return $"Windows {os.Version.Major}.{os.Version.Minor} Build {os.Version.Build}";
        }

        private bool CheckTPM()
        {
            // TODO: Implementar detección real de TPM via WMI
            // SELECT * FROM Win32_Tpm
            return false;
        }

        private void LogEvent(string message)
        {
            // TODO: Escribir a Event Log de Windows
            System.Diagnostics.Debug.WriteLine($"[ZECS Service] {DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}");
        }

        private void LogError(string message, Exception ex)
        {
            // TODO: Escribir a Event Log de Windows con nivel Error
            string fullMessage = ex != null ? $"{message}\nException: {ex}" : message;
            System.Diagnostics.Debug.WriteLine($"[ZECS Service ERROR] {DateTime.Now:yyyy-MM-dd HH:mm:ss} - {fullMessage}");
        }

        #endregion
    }
}
