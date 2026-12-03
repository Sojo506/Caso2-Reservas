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

