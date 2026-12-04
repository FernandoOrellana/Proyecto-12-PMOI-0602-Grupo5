# 🐾 PetCare HN — Sistema de Gestión Veterinaria

[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Kotlin](https://img.shields.io/badge/Kotlin-2.x-7F52FF?logo=kotlin&logoColor=white)](https://kotlinlang.org/)
[![Android](https://img.shields.io/badge/Android-API%2024%2B-3DDC84?logo=android&logoColor=white)](https://developer.android.com/)
[![MySQL](https://img.shields.io/badge/MySQL-8-4479A1?logo=mysql&logoColor=white)](https://www.mysql.com/)
[![Firebase](https://img.shields.io/badge/Firebase-FCM-FFCA28?logo=firebase&logoColor=black)](https://firebase.google.com/)

Sistema full-stack para la gestión de una clínica veterinaria: autenticación por roles, mascotas, citas, historial clínico, tienda, pedidos, cobros, reportes y notificaciones push.

Proyecto final del curso **PMOI-0602 — Grupo 5**.

- **API desplegada:** <https://apiveterinaria.orellanawebserver.space>
- **Documentación interactiva (Swagger):** <https://apiveterinaria.orellanawebserver.space/api-docs>
- **App Android:** Kotlin + Jetpack Compose + MVVM

---

## ⚡ Inicio rápido (solo la app)

Si solo quieres probar la app con la API desplegada:

```bash
git clone https://github.com/FernandoOrellana/Proyecto-12-PMOI-0602-Grupo5.git
cd Proyecto-12-PMOI-0602-Grupo5
./gradlew :mobile:assembleDebug
adb install -r mobile/build/outputs/apk/debug/mobile-debug.apk
```

La app ya incluye `mobile/google-services.json` y usa la API de producción por defecto, así que **las notificaciones funcionan sin configurar Firebase**. Solo inicia sesión y acepta el permiso de notificaciones.

> Para ejecutar el **backend localmente** sí necesitas la cuenta de servicio privada (`firebase-service-account.json`), que no se versiona por seguridad. Pídela al equipo o usa tu propio proyecto de Firebase.

---

## 📑 Contenido

1. [Descripción general](#-descripción-general)
2. [Funcionalidades](#-funcionalidades)
3. [Arquitectura](#-arquitectura)
4. [Estructura del repositorio](#-estructura-del-repositorio)
5. [Tecnologías](#-tecnologías)
6. [Requisitos previos](#-requisitos-previos)
7. [Instalación](#-instalación)
8. [Variables de entorno](#-variables-de-entorno)
9. [Endpoints principales](#-endpoints-principales)
10. [Roles y permisos](#-roles-y-permisos)
11. [Pruebas](#-pruebas)
12. [Solución de problemas](#-solución-de-problemas)
13. [Equipo](#-equipo)

---

## 🎯 Descripción general

PetCare HN permite administrar la operación completa de una veterinaria desde una API REST y una aplicación Android:

- **Administrador:** gestiona usuarios, veterinarios, servicios, productos, reportes y cobros.
- **Veterinario:** atiende citas, registra consultas y actualiza observaciones clínicas.
- **Dueño:** registra sus mascotas, agenda citas, compra productos y consulta el historial de sus mascotas.

Las citas conservan trazabilidad completa (`PENDIENTE`, `CONFIRMADA`, `ATENDIDA`, `CANCELADA`) y nunca se eliminan físicamente. El historial clínico es compartido entre administradores y veterinarios.

---

## ✨ Funcionalidades

- 🔐 Autenticación con **JWT** (access token + refresh token), verificación de correo y recuperación de contraseña.
- 👥 Control de acceso por roles: `ADMINISTRADOR`, `VETERINARIO` y `DUENO`.
- 🐶 Registro y gestión de mascotas, fotos y carné de vacunación.
- 📅 Agenda de citas con disponibilidad por veterinario y control de estados.
- 🩺 Historial clínico por mascota, consultas, diagnósticos, tratamientos y observaciones.
- 🛍️ Tienda, carrito, pedidos y cambios de estado.
- 💳 Cobros de citas y pedidos, con reportes de ventas y citas.
- 🔔 Notificaciones push con **Firebase Cloud Messaging** y recordatorios automáticos de citas.
- ✉️ Correos transaccionales mediante SMTP.
- 📊 Reportes administrativos.

---

## 🏗️ Arquitectura

```mermaid
flowchart LR
    subgraph Mobile["📱 App Android — Kotlin + Compose"]
        UI["UI / MVVM"]
        FCMClient["Firebase Messaging"]
    end

    subgraph Backend["🖥️ API REST — .NET 10"]
        API["Controllers<br/>JWT · Validación"]
        APP["Application<br/>Casos de uso"]
        INF["Infrastructure<br/>EF Core · SMTP · Firebase Admin"]
    end

    DB[("🗄️ MySQL<br/>Base MPF")]
    FCM["🔥 Firebase Cloud Messaging"]
    SMTP["✉️ Servidor SMTP"]

    UI -->|HTTPS + JWT| API
    API --> APP
    APP --> INF
    INF -->|Entity Framework Core| DB
    INF -->|Enviar push| FCM
    FCM -->|Notificación| FCMClient
    INF -->|Correos| SMTP
    FCMClient --> UI
```

**Flujo de una notificación push:**

1. La app inicia sesión y registra su token FCM en `POST /api/usuarios/me/dispositivos`.
2. La API guarda el token asociado al usuario en MySQL.
3. Al ocurrir un evento (cita, pedido, recordatorio o prueba), la API guarda la notificación y usa **Firebase Admin** para enviarla.
4. FCM entrega el mensaje al dispositivo, donde `FcmService` lo muestra con el canal `petcare_recordatorios`.

> Si `Firebase:ServiceAccountPath` no está configurado, la API funciona en modo desarrollo: guarda la notificación y escribe `[push-dev]` en consola, pero no envía push.

---

## 📁 Estructura del repositorio

```text
Proyecto-12-PMOI-0602-Grupo5/
├── api/                          # Backend .NET 10 (Clean Architecture)
│   ├── src/
│   │   ├── PetCare.Api/          # Controladores, JWT, Swagger, configuración
│   │   ├── PetCare.Application/  # Casos de uso, DTOs, validaciones
│   │   ├── PetCare.Domain/       # Entidades y reglas de negocio
│   │   └── PetCare.Infrastructure/ # EF Core, repositorios, SMTP, FCM, jobs
│   ├── tests/PetCare.Tests/      # xUnit + Moq
│   ├── PetCare.slnx
│   └── README.md                 # Detalle técnico del backend
├── mobile/                       # App Android (Kotlin + Jetpack Compose)
│   ├── src/main/java/com/uth/proyectofinal/
│   ├── src/main/res/
│   └── build.gradle.kts
├── docs/                         # Evidencias de pruebas y colecciones Postman
├── .env.example                  # Plantilla de variables de entorno
└── README.md
```

> `petcare-publish/` es una carpeta generada con `dotnet publish` para desplegar la API. No se debe editar manualmente.

---

## 🧰 Tecnologías

| Capa | Tecnologías |
|---|---|
| **Backend** | .NET 10, ASP.NET Core Web API, Clean Architecture, EF Core, MySQL, JWT, FluentValidation, Swagger |
| **Mobile** | Kotlin, Jetpack Compose, MVVM, Navigation Compose, Retrofit + OkHttp, Coil, EncryptedSharedPreferences |
| **Notificaciones** | Firebase Cloud Messaging (cliente) + Firebase Admin SDK (servidor) |
| **Correo** | MailKit / SMTP |
| **Pruebas** | xUnit + Moq |
| **Base de datos** | MySQL 8 |

---

## ✅ Requisitos previos

- **.NET SDK 10** ([descargar](https://dotnet.microsoft.com/download))
- **Android Studio** Ladybug / Meerkat o superior
- **JDK 21** (incluido con Android Studio)
- **MySQL 8** (local o remoto)
- **Proyecto de Firebase** con una app Android registrada (para push)
- **Emulador Android API 26+ con Google Play Services** o dispositivo físico
- Git

---

## 🚀 Instalación

### 1. Clonar el repositorio

```bash
git clone https://github.com/FernandoOrellana/Proyecto-12-PMOI-0602-Grupo5.git
cd Proyecto-12-PMOI-0602-Grupo5
```

### 2. Configurar variables de entorno

```bash
cp .env.example .env
```

Edita `.env` con tus credenciales y cárgalo en la terminal:

```bash
set -a && source .env && set +a
```

> En Windows PowerShell puedes definir las variables manualmente o usar `dotnet user-secrets`. ASP.NET Core también lee `appsettings.json`, pero las variables de entorno tienen prioridad.

### 3. Preparar la base de datos

Crea la base y un usuario de aplicación:

```sql
CREATE DATABASE MPF CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER 'petcare'@'%' IDENTIFIED BY 'TU_CLAVE';
GRANT ALL PRIVILEGES ON MPF.* TO 'petcare'@'%';
FLUSH PRIVILEGES;
```

Actualiza `ConnectionStrings__MySql` en `.env` con esos datos.

### 4. Ejecutar el backend

```bash
# Restaurar y compilar
dotnet restore api/PetCare.slnx
dotnet build api/PetCare.slnx

# Crear el esquema (idempotente)
dotnet run --project api/src/PetCare.Api -- migrate

# Crear usuarios y datos iniciales (solo si la base está vacía)
dotnet run --project api/src/PetCare.Api -- seed

# Levantar la API
dotnet run --project api/src/PetCare.Api --urls "http://0.0.0.0:5000"
```

Verifica:

- Salud: <http://localhost:5000/health>
- Swagger: <http://localhost:5000/api-docs>

**Credenciales iniciales** (según `Seed` en `.env`):

| Rol | Correo | Contraseña |
|---|---|---|
| Administrador | `admin@huellitas.hn` | La definida en `Seed__AdminPassword` |
| Veterinario | `veterinario@demo.hn` | La definida en `Seed__DemoPassword` |
| Dueño | `dueno@demo.hn` | La definida en `Seed__DemoPassword` |

### 5. Configurar Firebase (notificaciones push)

#### 5.1 Cliente Android

El repositorio ya incluye `mobile/google-services.json`, correspondiente al proyecto **`petcarehn`**, para que la app compile con notificaciones sin pasos extra.

Si vas a usar **tu propio proyecto de Firebase**:

1. En [Firebase Console](https://console.firebase.google.com), crea o abre el proyecto.
2. Agrega una app Android con el package **`com.uth.proyectofinal`**.
3. Descarga `google-services.json`, reemplaza `mobile/google-services.json` y vuelve a compilar.

#### 5.2 Servidor (.NET)

1. En Firebase Console ve a **⚙️ Configuración del proyecto → Cuentas de servicio**.
2. Pulsa **Generar nueva clave privada**.
3. Guarda el JSON en:

```text
api/src/PetCare.Api/firebase-service-account.json
```

4. Verifica que `.env` tenga:

```env
Firebase__ServiceAccountPath=firebase-service-account.json
```

> `mobile/google-services.json` sí se versiona porque solo contiene la configuración pública del cliente (la misma que queda dentro del APK). Aun así, conviene restringir su API key en Google Cloud Console a las apps Android y a las APIs de Firebase.
>
> `firebase-service-account.json` **nunca debe subirse**: es la credencial privada del servidor y está en `.gitignore`. Si no configuras la cuenta de servicio, la API solo registrará las notificaciones sin enviarlas.

### 6. Ejecutar la app Android

Configura la URL de la API. Para el emulador Android, `10.0.2.2` apunta a la máquina host:

```bash
echo "API_BASE_URL=http://10.0.2.2:5000" >> local.properties
```

También puedes usar una variable de entorno:

```bash
API_BASE_URL="http://192.168.1.50:5000" ./gradlew :mobile:assembleDebug
```

Compila e instala:

```bash
./gradlew :mobile:assembleDebug
adb install -r mobile/build/outputs/apk/debug/mobile-debug.apk
```

> Para un dispositivo físico, usa la IP LAN de tu PC y asegúrate de que la API escuche en `0.0.0.0`. El emulador debe incluir **Google Play Services** para recibir notificaciones FCM.

---

## 🔐 Variables de entorno

El archivo [`.env.example`](.env.example) contiene la plantilla completa. Las principales son:

| Variable | Descripción | Ejemplo |
|---|---|---|
| `ConnectionStrings__MySql` | Cadena de conexión MySQL | `Server=localhost;Port=3306;Database=MPF;...` |
| `Jwt__Secret` | Secreto para firmar los JWT (≥ 32 caracteres) | `cadena_larga_aleatoria` |
| `Jwt__AccessMinutes` | Vigencia del access token | `30` |
| `App__PublicBaseUrl` | URL pública usada en correos/enlaces | `https://api.ejemplo.com` |
| `App__ZonaHoraria` | Zona horaria de la veterinaria | `America/Tegucigalpa` |
| `Seed__AdminEmail` | Correo del administrador inicial | `admin@huellitas.hn` |
| `Seed__AdminPassword` | Contraseña del administrador inicial | `********` |
| `Seed__DemoPassword` | Contraseña de usuarios demo | `********` |
| `Firebase__ServiceAccountPath` | Ruta de la cuenta de servicio FCM | `firebase-service-account.json` |
| `Smtp__Host` / `Smtp__User` / `Smtp__Password` | Servidor de correo | `smtp.gmail.com` |
| `API_BASE_URL` | URL de la API usada por la app | `http://10.0.2.2:5000` |

---

## 📡 Endpoints principales

Todas las rutas (excepto login/registro) requieren `Authorization: Bearer <accessToken>`.

| Módulo | Endpoint | Descripción |
|---|---|---|
| **Auth** | `POST /api/auth/login` | Iniciar sesión |
| | `POST /api/auth/register` | Registro de dueño |
| | `POST /api/auth/verify-email` | Verificar correo |
| | `POST /api/auth/refresh` | Renovar token |
| | `GET /api/auth/me` | Usuario autenticado |
| **Mascotas** | `GET/POST /api/mascotas` | Listar / registrar mascotas |
| | `GET/PUT/DELETE /api/mascotas/{id}` | Detalle / editar / eliminar |
| | `GET /api/mascotas/{id}/historial` | Historial clínico |
| | `GET /api/mascotas/{id}/carne` | Carné de vacunación |
| | `GET /api/mascotas/{id}/citas` | Citas de la mascota |
| **Citas** | `POST/GET /api/citas` | Agendar / listar |
| | `PATCH /api/citas/{id}/cancelar` | Cancelar |
| | `PATCH /api/citas/{id}/iniciar` | Iniciar atención |
| | `POST /api/citas/{id}/consulta` | Registrar consulta |
| | `PATCH /api/citas/{id}/observaciones` | Actualizar observaciones |
| **Catálogo** | `GET /api/especies`, `/vacunas`, `/servicios`, `/veterinarios` | Catálogos |
| | `GET /api/veterinarios/{id}/disponibilidad` | Horarios disponibles |
| **Tienda** | `GET /api/productos` | Productos |
| | `POST/GET /api/pedidos` | Crear / listar pedidos |
| | `PATCH /api/pedidos/{id}/estado` | Cambiar estado |
| **Notificaciones** | `POST /api/usuarios/me/dispositivos` | Registrar token FCM |
| | `GET /api/notificaciones` | Listar notificaciones |
| | `PATCH /api/notificaciones/{id}/leer` | Marcar como leída |
| | `POST /api/notificaciones/prueba` | Enviar notificación de prueba |
| **Admin** | `POST/PUT/DELETE /api/admin/productos` | Gestión de productos |
| | `POST/PUT/DELETE /api/admin/servicios` | Gestión de servicios |
| | `POST/PUT /api/admin/veterinarios` | Gestión de veterinarios |
| | `GET /api/admin/reportes/ventas`, `/reportes/citas` | Reportes |
| | `POST /api/admin/recordatorios/ejecutar` | Ejecutar recordatorios |

La documentación completa está disponible en **Swagger UI**: `/api-docs`.

---

## 🛡️ Roles y permisos

| Funcionalidad | Dueño (`DUENO`) | Veterinario (`VETERINARIO`) | Administrador (`ADMINISTRADOR`) |
|---|:---:|:---:|:---:|
| Ver historial de sus propias mascotas | ✅ | ✅ | ✅ |
| Ver historial de cualquier mascota | ❌ | ✅ | ✅ |
| Agendar / cancelar sus citas | ✅ | — | — |
| Atender citas y registrar consultas | ❌ | ✅ | ✅ |
| Agregar / editar observaciones clínicas | ❌ | ✅ | ✅ |
| Gestionar productos, servicios y veterinarios | ❌ | ❌ | ✅ |
| Ver reportes y cobros | ❌ | ❌ | ✅ |

---

## 🧪 Pruebas

```bash
# Backend: pruebas unitarias y de autorización
dotnet test api/tests/PetCare.Tests/PetCare.Tests.csproj
```

La suite cubre reglas de negocio, casos de uso, validaciones y autorización por roles.

Para compilar la app:

```bash
./gradlew :mobile:assembleDebug
```

---

## 🔧 Solución de problemas

### La app muestra "Sin conexión con el servidor"

- Verifica que `API_BASE_URL` apunte a la IP correcta.
- Para el emulador usa `http://10.0.2.2:5000`; para un dispositivo físico, la IP LAN de tu PC.
- La API debe escuchar en `0.0.0.0`, no solo en `localhost`.
- El proyecto ya incluye `android:usesCleartextTraffic="true"` y `network_security_config.xml` para desarrollo local.

### Error 401 Unauthorized

- Revisa el correo y la contraseña.
- Confirma que el usuario tenga `email_verificado = 1` en MySQL.
- Si cambiaste `Jwt__Secret`, los tokens anteriores dejan de ser válidos: vuelve a iniciar sesión.

### Error de conexión a MySQL

- Comprueba host, puerto, usuario y contraseña en `ConnectionStrings__MySql`.
- Si la base es remota, verifica que el usuario tenga permisos desde tu IP.
- Ejecuta `migrate` para crear las tablas.

### Las notificaciones push no llegan

1. Confirma que `mobile/google-services.json` existe y corresponde al package `com.uth.proyectofinal`.
2. Confirma que `api/src/PetCare.Api/firebase-service-account.json` existe y que `Firebase__ServiceAccountPath` apunta a él.
3. Usa un emulador **con Google Play Services** o un dispositivo físico.
4. Acepta el permiso de notificaciones (`POST_NOTIFICATIONS`) en Android 13+.
5. Inicia sesión en la app para registrar el token FCM y prueba con `POST /api/notificaciones/prueba`.
6. Si la API escribe `[push-dev]` en consola, Firebase no está activo: revisa la ruta de la cuenta de servicio.

### El emulador inicia congelado o en pantalla negra

- En Android Studio: **Device Manager → Cold Boot Now**.
- Asigna al AVD al menos **4 GB de RAM** y **512 MB de VM Heap**.

### `InvalidCastException: System.DateTime to System.DateOnly`

- El `PetCareDbContext` ya incluye los conversores `DateOnly ↔ DateTime` en `OnModelCreating`. No los elimines.

---

## 👥 Equipo

| Integrante | Cuenta |
|---|---|
| José Fernando Orellana Reyes | 202210010352 |
| Carlos Roberto Cardenas Martínez | 202430010599 |
| Jennifer Mariela Marquez Chacon | 202330010411 |
| Michael Abad Diaz Castro | 202310040165 |
| Fernando Abad Diaz Castro | 202410040257 |
| Romel Donaldo Barahona Márquez | 202410010359 |

---

## 📚 Documentación adicional

- [`api/README.md`](api/README.md) — Detalle técnico del backend.
- [`docs/pruebas/README.md`](docs/pruebas/README.md) — Evidencias de pruebas y colecciones Postman.

---

> **Nota académica:** proyecto desarrollado para la asignatura PMOI-0602. Las credenciales incluidas en archivos de ejemplo son placeholders; no publiques secretos reales en el repositorio.
