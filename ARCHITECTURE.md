# ZECS - Notas de Arquitectura

## Integración con Dokan/WinFsp (Pendiente)

### Opción 1: Dokan.NET
```bash
# Instalar Dokan driver
winget install Dokan.Dokan

# Agregar NuGet package a Zelon.Core
Install-Package DokanNet
```

**Implementación resumida:**
```csharp
using DokanNet;

public class ZelonVaultFileSystem : IDokanOperations
{
    // Implementar callbacks: CreateFile, ReadFile, WriteFile, etc.
    // Descifrar datos on-the-fly usando AES-256-GCM
}

// En VaultService.Mount()
var vault = new ZelonVaultFileSystem(vaultPath, encryptionKey);
vault.Mount($"{driveLetter}:\\", DokanOptions.DebugMode);
```

### Opción 2: WinFsp
Alternativa más moderna, mejor rendimiento en Windows 10+.

```bash
winget install WinFsp.WinFsp
```

---

## Biometría (Windows Hello)

Solo disponible en Windows 10+ con hardware compatible:

```csharp
using Windows.Security.Credentials.UI;

// Verificar disponibilidad
var availability = await UserConsentVerifier.CheckAvailabilityAsync();

if (availability == UserConsentVerifierAvailability.Available)
{
    var result = await UserConsentVerifier.RequestVerificationAsync("Desbloquear ZECS");
    if (result == UserConsentVerificationResult.Verified)
    {
        // Usuario autenticado con biometría
    }
}
```

---

## TPM Integration

Para almacenar claves MFA en hardware TPM:

```csharp
// WMI Query
ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Tpm");
foreach (ManagementObject obj in searcher.Get())
{
    bool isActivated = (bool)obj["IsActivated_InitialValue"];
    bool isEnabled = (bool)obj["IsEnabled_InitialValue"];
    string tpmVersion = obj["SpecVersion"].ToString();
}
```

---

## Esquema de Encriptación

```
Vault File Structure (.zdat):

[Header - 4KB]
  - Magic Bytes: "ZECS"
  - Version: 1.0
  - Salt (32 bytes)
  - IV (12 bytes para GCM)
  - Encrypted Master Key (32 bytes cifrados con password derivado)

[Data Blocks - Variable]
  - Bloques de 4KB
  - Cada bloque cifrado con AES-256-GCM
  - Tag de autenticación (16 bytes) por bloque
```

### Derivación de Clave (Argon2)

```csharp
// Derivar clave maestra desde password del usuario
byte[] masterKey = Argon2.Hash(
    password: userPassword,
    salt: storedSalt,
    iterations: 3,
    memorySize: 65536, // 64 MB
    parallelism: 4,
    hashLength: 32 // 256 bits
);
```

---

## IPC entre UI y Service

Comunicación Lock Screen ↔ Windows Service:

### Opción A: Named Pipes
```csharp
// En Service
var server = new NamedPipeServerStream("ZECS_IPC");
// Escuchar comandos: MOUNT, UNMOUNT, STATUS

// En Lock Screen
var client = new NamedPipeClientStream(".", "ZECS_IPC", PipeDirection.InOut);
client.WriteByte((byte)Command.MOUNT);
```

### Opción B: WCF (más robusto)
```csharp
[ServiceContract]
interface IZecsService
{
    [OperationContract]
    bool MountVault(string username, string password, string mfaCode);
}
```

---

## Registro de Eventos (Event Log)

```csharp
// Crear source en instalación
if (!EventLog.SourceExists("ZECSAgent"))
{
    EventLog.CreateEventSource("ZECSAgent", "Application");
}

// Escribir eventos
EventLog.WriteEntry("ZECSAgent", 
    "Vault montado exitosamente", 
    EventLogEntryType.Information, 
    1001);
```

---

## Compatibilidad Windows 7

**Restricciones:**
- ❌ No usar `async`/`await` (requiere .NET 4.5+)
- ❌ No usar Windows.Security.Credentials (solo Win 10+)
- ✅ Usar Thread/Task manual
- ✅ Usar Windows API (P/Invoke) para funciones avanzadas

**Ejemplo P/Invoke para Session Lock:**
```csharp
[DllImport("wtsapi32.dll")]
static extern bool WTSRegisterSessionNotification(IntPtr hWnd, int dwFlags);
```
