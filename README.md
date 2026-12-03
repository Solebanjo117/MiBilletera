# MiBilletera

App de finanzas personales para **Android, iOS y Windows** hecha con **.NET MAUI (.NET 10)**,
arquitectura **MVVM** (CommunityToolkit.Mvvm) y base de datos local **SQLite** (sqlite-net-pcl).

- **Dashboard**: saldo disponible, ingresos y gastos del mes, deuda pendiente y accesos rápidos.
- **Movimientos**: registrar ingresos y gastos por categoría; historial con filtros y borrado.
- **Apartados**: sobres o metas de ahorro con barra de progreso; abonar y retirar dinero.
- **Deudas**: registrar deudas, abonarles (cada abono se registra como gasto) y ver pendientes y liquidadas.

## Fases del proyecto

Cada fase es un commit en el historial de git:

| Fase | Contenido |
|------|-----------|
| 1 | Estructura, modelos, `DatabaseService` con las reglas de negocio, estilos, Shell con 4 pestañas, inyección de dependencias y pruebas unitarias |
| 2 | Dashboard (`MainPage`), formulario de nuevo movimiento e historial con filtros |
| 3 | Apartados: lista con progreso, crear, abonar, retirar y eliminar |
| 4 | Deudas: pendientes y liquidadas, crear, abonar y eliminar |

## Requisitos

- **Visual Studio 2026 Community** (necesario para .NET 10) con la carga de trabajo **Desarrollo de interfaz de usuario de aplicaciones multiplataforma de .NET** (.NET MAUI).
- **SDK de .NET 10**.
- Para **iOS**: una Mac con Xcode emparejada desde Visual Studio (no se puede compilar para iOS solo con Windows).
- Para **Android**: el emulador o un teléfono con depuración USB (Visual Studio instala el SDK de Android).

> **Importante en Windows:** clona el repositorio en una ruta corta (por ejemplo `C:\dev\MiBilletera`).
> El compilador XAML de WinUI falla con rutas de más de 260 caracteres
> (error `Input JSON file ... doesn't exist`).

## Paquetes NuGet

Ya están en `MiBilletera.csproj`; Visual Studio los restaura solo al abrir la solución.
Si creas el proyecto desde cero, instala estos:

| Paquete | Versión | Para qué |
|---------|---------|----------|
| `CommunityToolkit.Mvvm` | 8.4.2 | `[ObservableProperty]`, `[RelayCommand]`, `ObservableObject` |
| `sqlite-net-pcl` | 1.11.285 | ORM de SQLite (trae SQLitePCLRaw 3.x con el motor nativo) |

El repositorio incluye un `nuget.config` que apunta a nuget.org.

## Cómo ejecutarla

1. Abre `MiBilletera.sln` en Visual Studio.
2. Elige el destino en la barra de herramientas: **Windows Machine**, un emulador Android o un dispositivo.
3. Pulsa **F5**.

Desde la terminal (Windows):

```powershell
dotnet build MiBilletera/MiBilletera.csproj -f net10.0-windows10.0.19041.0
```

## Estructura

```
MiBilletera/
├── Models/          Transaccion, Apartado, MovimientoApartado, Deuda, Categorias, ResumenFinanciero
├── Services/        DatabaseService (SQLite + reglas), DialogService, NavigationService
├── ViewModels/      Un ViewModel por pantalla (CommunityToolkit.Mvvm)
├── Views/           Páginas XAML
├── Converters/      Convertidores de XAML (moneda, colores por tipo, etc.)
├── Helpers/         Dinero (centavos y formato), Rutas, Constantes, ColoresApp
└── Resources/       Estilos, colores, íconos y fuentes
tests/
└── MiBilletera.Tests/   Pruebas xUnit de las reglas de negocio (sin MAUI)
```

## Reglas de negocio

- **Saldo disponible = Σ Ingresos − Σ Gastos − Σ saldo de los Apartados.** Siempre se calcula, nunca se guarda.
- Los montos se guardan como **centavos (`long`)** para no perder precisión; en el código se usan como `decimal`.
- **Apartados**: empiezan en $0. Abonar requiere monto ≤ saldo disponible; retirar requiere monto ≤ saldo del apartado.
  Cada abono o retiro queda en la tabla `MovimientosApartado`. Mover dinero a un apartado **no** es un gasto.
  Al eliminar un apartado, su saldo vuelve al disponible.
- **Deudas**: lo "pagado hasta ahora" al registrarla es histórico y **no** genera gasto.
  Cada abono crea un **Gasto** con categoría *Abono a deuda* ligado a la deuda (`DeudaId`), en una sola transacción de base de datos.
  El abono no puede superar el saldo pendiente; al llegar a $0 la deuda queda **liquidada**.
- Recibir un préstamo **no** se registra como ingreso automáticamente.
- Eliminar del historial un gasto que era abono a deuda **revierte** ese abono.
  Eliminar una deuda conserva sus abonos como gastos normales (el dinero sí salió).
- "Del mes" = mes calendario actual.
- Las categorías dependen del tipo (ingreso o gasto). Para registrar el dinero que ya tienes al empezar, usa el ingreso *Saldo inicial*.
- Un gasto puede dejar el saldo disponible en negativo (por ejemplo, si gastaste efectivo que no registraste); la app te avisa antes.

## Pruebas

```powershell
dotnet test tests/MiBilletera.Tests
```

Prueban el cálculo de saldos, los resúmenes del mes, las validaciones y las reglas de apartados y deudas contra una base SQLite real.
