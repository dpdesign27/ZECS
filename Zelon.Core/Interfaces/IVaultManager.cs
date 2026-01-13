using System;

namespace Zelon.Core.Interfaces
{
    /// <summary>
    /// Interfaz para el administrador de vault (bóveda encriptada).
    /// Define las operaciones esenciales para montar/desmontar el contenedor de datos encriptados.
    /// </summary>
    public interface IVaultManager
    {
        /// <summary>
        /// Monta el vault encriptado como una unidad de disco (ej: Z:).
        /// </summary>
        /// <param name="driveLetter">Letra de unidad deseada (ej: 'Z')</param>
        /// <param name="password">Contraseña o clave para descifrar el vault</param>
        /// <returns>True si el montaje fue exitoso, False en caso contrario</returns>
        bool Mount(char driveLetter, string password);

        /// <summary>
        /// Desmonta el vault y lo deja en estado encriptado/inaccesible.
        /// </summary>
        /// <param name="driveLetter">Letra de unidad a desmontar</param>
        /// <param name="force">Si es true, fuerza el desmontaje aunque haya archivos abiertos</param>
        /// <returns>True si el desmontaje fue exitoso, False en caso contrario</returns>
        bool Unmount(char driveLetter, bool force = false);

        /// <summary>
        /// Verifica si el vault está actualmente montado.
        /// </summary>
        /// <param name="driveLetter">Letra de unidad a verificar</param>
        /// <returns>True si está montado, False si no</returns>
        bool IsMounted(char driveLetter);

        /// <summary>
        /// Crea un nuevo archivo de vault encriptado.
        /// </summary>
        /// <param name="vaultPath">Ruta completa donde se creará el archivo vault (ej: C:\ZelonVault\User.zdat)</param>
        /// <param name="sizeInMB">Tamaño del vault en MB</param>
        /// <param name="password">Contraseña para cifrar el vault</param>
        /// <returns>True si la creación fue exitosa, False en caso contrario</returns>
        bool CreateVault(string vaultPath, long sizeInMB, string password);

        /// <summary>
        /// Obtiene el estado actual del vault.
        /// </summary>
        /// <param name="vaultPath">Ruta del archivo vault</param>
        /// <returns>Estado del vault (Encrypted, Mounted, Error, etc.)</returns>
        VaultStatus GetStatus(string vaultPath);
    }

    /// <summary>
    /// Estados posibles del vault.
    /// </summary>
    public enum VaultStatus
    {
        /// <summary>
        /// El vault no existe
        /// </summary>
        NotFound,

        /// <summary>
        /// El vault existe y está encriptado (no montado)
        /// </summary>
        Encrypted,

        /// <summary>
        /// El vault está montado y accesible
        /// </summary>
        Mounted,

        /// <summary>
        /// Error al acceder al vault
        /// </summary>
        Error
    }
}
