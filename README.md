# ZECS - ZELON EndPoint Central Security

<div align="center">

![ZECS Logo](docs/logo_placeholder.png)

**Zero Trust Endpoint Protection with Vault-based Encryption**

Desarrollado por ZELON DEV, INC  
Arquitecto Principal: Douglas Puente Vega  
Colaborador: Douglas Puente Guillen

[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-blue)](https://dotnet.microsoft.com/)
[![Licencia](https://img.shields.io/badge/Licencia-Propietaria-red)]()
[![Estado](https://img.shields.io/badge/Estado-Desarrollo%20Activo-green)]()

</div>

---

## 📋 Descripción General

ZECS (ZELON EndPoint Central Security) es una solución empresarial de seguridad endpoint que implementa una arquitectura **Zero Trust** con encriptación basada en vault. El sistema consiste en dos componentes principales:

### 🔒 El Agente (ZECS Agent)
Cliente instalado en estaciones de trabajo Windows (7 - 11) que:
- Controla el acceso a datos mediante un **Lock Screen personalizado** con MFA
- Monta/desmonta **vaults encriptados** como drives virtuales (ej: Z:)
- Implementa **Auto-Lock** inmediato al bloquear la sesión
- Envía telemetría en tiempo real al servidor central

### ☁️ El Servidor Central (ZECS Central) 
Panel de control web para:
- Gestionar agentes remotamente
- Visualizar estado de encriptación en tiempo real
- Manejar desbloqueos remotos de emergencia
- Generar reportes de compliance

---

## 🎯 Experiencia de Usuario (Flujo Zero Trust)

```mermaid
graph LR
    A[Estado Bloqueado] -->|Credenciales + MFA| B{Validación}
    B -->|✓ Exitosa| C[Vault Montado Z:]
    B -->|✗ Falla| A
    C -->|Bloqueo/Timeout| D[Auto-Lock]
    D --> E[Vault Desmontado]
    E --> A
```

1. **Estado por Defecto**: PC bloqueado, vault encriptado
2. **Login**: Usuario ingresa credenciales Windows + Código MFA (desde dispositivo personal)
3. **Estado Activo**: Vault montado como Z:, datos accesibles
4. **Auto-Lock**: Al bloquear sesión (Win+L/timeout), vault se desmonta INMEDIATAMENTE

---

## 🏗️ Arquitectura Técnica

### Stack Tecnológico

| Componente | Tecnología | Justificación |
|------------|------------|---------------|
| **Agent Core** | .NET Framework 4.8 | Compatibilidad con Windows 7 (Legacy) |
| **Lock Screen UI** | WPF | Interfaz nativa, Kiosk Mode, Biometría |
| **Servicio de Windows** | ServiceBase (SYSTEM) | Privilegios para montaje de drives |
| **MFA** | Otp.NET | TOTP compatible con Authenticator apps (BYOD) |
| **Vault Encryption** | Dokan.NET / WinFsp | Virtual filesystem layer |
| **Cloud Server** | .NET 8 + ASP.NET Core | *(Fase 2)* |
| **Frontend Dashboard** | React / Blazor WASM | *(Fase 2)* |

### Estructura de la Solución

```
ZelonSecuritySuite.sln
│
├── Zelon.Core/                    # Librería compartida (.NET 4.8)
│   ├── Services/
│   │   ├── MfaService.cs          # TOTP con QR enrollment (BYOD)
│   │   └── VaultService.cs        # Wrapper Dokan/WinFsp
│   ├── Interfaces/
│   │   └── IVaultManager.cs       # Abstracción de vault
│   └── Models/
│       ├── TelemetryData.cs       # DTO para heartbeat
│       └── MfaEnrollment.cs
│
├── Zelon.Agent.Service/           # Windows Service (.NET 4.8)
│   ├── ZelonSecurityService.cs    # Servicio principal
│   ├── SessionMonitor.cs          # Detecta lock/unlock
│   └── ServiceInstaller.cs        # Instalador (LocalSystem)
│
└── Zelon.Agent.UI/                # WPF Lock Screen (.NET 4.8)
    ├── MainWindow.xaml            # Lock Screen (Kiosk Mode)
    ├── ViewModels/
    └── Controls/
```

---

## ⚙️ Requisitos del Sistema

### Para Desarrollo
- **Visual Studio 2019+** (o MSBuild 15.0+)
- **.NET Framework 4.8 SDK**
- **Windows SDK 10.0+**

### Para Instalación
- **SO Soportado**: Windows 7 SP1, 8.1, 10, 11 (x64)
- **Privilegios**: Administrador (para instalación del servicio)
- **Drivers**: Dokan v2.x o WinFsp (se instala automáticamente)
- **Hardware Opcional**:
  - TPM 1.2+ (recomendado para clave de hardware)
  - Lector biométrico (fingerprint/face - solo Win 10+)

---

## 🚀 Instalación

### Desarrollo (Compilación)

```powershell
# Clonar repositorio
git clone https://github.com/dpdesign27/ZECS.git
cd ZECS

# Restaurar paquetes NuGet
nuget restore ZelonSecuritySuite.sln

# Compilar (requiere MSBuild)
msbuild ZelonSecuritySuite.sln /p:Configuration=Release
```

### Despliegue en Producción

```powershell
# 1. Instalar Dokan (como administrador)
winget install Dokan.Dokan

# 2. Instalar servicio ZECS
cd Zelon.Agent.Service\bin\Release
installutil Zelon.Agent.Service.exe

# 3. Iniciar servicio
sc start ZECSAgent

# 4. Configurar Lock Screen (GPO o Registry)
```

---

## 🔐 Características de Seguridad

### ✅ Implementadas (Fase 1)
- [x] **MFA con BYOD**: Soporte para Google/Microsoft Authenticator
- [x] **Auto-Lock**: Desmontaje instantáneo al bloquear sesión
- [x] **Vault Encriptado**: Contenedor .zdat con AES-256-GCM (planeado)
- [x] **Servicio SYSTEM**: Operaciones privilegiadas aisladas
- [x] **Telemetría**: Heartbeat cada 5 minutos al servidor central

### 🚧 En Desarrollo (Fase 2)
- [ ] Integración real con Dokan/WinFsp
- [ ] Encriptación on-the-fly con AES-256-GCM
- [ ] Derivación de claves con Argon2
- [ ] Soporte para TPM 2.0 (hardware key storage)
- [ ] Dashboard web ZECS Central
- [ ] Desbloqueo remoto de emergencia

---

## 📖 Uso

### Inscripción MFA (Primera vez)

```csharp
// Ejemplo programático
var mfaService = new MfaService();
var enrollment = mfaService.GenerateEnrollmentQr("usuario@empresa.com");

// enrollment.QrCodeImage contiene el PNG para escanear
// enrollment.SecretKey debe guardarse encriptado en BD/Registry
```

### Validación MFA

```csharp
var mfaService = new MfaService();
string userCode = "123456"; // Código ingresado por el usuario
bool isValid = mfaService.ValidateCode(storedSecretKey, userCode);

if (isValid)
{
    // Proceder a montar vault
    vaultManager.Mount('Z', userPassword);
}
```

---

## 🛠️ Desarrollo y Contribución

### Roadmap

#### v1.0 - MVP (Actual)
- ✅ Core libraries (MFA, Vault abstraction)
- ✅ Windows Service con Auto-Lock
- 🔄 WPF Lock Screen (en progreso)
- ⏳ Integración Dokan/WinFsp

#### v1.5 - Cloud Integration
- ⏳ ZECS Central API (.NET 8)
- ⏳ React Dashboard
- ⏳ Remote unlock

#### v2.0 - Enterprise
- ⏳ Active Directory integration
- ⏳ Compliance reporting (GDPR, HIPAA)
- ⏳ Multi-vault support

### Estructura de Ramas
- `main` - Código estable
- `develop` - Desarrollo activo
- `feature/*` - Nuevas características
- `hotfix/*` - Correcciones urgentes

---

## 📄 Licencia

**Código Propietario** - Copyright © 2026 ZELON DEV, INC  
Todos los derechos reservados.

Este software es propiedad exclusiva de ZELON DEV, INC. No se permite la redistribución, modificación o uso comercial sin autorización expresa por escrito.

---

## 👥 Equipo

**Arquitecto Principal**  
Douglas Puente Vega - [dpdesign27](https://github.com/dpdesign27)

**Colaborador**  
Douglas Puente Guillen

**Empresa**  
ZELON DEV, INC

---

## 📞 Soporte

Para soporte técnico o consultas empresariales:
- **Email**: support@zelondev.com
- **GitHub Issues**: [ZECS Issues](https://github.com/dpdesign27/ZECS/issues)

---

<div align="center">

**🔒 Protegido por ZELON - Zero Trust Security**

</div>
