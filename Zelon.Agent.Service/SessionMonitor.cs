using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Zelon.Agent.Service
{
    /// <summary>
    /// Monitor de eventos de sesión de Windows usando WTS (Windows Terminal Services) API.
    /// Detecta bloqueo y desbloqueo de sesión para implementar Auto-Lock.
    /// </summary>
    public class SessionMonitor : IDisposable
    {
        private bool _isRunning;

        /// <summary>
        /// Evento disparado cuando la sesión se bloquea (Win+L, timeout, etc.)
        /// </summary>
        public event EventHandler SessionLocked;

        /// <summary>
        /// Evento disparado cuando la sesión se desbloquea
        /// </summary>
        public event EventHandler SessionUnlocked;

        /// <summary>
        /// Inicia el monitoreo de eventos de sesión
        /// </summary>
        public void Start()
        {
            if (_isRunning)
                return;

            // Registrar listener de eventos de sistema
            SystemEvents.SessionSwitch += OnSessionSwitch;
            _isRunning = true;

            System.Diagnostics.Debug.WriteLine("[SessionMonitor] Monitoreo de sesión iniciado");
        }

        /// <summary>
        /// Detiene el monitoreo de eventos de sesión
        /// </summary>
        public void Stop()
        {
            if (!_isRunning)
                return;

            SystemEvents.SessionSwitch -= OnSessionSwitch;
            _isRunning = false;

            System.Diagnostics.Debug.WriteLine("[SessionMonitor] Monitoreo de sesión detenido");
        }

        /// <summary>
        /// Manejador de eventos de cambio de sesión
        /// </summary>
        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            switch (e.Reason)
            {
                case SessionSwitchReason.SessionLock:
                    System.Diagnostics.Debug.WriteLine("[SessionMonitor] Evento: Sesión bloqueada");
                    SessionLocked?.Invoke(this, EventArgs.Empty);
                    break;

                case SessionSwitchReason.SessionUnlock:
                    System.Diagnostics.Debug.WriteLine("[SessionMonitor] Evento: Sesión desbloqueada");
                    SessionUnlocked?.Invoke(this, EventArgs.Empty);
                    break;

                case SessionSwitchReason.SessionLogon:
                    System.Diagnostics.Debug.WriteLine("[SessionMonitor] Evento: Logon detectado");
                    break;

                case SessionSwitchReason.SessionLogoff:
                    System.Diagnostics.Debug.WriteLine("[SessionMonitor] Evento: Logoff detectado");
                    // En logoff, también debemos asegurar desmontaje
                    SessionLocked?.Invoke(this, EventArgs.Empty);
                    break;

                case SessionSwitchReason.RemoteConnect:
                    System.Diagnostics.Debug.WriteLine("[SessionMonitor] Evento: Conexión remota");
                    break;

                case SessionSwitchReason.RemoteDisconnect:
                    System.Diagnostics.Debug.WriteLine("[SessionMonitor] Evento: Desconexión remota");
                    // Tratar como lock por seguridad
                    SessionLocked?.Invoke(this, EventArgs.Empty);
                    break;
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
