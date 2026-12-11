# 🎄 ChristmasKnight — Top-Down Shooter 3D en Unity

Videojuego de acción en vista cenital (*top-down shooter* estilo *Soul Knight*) ambientado en un bosque navideño nocturno, desarrollado en **Unity 6** con **C#**. El proyecto incluye una herramienta de editor automatizada para construir prefabs, materiales y escenarios 3D, además de mecánicas de niebla de guerra, 3 héroes jugables, armas desbloqueables y jefes con múltiples fases.

📦 **Descargar ejecutable para Windows (PC):** [ChristmasKnight v1.0 (Releases)](https://github.com/73659603-cloud/ChristmasKnight/releases/tag/v1.0)

---

## 📸 Vista Previa

| Selección de Héroe en Escenario 3D | Combate, Niebla de Guerra y HUD |
| :---: | :---: |
| ![Menú 3D ChristmasKnight](Capturas/menu.png) | ![Gameplay ChristmasKnight](Capturas/gameplay.png) |

---

## 🎮 Características Principales

* **3 Héroes Jugables con Estadísticas y Poderes Propios:**
  * **Santa:** Equilibrado en vida y escudo; su habilidad definitiva (*Modo Saiyajin*) dispara una ráfaga radial de 24 proyectiles y restaura escudo.
  * **Elfo:** Alta velocidad de movimiento y cadencia de disparo acelerada durante su habilidad definitiva.
  * **Muñeco de Nieve:** Tanque de alta resistencia que congela a todos los enemigos en pantalla y emite un aura de daño glacial continuo.
* **Sistema de Combate, Munición y Energía:** 3 armas desbloqueables a lo largo de los 5 niveles (cada uno con 3 oleadas), gestión de cargador con recarga manual (`R`), consumo de energía e imán de recolección de orbes.
* **Niebla de Guerra Dinámica:** Visibilidad calculada mediante intersección geométrica contra los árboles del escenario; los enemigos ocultos detrás de cobertura desaparecen hasta entrar en línea de visión.
* **Jefes Finales de 3 Fases:** Enfrentamientos en el nivel 5 (*Rana Mecánica*, *Rey Sombrío* y *Big Chungus*) con ataques en espiral, embestidas telegrafiadas, invocación de refuerzos y cambio de fase al 60 % y 25 % de vida.
* **Íconos 3D Generados en Tiempo Real:** Uso de una cámara ortográfica secundaria y `RenderTexture` para capturar miniaturas limpias de los modelos 3D de cada arma directamente en el HUD.
* **Constructor Automatizado de Proyecto (`ChristmasKnightBuilder`):** Script de editor en Unity que genera automáticamente la estructura de carpetas, materiales, 19 prefabs base y la vista previa de escena desde el menú superior.

---

## 🕹️ Controles

| Tecla / Acción | Función |
| :--- | :--- |
| **`W` `A` `S` `D`** | Mover al personaje |
| **`Mouse`** | Apuntar y desplazar cámara |
| **`Clic Izquierdo`** | Disparar arma equipada |
| **`R`** | Recargar cargador manualmente |
| **`1` `2` `3` / `Rueda`** | Cambiar entre armas desbloqueadas |
| **`Espacio` / `Clic Der.`** | Activar habilidad definitiva (al 100 %) |
| **`ESC` / `F11`** | Pausar partida / Alternar pantalla completa |

---

## 🛠️ Tecnologías Utilizadas

* **Motor:** Unity 6 (URP / Standard)
* **Lenguaje:** C#
* **Sistemas aplicados:** RenderTexture UI, LineRenderer procedural (rayos y auras), ParticleSystem, mezcla de audio independiente (BGM/SFX) e interfaz HUD mediante `OnGUI`.

---

## 📁 Estructura del Repositorio

```text
/
├── Scripts/
│   ├── ChristmasKnightGame.cs      # Lógica principal, IA de enemigos/jefes, HUD y combate
│   └── ChristmasKnightBuilder.cs   # Herramienta de editor para generar prefabs y escena 3D
├── Capturas/
│   ├── menu.jpg                    # Pantalla de selección de personajes
│   └── gameplay.jpg                # Combate en nivel 1 con HUD y minimapa
└── README.md
