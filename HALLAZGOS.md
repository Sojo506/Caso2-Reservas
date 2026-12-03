# Hallazgos y correcciones — Caso 2

### 1. Ciclo de vida incorrecto de IRepositorioReservas
- **Dónde:** Reservas.Datos/RegistroDatos.cs (línea 12)
- **Qué estaba mal:** IRepositorioReservas estaba registrado como Transient en lugar de Singleton, a pesar de almacenar los datos en una lista en memoria.
- **Qué podría haber pasado:** Cada petición HTTP recibía una instancia nueva y vacía, provocando que todas las reservas creadas se perdieran de inmediato.
- **Corrección:** Se cambió el registro a `AddSingleton<IRepositorioReservas, RepositorioReservas>()`.

### 2. Control de acceso roto en AdminController
- **Dónde:** Reservas.Web/Controllers/AdminController.cs (línea 7)
- **Qué estaba mal:** El controlador no tenía restricción por rol; solo se ocultaba el enlace en la barra de navegación.
- **Qué podría haber pasado:** Cualquier estudiante autenticado podía entrar directamente a /Admin/Reservas y ver todas las reservas del sistema.
- **Corrección:** Se agregó [Authorize(Roles = nameof(RolUsuario.Admin))] a AdminController.

### 3. IDOR en Detalle y Cancelar de reservas
- **Dónde:** Reservas.Web/Controllers/ReservasController.cs (líneas 56-68) y Reservas.Flujo/ServicioReservas.cs (líneas 18-26)
- **Qué estaba mal:** Detalle y Cancelar no verificaban si la reserva pertenecía al usuario autenticado ni si era administrador; además Detalle accedía directo al repositorio sin manejar ids inexistentes.
- **Qué podría haber pasado:** Cualquier estudiante podía consultar o cancelar reservas de otros usuarios cambiando el id en la petición, o provocar un error 500 con un id inexistente.
- **Corrección:** Se actualizaron `Obtener` y `Cancelar` en `IServicioReservas` y `ServicioReservas` para validar propietario o rol `Admin` (lanzando `AccesoDenegadoException`), y en `ReservasController` se manejan `NoEncontradoException` (`NotFound`) y `AccesoDenegadoException` (`Forbid`).

### 4. Overposting, falta de ModelState.IsValid y violación de capas en Crear
- **Dónde:** Reservas.Web/Controllers/ReservasController.cs (líneas 9-54) y Reservas.Web/Views/Reservas/Crear.cshtml (línea 1)
- **Qué estaba mal:** El POST Crear recibía la entidad Reserva directamente sin validar ModelState, aceptaba UsuarioCorreo desde el formulario si no venía vacío, e inyectaba repositorios de Datos en el controlador saltándose la capa Flujo.
- **Qué podría haber pasado:** Un atacante podía crear reservas a nombre de otros usuarios o con estado/datos inválidos, además de romper la arquitectura en 4 capas.
- **Corrección:** Se agregó `Crear(NuevaReservaDto, string)` a `IServicioReservas` y `ServicioReservas` asignando siempre el propietario desde la sesión y `Estado = EstadoReserva.Confirmada`; `ReservasController` y `Crear.cshtml` ahora usan `NuevaReservaVm`, validan `ModelState.IsValid` y solo dependen de `IServicioReservas`.

### 5. Open Redirect en inicio de sesión
- **Dónde:** Reservas.Web/Controllers/CuentaController.cs (líneas 54-55)
- **Qué estaba mal:** Se redirigía directamente al valor de ReturnUrl sin validar si era una URL local de la aplicación.
- **Qué podría haber pasado:** Un atacante podía construir un enlace de phishing con una URL externa en ReturnUrl para redirigir a la víctima a un sitio malicioso después de iniciar sesión.
- **Corrección:** Se validó con `Url.IsLocalUrl(vm.ReturnUrl)` y se reemplazó `Redirect` por `LocalRedirect`.

### 6. Falta de protección Anti-CSRF en peticiones POST
- **Dónde:** Reservas.Web/Program.cs (línea 9) y controladores con acciones POST (CuentaController y ReservasController)
- **Qué estaba mal:** Ninguna acción POST validaba el token antiforgery, ni existía un filtro global de validación.
- **Qué podría haber pasado:** Un sitio externo malicioso podía forzar a un usuario autenticado a crear o cancelar reservas, o cerrar sesión, mediante ataques CSRF.
- **Corrección:** Se registró globalmente `AutoValidateAntiforgeryTokenAttribute` en `AddControllersWithViews(...)` en `Program.cs`.

### 7. Contraseñas registradas en texto plano en los logs
- **Dónde:** Reservas.Web/Controllers/CuentaController.cs (línea 32)
- **Qué estaba mal:** Al intentar iniciar sesión se escribía la contraseña del usuario en texto plano en los logs de la aplicación.
- **Qué podría haber pasado:** Cualquier persona o sistema con acceso a la consola, archivos de log o herramientas de monitoreo obtendría las credenciales reales de los usuarios.
- **Corrección:** Se eliminó el parámetro `{Clave}` del mensaje de `_logger.LogInformation(...)`, registrando únicamente el correo del intento.

### 8. Credenciales quemadas en appsettings.json
- **Dónde:** Reservas.Web/appsettings.json (líneas 9-12) y Reservas.Web/Program.cs (líneas 33-35)
- **Qué estaba mal:** Las contraseñas de los usuarios semilla (Semilla:ClaveAdmin y Semilla:ClaveEstudiante) estaban escritas en texto plano en appsettings.json dentro del repositorio, contradiciendo las indicaciones de usar User Secrets, y Program.cs asumía su existencia con el operador !.
- **Qué podría haber pasado:** Cualquier persona con acceso al repositorio obtenía las credenciales de administrador y estudiantes; además, al quitarlas sin validar, la aplicación fallaría con un error genérico al arrancar.
- **Corrección:** Se eliminó la sección `Semilla` de `appsettings.json` y se agregó validación en `Program.cs` para exigir que `Semilla:ClaveAdmin` y `Semilla:ClaveEstudiante` estén configuradas por User Secrets o variables de entorno.

### 9. Hash de contraseñas inseguro con SHA-256 sin salt
- **Dónde:** Reservas.Abstracciones/HasherClave.cs (líneas 9-15)
- **Qué estaba mal:** Se usaba SHA-256 directo sin salt ni iteraciones (KDF) y se comparaban hashes con == en lugar de comparación en tiempo constante.
- **Qué podría haber pasado:** Ante una filtración de hashes, las contraseñas se podrían descifrar rápidamente mediante tablas arcoíris o fuerza bruta, dos usuarios con la misma clave tendrían el mismo hash y la verificación sería susceptible a timing attacks.
- **Corrección:** Se reemplazó por `Rfc2898DeriveBytes.Pbkdf2` (SHA-256, 100 000 iteraciones) con salt aleatorio de 16 bytes por contraseña y verificación con `CryptographicOperations.FixedTimeEquals`.

