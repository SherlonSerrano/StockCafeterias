# Verificación EI — Grupo 08

Base: commit 6e05dab de main (PA4). No se modifica la base original. El instalador crea un worktree separado y dos soluciones. No publica cambios automáticamente.

## Pruebas antes de grabar/entregar

1. Compilar ambas soluciones en Release con .NET 10. Ejecutar sobre una copia de SQL Server, no la BD original.
2. Windows: login correcto e incorrecto; abrir Productos, Insumos, Usuarios y consulta Stock por Local dentro del MDI. Verificar permisos de administrador, encargado e invitado y cerrar ventanas hijas.
3. Web: login correcto/incorrecto; URL directa sin autenticación, permisos de roles, cierre de sesión. Verificar las seis tarjetas originales y nuevo acceso a Cierre diario.
4. Cada CRUD: filtro por texto/estado, página 1 y 2, registro/edición/desactivación. Exportar XLSX con filtros, comprobar todos los registros filtrados, no solamente la página actual. No exportar hashes.
5. Cierre diario: seleccionar local activo, cargar insumos, completar conteos (incluido cero y una diferencia), registrar, revisar cabecera, responsable y detalles en historial. Intentar duplicado del mismo local y día, cantidad negativa, detalle incompleto y stock cambiado desde la carga. Verificar que no queden cierres parciales. El cierre registra cantidades físicas y esperadas, no cambia existencias automáticamente. Los movimientos siguen siendo independientes.
6. Comprobar que las consultas PA4 (Stock por Local, Alertas y Movimientos por Período) siguen funcionando.
7. Revisar git diff, confirmar que no se suban archivos de prueba o cadenas locales y solo entonces crear commit/push/PR.

## Base de pruebas

Para ejecutar desde PowerShell (cambiar el nombre si la copia de pruebas se llama distinto):

```powershell
$env:STOCKCAFETERIAS_CONNECTION = 'Server=localhost;Database=StockCafeterias_PA4_Prueba;Trusted_Connection=True;TrustServerCertificate=True;'
$env:ConnectionStrings__DefaultConnection = $env:STOCKCAFETERIAS_CONNECTION
```

Estas variables solo afectan los procesos que se inician desde esa consola. No modificar appsettings.json para entregar. La base debe tener los procedimientos PA3/PA4 y los usuarios demo con hash válido. Se conservan los modelos existentes; no se necesita migración para el cierre.

## Pendiente de verificación

Este paquete no se ha compilado ni ejecutado contra SQL Server en el entorno de preparación. No afirmar que las pruebas pasaron hasta ejecutarlas. No se generan archivos MDF/LDF ni se modifica la bitácora con resultados no comprobados.
