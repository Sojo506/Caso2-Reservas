# Hallazgos y correcciones — Caso 2

### 1. Ciclo de vida incorrecto de IRepositorioReservas
- **Dónde:** Reservas.Datos/RegistroDatos.cs (línea 12)
- **Qué estaba mal:** IRepositorioReservas estaba registrado como Transient en lugar de Singleton, a pesar de almacenar los datos en una lista en memoria.
- **Qué podría haber pasado:** Cada petición HTTP recibía una instancia nueva y vacía, provocando que todas las reservas creadas se perdieran de inmediato.
- **Corrección:** Se cambió el registro a `AddSingleton<IRepositorioReservas, RepositorioReservas>()`.

