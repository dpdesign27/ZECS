using System.ServiceProcess;

namespace Zelon.Agent.Service
{
    /// <summary>
    /// Punto de entrada principal del servicio ZECS
    /// </summary>
    static class Program
    {
        /// <summary>
        /// Punto de entrada principal de la aplicación.
        /// </summary>
        static void Main()
        {
            ServiceBase[] ServicesToRun;
            ServicesToRun = new ServiceBase[]
            {
                new ZelonSecurityService()
            };
            ServiceBase.Run(ServicesToRun);
        }
    }
}
