using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using OtpNet;
using QRCoder;

namespace Zelon.Core.Services
{
    /// <summary>
    /// Servicio de Autenticación Multi-Factor (MFA) usando TOTP (Time-based One-Time Password).
    /// Soporta BYOD (Bring Your Own Device) con Google Authenticator, Microsoft Authenticator, o Authy.
    /// </summary>
    public class MfaService
    {
        private const string ISSUER = "ZELON EndPoint Central";
        private const int SECRET_SIZE = 20; // 160 bits para mayor seguridad

        /// <summary>
        /// Genera un código QR para la inscripción del usuario en su dispositivo personal.
        /// </summary>
        /// <param name="username">Nombre de usuario para identificación en la app MFA</param>
        /// <returns>Datos de inscripción incluyendo la URI otpauth y la clave secreta</returns>
        public MfaEnrollmentData GenerateEnrollmentQr(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("El nombre de usuario no puede estar vacío", nameof(username));

            // Generar clave secreta aleatoria
            byte[] secretKey = KeyGeneration.GenerateRandomKey(SECRET_SIZE);
            string base32Secret = Base32Encoding.ToString(secretKey);

            // Construir URI otpauth:// para compatibilidad con apps MFA
            string otpAuthUri = $"otpauth://totp/{Uri.EscapeDataString(ISSUER)}:{Uri.EscapeDataString(username)}?" +
                               $"secret={base32Secret}&" +
                               $"issuer={Uri.EscapeDataString(ISSUER)}&" +
                               $"algorithm=SHA1&" +
                               $"digits=6&" +
                               $"period=30";

            // Generar código QR
            byte[] qrCodeImage = GenerateQrCodeImage(otpAuthUri);

            return new MfaEnrollmentData
            {
                Username = username,
                SecretKey = base32Secret,
                OtpAuthUri = otpAuthUri,
                QrCodeImage = qrCodeImage,
                EnrollmentDate = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Valida un código TOTP ingresado por el usuario contra la clave secreta almacenada.
        /// </summary>
        /// <param name="secretKey">Clave secreta en formato Base32</param>
        /// <param name="userCode">Código de 6 dígitos ingresado por el usuario</param>
        /// <param name="allowedWindow">Ventana de tiempo permitida (±N períodos de 30s). Por defecto 1 (±30s)</param>
        /// <returns>True si el código es válido, False en caso contrario</returns>
        public bool ValidateCode(string secretKey, string userCode, int allowedWindow = 1)
        {
            if (string.IsNullOrWhiteSpace(secretKey))
                throw new ArgumentException("La clave secreta no puede estar vacía", nameof(secretKey));

            if (string.IsNullOrWhiteSpace(userCode) || userCode.Length != 6)
                return false;

            try
            {
                byte[] keyBytes = Base32Encoding.ToBytes(secretKey);
                var totp = new Totp(keyBytes, step: 30, mode: OtpHashMode.Sha1, totpSize: 6);

                // Verificar código actual y códigos en ventana de tiempo permitida
                long currentTimestamp = GetCurrentTimestamp();
                
                for (int offset = -allowedWindow; offset <= allowedWindow; offset++)
                {
                    long timestampToCheck = currentTimestamp + (offset * 30);
                    string expectedCode = totp.ComputeTotp(DateTime.UnixEpoch.AddSeconds(timestampToCheck));
                    
                    if (expectedCode == userCode)
                        return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                // Log error en producción
                System.Diagnostics.Debug.WriteLine($"Error validando código MFA: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Genera el código TOTP actual para la clave secreta dada (útil para testing).
        /// </summary>
        /// <param name="secretKey">Clave secreta en formato Base32</param>
        /// <returns>Código TOTP de 6 dígitos</returns>
        public string GetCurrentCode(string secretKey)
        {
            if (string.IsNullOrWhiteSpace(secretKey))
                throw new ArgumentException("La clave secreta no puede estar vacía", nameof(secretKey));

            byte[] keyBytes = Base32Encoding.ToBytes(secretKey);
            var totp = new Totp(keyBytes, step: 30, mode: OtpHashMode.Sha1, totpSize: 6);
            return totp.ComputeTotp();
        }

        /// <summary>
        /// Obtiene los segundos restantes hasta que expire el código actual.
        /// </summary>
        /// <returns>Segundos restantes (0-30)</returns>
        public int GetRemainingSeconds()
        {
            long currentTimestamp = GetCurrentTimestamp();
            return 30 - (int)(currentTimestamp % 30);
        }

        #region Métodos Privados

        private byte[] GenerateQrCodeImage(string otpAuthUri)
        {
            using (var qrGenerator = new QRCodeGenerator())
            using (var qrCodeData = qrGenerator.CreateQrCode(otpAuthUri, QRCodeGenerator.ECCLevel.Q))
            using (var qrCode = new QRCode(qrCodeData))
            using (var qrBitmap = qrCode.GetGraphic(10, Color.Black, Color.White, true))
            using (var ms = new MemoryStream())
            {
                qrBitmap.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        private long GetCurrentTimestamp()
        {
            return (long)(DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds;
        }

        #endregion
    }

    #region Modelo de Datos de Inscripción

    /// <summary>
    /// Datos de inscripción MFA para un usuario.
    /// </summary>
    public class MfaEnrollmentData
    {
        /// <summary>
        /// Nombre de usuario inscrito
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Clave secreta en formato Base32 (almacenar de forma segura)
        /// </summary>
        public string SecretKey { get; set; }

        /// <summary>
        /// URI otpauth:// completa para generar el QR
        /// </summary>
        public string OtpAuthUri { get; set; }

        /// <summary>
        /// Imagen del código QR en formato PNG
        /// </summary>
        public byte[] QrCodeImage { get; set; }

        /// <summary>
        /// Fecha y hora de inscripción
        /// </summary>
        public DateTime EnrollmentDate { get; set; }
    }

    #endregion
}
