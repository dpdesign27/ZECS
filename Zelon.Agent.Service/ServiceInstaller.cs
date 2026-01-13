using System.ComponentModel;
using System.Configuration.Install;
using System.ServiceProcess;

namespace Zelon.Agent.Service
{
    /// <summary>
    /// Instalador del servicio de Windows ZECS
    /// </summary>
    [RunInstaller(true)]
    public class ZelonServiceInstaller : Installer
    {
        public ZelonServiceInstaller()
        {
            // Configuración del instalador del proceso
            var processInstaller = new ServiceProcessInstaller
            {
                Account = ServiceAccount.LocalSystem // Requerido para montar drives
            };

            // Configuración del instalador del servicio
            var serviceInstaller = new ServiceInstaller
            {
                ServiceName = "ZECSAgent",
                DisplayName = "ZELON EndPoint Central Security Agent",
                Description = "Servicio de seguridad endpoint con protección Zero Trust y vault encriptado",
                StartType = ServiceStartMode.Automatic, // Auto-start en boot
                DelayedAutoStart = false // Iniciar inmediatamente
            };

            Installers.Add(processInstaller);
            Installers.Add(serviceInstaller);
        }
    }
}
