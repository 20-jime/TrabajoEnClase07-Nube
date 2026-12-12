# Trabajo en Clase 07: Publicar la aplicación en un proveedor de nube

BSI-19 Programación Avanzada. Este trabajo publica en **Azure App Service** la aplicación del Trabajo en Clase 06 (parqueo con perfiles y login de GitHub). Cada `git push` a `main` la vuelve a publicar automáticamente con **GitHub Actions**.

**Cambios respecto al Trabajo 06** (para que funcione en la nube):

| Cambio | Por qué |
|---|---|
| `Parqueo.Mvc/appsettings.Production.json` | En Azure, la base SQLite y los JSON se guardan en `/home/datos`, la única carpeta persistente del App Service. |
| Carpeta `DatosIniciales` en la publicación | La primera vez que arranca en Azure, la app copia los JSON iniciales a `/home/datos` y crea la base. |
| `UseForwardedHeaders()` en `Program.cs` | Azure recibe HTTPS y reenvía por HTTP. Sin esto, el callback de GitHub saldría con `http://` y GitHub lo rechazaría. |
| Hub de SignalR dentro del MVC | En la nube se publica una sola aplicación. La Caja avisa a las gráficas cuando registra una entrada o una salida. |
| `.github/workflows/publicar-azure.yml` | Compila y publica `Parqueo.Mvc` en Azure con cada push. |
| `<RollForward>Major</RollForward>` en `Parqueo.Mvc.csproj` | Permite ejecutar en el runtime .NET 10 de Azure lo compilado para .NET 8. |

---

## Publicar en Azure (paso a paso)

### 1. Activar Azure for Students
Entra a https://azure.microsoft.com/free/students y activa la cuenta con tu **correo de la universidad**. No pide tarjeta.

### 2. Crear la Web App
1. Entra a https://portal.azure.com → **Crear un recurso** → **Aplicación web** (*Web App*).
2. Llena la pestaña **Datos básicos**:
   - **Suscripción:** Azure for Students
   - **Grupo de recursos:** *Crear nuevo* → `rg-parqueo`
   - **Nombre:** `parqueo-20jime`. Si aparece la opción *Nombre de host predeterminado único*, desactívala para que la URL sea simple.
   - **Publicar:** Código
   - **Pila del entorno en tiempo de ejecución:** **.NET 10 (LTS)**. El proyecto está compilado para .NET 8, pero con `RollForward=Major` corre en .NET 10. Azure ya no ofrece .NET 8, que perdió soporte el 10/11/2026.
   - **Sistema operativo:** **Linux**
   - **Región:** la que te permita tu suscripción (por ejemplo *East US 2*)
   - **Plan de precios:** crea uno nuevo y elige **Gratis F1**
3. Presiona **Revisar y crear** → **Crear**. Espera a que diga *La implementación se completó*.

La URL de tu app queda así: **https://parqueo-20jime.azurewebsites.net**

### 3. Descargar el perfil de publicación
1. En tu Web App: **Configuración** → **Configuración** (*Configuration*) → pestaña **Configuración general**.
2. Activa **Credenciales de publicación de autenticación básica de SCM** y **Guardar**.
3. Ve a **Información general** (*Overview*) → **Descargar perfil de publicación**. Se descarga un archivo `.PublishSettings`.

### 4. Guardar el perfil en GitHub
1. Crea un repositorio nuevo, por ejemplo `TrabajoEnClase07-Nube`.
2. En el repositorio: **Settings** → **Secrets and variables** → **Actions** → **New repository secret**.
   - **Name:** `AZURE_WEBAPP_PUBLISH_PROFILE`
   - **Secret:** abre el `.PublishSettings` con el Bloc de notas, copia **todo** y pégalo aquí.

### 5. Crear una app de GitHub OAuth para la nube
La app del Trabajo 06 tiene como callback `http://localhost:5200`, así que para la nube se registra otra:
1. GitHub → Settings → Developer settings → OAuth Apps → **New OAuth App**.
   - **Homepage URL:** `https://parqueo-20jime.azurewebsites.net`
   - **Authorization callback URL:** `https://parqueo-20jime.azurewebsites.net/signin-github`
2. Copia el **Client ID** y genera un **Client Secret**.
3. En Azure, en tu Web App: **Configuración** → **Variables de entorno** → **Agregar**, y crea estas dos:

   | Nombre | Valor |
   |---|---|
   | `Autenticacion__GitHub__ClientId` | tu Client ID |
   | `Autenticacion__GitHub__ClientSecret` | tu Client Secret |

   Usa **dos guiones bajos** (`__`). Luego **Aplicar** → **Confirmar**.

### 6. Subir el código (y con eso se publica)
```bash
git init
git add .
git commit -m "Preparar la aplicación para Azure y agregar despliegue con GitHub Actions"
git branch -M main
git remote add origin https://github.com/20-jime/TrabajoEnClase07-Nube.git
git push -u origin main
```
En GitHub, la pestaña **Actions** muestra el workflow *Publicar en Azure*. Cuando quede en verde (2 o 3 minutos), abre https://parqueo-20jime.azurewebsites.net

> La primera carga puede tardar unos 30 segundos: el plan gratuito "duerme" la aplicación cuando no se usa.

### Si algo falla
- **El workflow falla en "Subir a Azure App Service":** revisa que el secreto se llame exactamente `AZURE_WEBAPP_PUBLISH_PROFILE`, y que el nombre en `AZURE_WEBAPP_NAME` (dentro del archivo `.github/workflows/publicar-azure.yml`) sea igual al de tu Web App. Luego, en Actions, usa **Re-run jobs**.
- **GitHub dice "redirect_uri is not associated":** la callback URL de la OAuth App no coincide con la URL real de tu Web App.
- **Error 500 o la página no carga:** en Azure, **Supervisión** → **Secuencia de registro** (*Log stream*) muestra el error.

---

## Contenido heredado del Trabajo en Clase 06

### Perfiles y permisos

Así quedan cargados en `PRQ_RolPermisos` (archivo `Datos/prq_rol_permisos.json`):

| Perfil | Gráficas | Parqueos | Automóviles | Ingresos (caja) | Usuarios |
|---|---|---|---|---|---|
| Invitado (sin sesión) | Lectura | Lectura | Lectura | Lectura | — |
| **ReadOnly** (por defecto) | Lectura | Lectura | Lectura | Lectura | — |
| **Cajero** | Lectura | Lectura | Lectura | **Escritura** | — |
| **Administrador** | Escritura | Escritura | Escritura | Escritura | Escritura |

Los controladores se protegen con un atributo propio, por ejemplo:

```csharp
[Permiso(Recursos.Ingresos, NivelesAcceso.Lectura)]          // ver la caja: cualquiera
public class IngresosController : Controller
{
    [HttpPost]
    [Permiso(Recursos.Ingresos, NivelesAcceso.Escritura)]    // registrar: Cajero o Administrador
    public async Task<IActionResult> Entrada(int idParqueo, int idAutomovil) { ... }
}
```

- Si un **invitado** intenta escribir, se le envía a *Iniciar sesión*.
- Si un usuario autenticado **sin permiso** intenta escribir, ve *Acceso denegado*.
- Los botones de crear, editar y registrar solo se muestran a quien tiene permiso.

---

### 1. Registrar la aplicación en GitHub (proveedor de credenciales)

1. Entra a GitHub → tu foto (arriba a la derecha) → **Settings** → abajo a la izquierda **Developer settings** → **OAuth Apps** → **New OAuth App**.
2. Llena el formulario:
   - **Application name:** `Parqueo TC06`
   - **Homepage URL:** `http://localhost:5200`
   - **Authorization callback URL:** `http://localhost:5200/signin-github`
3. Presiona **Register application**.
4. Copia el **Client ID**. Luego presiona **Generate a new client secret** y copia el secreto: GitHub solo lo muestra una vez.
5. En la terminal de VS Code, guarda las dos claves con *user-secrets*. Así no quedan en `appsettings.json` ni se suben a GitHub:

   ```bash
   cd Parqueo.Mvc
   dotnet user-secrets set "Autenticacion:GitHub:ClientId" "PEGA_AQUI_EL_CLIENT_ID"
   dotnet user-secrets set "Autenticacion:GitHub:ClientSecret" "PEGA_AQUI_EL_SECRET"
   cd ..
   ```

> ⚠️ **Nunca** pegues el Client Secret en `appsettings.json`: ese archivo se sube a GitHub.

En `Parqueo.Mvc/appsettings.json`, `AdministradoresIniciales` contiene `20-jime`. Ese usuario de GitHub recibe el perfil Administrador la primera vez que entra, para que alguien pueda asignar perfiles a los demás. Cámbialo si tu usuario es otro.

### 2. Ejecutar

```bash
# Terminal 1
cd Parqueo.Api
dotnet run

# Terminal 2
cd Parqueo.Mvc
dotnet run
```

Abre http://localhost:5200. También puedes usar F5 → **"API + MVC"**.

La base `Datos/parqueo.db` se crea sola. Si existe una de la tarea anterior sin las tablas de seguridad, se vuelve a crear automáticamente.

### 3. Probar los perfiles

1. **Invitado:** sin iniciar sesión, entra a **Caja**. Se ve la lista, pero aparece "Modo solo lectura" y no hay botones para registrar.
2. **Iniciar sesión → Ingresar o registrarse con GitHub.** Al volver, tu usuario queda creado en `PRQ_Usuarios` con el perfil ReadOnly, más Administrador si está en `AdministradoresIniciales`.
3. Como Administrador, entra a **Usuarios** → *Cambiar perfiles* para asignar Cajero a otra persona. El cambio aplica de inmediato.
4. **Ingreso de prueba** (solo en Development): en la página de iniciar sesión hay tres botones (ReadOnly, Cajero, Administrador) que crean usuarios de prueba. Sirven para ver los tres perfiles sin tener tres cuentas de GitHub. Se desactivan con `"PermitirIngresoDePrueba": false` en `appsettings.Development.json`.

### 4. Base de datos y JSON

`appsettings.json` decide de dónde sale cada consulta. Todo pasa por las clases del proyecto Repositorio:

```json
"FuentesPorOperacion": {
  "Provincias":   "Json",
  "Parqueos":     "BaseDatos",
  "Automoviles":  "Json",
  "Estadisticas": "BaseDatos",
  "Ingresos":     "BaseDatos",
  "Usuarios":     "BaseDatos",
  "Roles":        "Json"
}
```

- `Usuarios`: tablas `PRQ_Usuarios` y `PRQ_UsuarioRoles` (BD) o `prq_usuarios.json` y `prq_usuario_roles.json`.
- `Roles`: tablas `PRQ_Roles` y `PRQ_RolPermisos` (BD) o `prq_roles.json` y `prq_rol_permisos.json`.

La pantalla **Usuarios** muestra arriba qué fuente se está usando.

### 5. Archivos nuevos principales

| Archivo | Qué hace |
|---|---|
| `Parqueo.Repositorio/Modelos/Seguridad.cs` | Modelos PRQ de seguridad y constantes de roles y controladores |
| `Parqueo.Repositorio/Implementaciones/UsuarioRepositorio*.cs` | Repositorio de seguridad: BD, JSON y selector |
| `Parqueo.Repositorio/Servicios/ServicioSeguridad.cs` | Alta de usuarios con perfil por defecto, roles y permisos efectivos |
| `Parqueo.Repositorio/Servicios/ServicioCaja.cs` | Vehículos dentro del parqueo, salida y cálculo del cobro |
| `Parqueo.Mvc/Seguridad/AutenticacionGitHub.cs` | Configuración OAuth con GitHub y registro del usuario al volver |
| `Parqueo.Mvc/Seguridad/Permisos.cs` | Atributo `[Permiso]`, políticas, handler y carga de roles en cada solicitud |
| `Parqueo.Mvc/Controllers/CuentaController.cs` | Iniciar sesión, cerrar sesión, perfil y acceso denegado |
| `Parqueo.Mvc/Controllers/IngresosController.cs` | Caja: entrada, salida y recibo de cobro |
| `Parqueo.Mvc/Controllers/UsuariosController.cs` | Administración de perfiles (solo Administrador) |

### 6. Ejecutar localmente (igual que antes)

Ver secciones anteriores. Localmente sigue usando `../Datos` y el API en http://localhost:5100.

### 7. Commits del Trabajo 06

```bash
git init
git add Parqueo.Repositorio Datos
git commit -m "Repositorio: tablas de usuarios, roles y permisos"
git add Parqueo.Mvc/Seguridad Parqueo.Mvc/Program.cs Parqueo.Mvc/Parqueo.Mvc.csproj Parqueo.Mvc/appsettings*.json
git commit -m "MVC: autenticación con GitHub y autorización por permisos"
git add .
git commit -m "MVC: caja de ingresos y cobros, mantenimientos y administración de usuarios"
git branch -M main
git remote add origin https://github.com/20-jime/TrabajoEnClase06-Autenticacion.git
git push -u origin main
```
