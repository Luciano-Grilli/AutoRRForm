# AutoRRForm 🤖

**Automatizador de Auto Reset para MU - Servidores Privados**

Un aplicativo desarrollado en .NET 8 con Windows Forms que automatiza el proceso de **Auto Reset** en el juego **MU** mediante la simulación de entrada del usuario. Diseñado específicamente para ejecutar resets automáticos en múltiples personajes de forma simultánea en servidores privados.

---

## ¿Qué es AutoRRForm?

AutoRRForm es una herramienta de automatización especializada en **MU** que permite:

- **Automatizar Auto Reset** en múltiples personajes de forma simultánea
- **Gestionar múltiples personajes** con ejecución paralela en hilos separados
- **Sincronización automática** mediante semáforos para evitar conflictos de acceso al juego
- **Logging en tiempo real** con colores para monitorear el progreso de cada personaje
- **Optimizar el grindeo** en servidores privados de MU

### ¿Qué es Auto Reset?
En MU, el **Auto Reset** es un proceso automatizado que permite:
- Resetear el nivel y las habilidades de un personaje automáticamente
- Mejorar eficientemente el Master Level sin intervención manual
- Realizar el ciclo de reset múltiples veces sin interrupción

---

## Para Qué Funciona

### Funcionalidades Principales:

1. **Auto Reset Automático**
   - Resetear personajes de MU automáticamente sin intervención manual
   - Mantener múltiples personajes resetiendo simultáneamente
   - Ideal para servidores privados con sistemas de reset

2. **Grindeo de Master Level Optimizado**
   - Automatizar el ciclo completo de reset y leveleo
   - Ejecutar el proceso sin necesidad de estar presente
   - Maximizar eficiencia en servidores privados

3. **Gestión Multijugador**
   - Controlar múltiples personajes en paralelo
   - Sincronización automática para evitar conflictos
   - Coordinación eficiente de recursos del servidor

### Personajes de Ejemplo Preconfigurados
```
- Eraclea (Master Level Objetivo: 400)
- LordDono (Master Level Objetivo: 400)  
- MGDono (Master Level Objetivo: 400)
```

---

## Características Técnicas

### Arquitectura
- **Multihilo**: Cada personaje se ejecuta en su propio thread
- **Thread-Safe**: Usa `SemaphoreSlim` para sincronización de acceso a la ventana
- **WinAPI**: Interoperabilidad con Windows mediante `P/Invoke` para:
  - Búsqueda de ventanas (`EnumWindows`, `GetWindowText`)
  - Simulación de teclado (`keybd_event`, `PostMessage`)
  - Control de ventana (`SetForegroundWindow`, `ShowWindow`)

### Componentes Principales

| Archivo | Propósito |
|---------|-----------|
| **Form1.cs** | Interfaz principal, gestión de hilos, UI |
| **AppExecution.cs** | Lógica de automatización y simulación de entrada |
| **CharacterData.cs** | Modelo de datos para personajes |
| **Characters.json** | Configuración de personajes a automatizar |
| **Program.cs** | Punto de entrada de la aplicación |

### Clases Clave

### Clases Clave

#### `CharacterData`
Representa un personaje configurado en MU:
```csharp
public class CharacterData
{
    public string Name { get; set; }              // Nombre del personaje en MU
    public string WindowPart { get; set; }        // Identificador en el título de la ventana
    public string ConditionTitlePart { get; set; } // Master Level objetivo
}
```

#### `AppExecution`
Ejecuta el auto reset para un personaje. Funciones principales:
- `EnviarTextoPostMessage()` - Simula escritura de comandos en MU
- `EnviarEnterPostMessage()` - Envía confirmación de entrada
- `EnviarCtrlFkeybdEvent()` - Simula búsqueda de ventanas (Ctrl+F)
- `BuscarVentanaYTitulo()` - Localiza la ventana del cliente MU
- `ExtraerMasterLevel()` - Lee el Master Level actual del título de la ventana

#### `Form1`
- Interfaz principal para control de personajes
- Cargador de configuración desde `Characters.json`
- Gestor de hilos para auto reset paralelo
- Monitor en tiempo real con logs coloreados

---

## Instalación y Uso

### Requisitos
- .NET 8 o superior
- Windows 10/11 (requiere WinAPI)
- Visual Studio 2022+ o Visual Studio Community (recomendado)

### Configuración

1. **Clonar el repositorio**
   ```bash
   git clone https://github.com/Luciano-Grilli/AutoRRForm.git
   cd AutoRRForm
   ```

2. **Configurar personajes** (`Characters.json`)

   Para agregar personajes, edita el archivo `Characters.json` con la información de tus personajes de MU:

   ```json
   [
     {
       "Name": "MiPersonaje",
       "WindowPart": "Título mostrado en la ventana del cliente MU",
       "ConditionTitlePart": "400"
     }
   ]
   ```

   - `Name`: Nombre identificador del personaje
   - `WindowPart`: Texto que aparece en el título de la ventana del cliente MU (ej: nombre del servidor)
   - `ConditionTitlePart`: Master Level objetivo para el reset

3. **Compilar y ejecutar**
   ```bash
   dotnet build
   dotnet run
   ```

### Uso de la Aplicación

1. Asegúrate de tener el cliente de MU abierto en el servidor privado con tus personajes
2. Configura tus personajes en `Characters.json`
3. Inicia AutoRRForm
4. La aplicación mostrará un botón para cada personaje configurado
5. Click en el botón de un personaje para iniciar su auto reset automático
6. Monitorea el progreso en el log en tiempo real:
   - 🟢 **Verde**: Operaciones de reset exitosas
   - 🔴 **Rojo**: Errores o problemas en el reset
   - ⚪ **Blanco**: Información general del proceso

---

## Flujo de Auto Reset en MU

```
┌─────────────────────────────────────┐
│  Usuario Click en Botón "Eraclea"   │
│  (Personaje MU configurado)         │
└────────────┬────────────────────────┘
             │
             ▼
┌─────────────────────────────────────┐
│  AppExecution inicia en Thread      │
│  Búsqueda de ventana del cliente MU │
└────────────┬────────────────────────┘
             │
             ▼
┌─────────────────────────────────────┐
│ Semáforo: Sección Crítica Activa    │
│ - Localizar ventana del personaje   │
│ - Leer Master Level actual          │
│ - Validar condición de reset        │
│ - Enviar comandos de reset          │
│ - Esperar completación del reset    │
│ - Delays aleatorios (anti-detección)│
│ - Repetir según configuración       │
│ Semáforo: Liberado                  │
└─────────────────────────────────────┘
```

---

## ⚠️ Consideraciones de Seguridad y Ética

**IMPORTANTE PARA SERVIDORES PRIVADOS DE MU:**

- **Permisos del servidor**: Verifica que el servidor privado permita automatización y bots
- **Términos de servicio**: Algunos servidores prohíben explícitamente automatización
- **Riesgo de ban**: El uso sin autorización puede resultar en baneos
- **Uso responsable**: Úsalo solo en servidores donde tengas permiso explícito
- **Propósitos legales**: Utiliza solo en tu propio entorno de juego personal

Este proyecto está diseñado para uso educativo y en servidores privados personales.

---

## Desarrollo Futuro

Mejoras planeadas para MU:
- [ ] Detección automática de cliente MU (sin config manual)
- [ ] Interfaz mejorada con visualización de progreso por personaje
- [ ] Sistema de timers y schedules para resets automáticos a horas específicas
- [ ] Soporte para diferentes tipos de reset (Clase, Renacimiento, etc.)
- [ ] Estadísticas y logs persistentes de resets realizados
- [ ] Anti-detección mejorada con patrones más naturales
- [ ] Sistema de alertas por Discord/Telegram

---

## Contribuciones

Las contribuciones son bienvenidas. Por favor:
1. Fork el repositorio
2. Crea una rama para tu feature (`git checkout -b feature/MiFeature`)
3. Commit tus cambios (`git commit -m 'Añade MiFeature'`)
4. Push a la rama (`git push origin feature/MiFeature`)
5. Abre un Pull Request

---

## Stack Tecnológico

- **Framework**: .NET 8
- **Lenguaje**: C# 12
- **UI**: Windows Forms
- **Interoperabilidad**: WinAPI (P/Invoke)
- **Sincronización**: SemaphoreSlim para thread-safety
- **Objetivo**: Automatización de MU en servidores privados

---

## Licencia

Este proyecto está disponible bajo la licencia especificada en el repositorio.

---

## Contacto

- **Repositorio**: https://github.com/Luciano-Grilli/AutoRRForm
- **Autor**: Luciano Grilli
- **Proyecto**: AutoRRForm - Automatizador de Auto Reset para MU

---

**¡Optimiza tu grindeo en MU!** 🚀