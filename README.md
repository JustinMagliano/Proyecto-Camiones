# Sistema de Gestión de Camiones y Stock 🚚📦

Aplicación web desarrollada en **C# / ASP.NET Core MVC** para la administración y control de flota de camiones, catálogo de productos y gestión de stock (tanto general como asignado por camión). Incluye autenticación de usuarios integrada mediante ASP.NET Core Identity.

---

## 🏗️ Estructura del Proyecto

El proyecto sigue el patrón arquitectónico **Modelo-Vista-Controlador (MVC)** estándar de ASP.NET Core:

```
Camiones/
├── prueba/                         # Proyecto principal ASP.NET Core MVC
│   ├── Areas/Identity/Pages/       # Vistas y lógica de autenticación (Login, Registro, Perfil)
│   ├── Controllers/                # Controladores que gestionan las peticiones HTTP
│   │   ├── CamionesController.cs
│   │   ├── HomeController.cs
│   │   ├── ProductosController.cs
│   │   ├── StockCamionesController.cs
│   │   └── StocksController.cs
│   ├── Data/                       # Contexto de base de datos (ApplicationDbContext)
│   ├── Migrations/                 # Migraciones de Entity Framework Core
│   ├── Models/                     # Entidades del dominio (Camión, Producto, Stock, etc.)
│   ├── ViewModels/                 # Modelos específicos para transferir datos a las vistas
│   ├── Views/                      # Vistas Razor (.cshtml) de la interfaz de usuario
│   ├── wwwroot/                    # Archivos estáticos (CSS, JavaScript, imágenes, Bootstrap)
│   ├── Program.cs                  # Punto de entrada y configuración de servicios/middleware
│   ├── appsettings.json            # Configuración general y cadenas de conexión
│   └── prueba.csproj               # Archivo de configuración y dependencias del proyecto
└── Camiones.sln                    # Archivo de solución de Visual Studio
