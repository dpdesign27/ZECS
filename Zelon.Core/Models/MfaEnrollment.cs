using System;

namespace Zelon.Core.Models
{
    /// <summary>
    /// NOTA: Movido a Zelon.Core.Services.MfaService.cs
    /// Este archivo mantiene compatibilidad con referencias antiguas.
    /// </summary>
    [Obsolete("Usar MfaEnrollmentData de Zelon.Core.Services")]
    public class MfaEnrollment
    {
        public string Username { get; set; }
        public string SecretKey { get; set; }
        public string OtpAuthUri { get; set; }
        public byte[] QrCodeImage { get; set; }
        public DateTime EnrollmentDate { get; set; }
    }
}
