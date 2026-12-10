#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

[InitializeOnLoad]
public static class ChristmasKnightBuilder
{
    static Dictionary<string, Material> matCache = new Dictionary<string, Material>();

    // Oculta automáticamente la vista previa de Hierarchy al pulsar Play para evitar duplicados
    static ChristmasKnightBuilder()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                GameObject preview = GameObject.Find("Escenario_VistaPrevia");
                if (preview != null) Object.Destroy(preview);
            }
        };
    }

    [MenuItem("ChristmasKnight/Construir Proyecto Completo (Assets + Escena)")]
    public static void BuildFullProject()
    {
        matCache.Clear();

        // 1. Crear estructura profesional de carpetas en Assets
        EnsureFolder("Assets", "Resources");
        EnsureFolder("Assets/Resources", "Modelos");
        EnsureFolder("Assets/Resources", "Sonidos");
        EnsureFolder("Assets/Resources", "Fuentes");
        EnsureFolder("Assets", "Materiales");

        // 2. Generar y guardar todos los Prefabs reales en Assets/Resources/Modelos
        CreateHeroPrefabs();
        CreateWeaponPrefabs();
        CreateEnemyAndBossPrefabs();
        CreateEnvironmentPrefabs();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 3. Organizar Hierarchy y crear el Escenario 3D visible en la escena
        SetupSceneHierarchy();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog(
            "ChristmasKnight Construido",
            "¡Listo! Se crearon todas las carpetas, materiales, 19 Prefabs en Assets/Resources/Modelos y el escenario 3D en Hierarchy.\n\nYa puedes editar cualquier Prefab, cambiar materiales o reemplazarlo por modelos descargados.",
            "¡Genial!"
        );
    }

    [MenuItem("ChristmasKnight/Eliminar Vista Previa de Escena")]
    public static void ClearPreviewOnly()
    {
        GameObject prev = GameObject.Find("Escenario_VistaPrevia");
        if (prev != null)
        {
            Object.DestroyImmediate(prev);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
    }

    // =========================================================================
    // CREACIÓN DE PREFABS (HÉROES, ARMAS, ENEMIGOS, JEFES Y ENTORNO)
    // =========================================================================
    static void CreateHeroPrefabs()
    {
        // SANTA
        GameObject santa = new GameObject("Heroe_Santa");
        AddPart(santa, PrimitiveType.Cube, new Vector3(-0.24f, -0.78f, 0), new Vector3(0.32f, 0.35f, 0.48f), "Negro", Color.black);
        AddPart(santa, PrimitiveType.Cube, new Vector3(0.24f, -0.78f, 0), new Vector3(0.32f, 0.35f, 0.48f), "Negro", Color.black);
        AddPart(santa, PrimitiveType.Capsule, new Vector3(0, -0.05f, 0), new Vector3(0.95f, 0.72f, 0.9f), "RojoSanta", new Color(0.82f, 0.08f, 0.1f));
        AddPart(santa, PrimitiveType.Cylinder, new Vector3(0, -0.52f, 0), new Vector3(1.02f, 0.12f, 0.96f), "BlancoNieve", Color.white);
        AddPart(santa, PrimitiveType.Cylinder, new Vector3(0, -0.15f, 0), new Vector3(1.0f, 0.12f, 0.94f), "Negro", Color.black);
        AddPart(santa, PrimitiveType.Cube, new Vector3(0, -0.15f, 0.47f), new Vector3(0.28f, 0.24f, 0.08f), "DoradoBrillante", new Color(1f, 0.82f, 0.15f), true, 0.8f);
        AddPart(santa, PrimitiveType.Cube, new Vector3(0, 0.05f, -0.55f), new Vector3(0.65f, 0.75f, 0.42f), "Madera", new Color(0.45f, 0.25f, 0.12f));
        AddPart(santa, PrimitiveType.Cube, new Vector3(0.12f, 0.52f, -0.55f), new Vector3(0.3f, 0.3f, 0.3f), "VerdeRegalo", Color.green);
        AddPart(santa, PrimitiveType.Sphere, new Vector3(0, 0.88f, 0), new Vector3(0.68f, 0.68f, 0.68f), "Piel", new Color(1f, 0.82f, 0.68f));
        AddPart(santa, PrimitiveType.Sphere, new Vector3(-0.14f, 0.96f, 0.3f), new Vector3(0.1f, 0.1f, 0.08f), "Negro", Color.black);
        AddPart(santa, PrimitiveType.Sphere, new Vector3(0.14f, 0.96f, 0.3f), new Vector3(0.1f, 0.1f, 0.08f), "Negro", Color.black);
        AddPart(santa, PrimitiveType.Sphere, new Vector3(0, 0.68f, 0.28f), new Vector3(0.62f, 0.52f, 0.38f), "BlancoNieve", Color.white);
        AddPart(santa, PrimitiveType.Cylinder, new Vector3(0, 1.18f, 0), new Vector3(0.76f, 0.1f, 0.76f), "BlancoNieve", Color.white);
        AddPart(santa, PrimitiveType.Cylinder, new Vector3(0, 1.45f, -0.06f), new Vector3(0.55f, 0.28f, 0.55f), "RojoSanta", new Color(0.85f, 0.08f, 0.1f));
        AddPart(santa, PrimitiveType.Sphere, new Vector3(0, 1.78f, -0.15f), new Vector3(0.28f, 0.28f, 0.28f), "BlancoNieve", Color.white);
        AddPart(santa, PrimitiveType.Capsule, new Vector3(-0.56f, 0.1f, 0.05f), new Vector3(0.26f, 0.42f, 0.26f), "RojoSanta", new Color(0.82f, 0.08f, 0.1f));
        AddPart(santa, PrimitiveType.Capsule, new Vector3(0.56f, 0.1f, 0.15f), new Vector3(0.26f, 0.42f, 0.26f), "RojoSanta", new Color(0.82f, 0.08f, 0.1f));
        SaveAsModelPrefab(santa, "Heroe_Santa");

        // ELFO
        GameObject elfo = new GameObject("Heroe_Elfo");
        AddPart(elfo, PrimitiveType.Cube, new Vector3(-0.2f, -0.78f, 0.05f), new Vector3(0.24f, 0.32f, 0.46f), "Madera", new Color(0.45f, 0.22f, 0.08f));
        AddPart(elfo, PrimitiveType.Cube, new Vector3(0.2f, -0.78f, 0.05f), new Vector3(0.24f, 0.32f, 0.46f), "Madera", new Color(0.45f, 0.22f, 0.08f));
        AddPart(elfo, PrimitiveType.Capsule, new Vector3(0, -0.1f, 0), new Vector3(0.72f, 0.65f, 0.68f), "VerdeElfo", new Color(0.08f, 0.68f, 0.22f));
        AddPart(elfo, PrimitiveType.Cylinder, new Vector3(0, -0.18f, 0), new Vector3(0.78f, 0.1f, 0.74f), "Negro", Color.black);
        AddPart(elfo, PrimitiveType.Cube, new Vector3(0, -0.18f, 0.37f), new Vector3(0.22f, 0.18f, 0.08f), "DoradoBrillante", Color.yellow, true, 0.8f);
        AddPart(elfo, PrimitiveType.Cylinder, new Vector3(0, 0.48f, 0), new Vector3(0.62f, 0.12f, 0.62f), "RojoSanta", new Color(0.88f, 0.12f, 0.12f));
        AddPart(elfo, PrimitiveType.Cube, new Vector3(-0.2f, 0.25f, -0.4f), new Vector3(0.2f, 0.48f, 0.14f), "RojoSanta", new Color(0.88f, 0.12f, 0.12f));
        AddPart(elfo, PrimitiveType.Sphere, new Vector3(0, 0.85f, 0), new Vector3(0.62f, 0.62f, 0.62f), "Piel", new Color(1f, 0.86f, 0.72f));
        AddPart(elfo, PrimitiveType.Cube, new Vector3(-0.38f, 0.88f, 0), new Vector3(0.26f, 0.12f, 0.12f), "Piel", new Color(1f, 0.86f, 0.72f));
        AddPart(elfo, PrimitiveType.Cube, new Vector3(0.38f, 0.88f, 0), new Vector3(0.26f, 0.12f, 0.12f), "Piel", new Color(1f, 0.86f, 0.72f));
        AddPart(elfo, PrimitiveType.Sphere, new Vector3(-0.13f, 0.92f, 0.27f), new Vector3(0.1f, 0.1f, 0.08f), "Negro", Color.black);
        AddPart(elfo, PrimitiveType.Sphere, new Vector3(0.13f, 0.92f, 0.27f), new Vector3(0.1f, 0.1f, 0.08f), "Negro", Color.black);
        AddPart(elfo, PrimitiveType.Cylinder, new Vector3(0, 1.15f, 0), new Vector3(0.66f, 0.08f, 0.66f), "RojoSanta", Color.red);
        AddPart(elfo, PrimitiveType.Cylinder, new Vector3(0, 1.48f, -0.05f), new Vector3(0.42f, 0.35f, 0.42f), "VerdeElfo", new Color(0.08f, 0.72f, 0.22f));
        AddPart(elfo, PrimitiveType.Sphere, new Vector3(0, 1.88f, -0.1f), new Vector3(0.22f, 0.22f, 0.22f), "DoradoBrillante", Color.yellow, true, 1.2f);
        AddPart(elfo, PrimitiveType.Capsule, new Vector3(-0.46f, 0.08f, 0.05f), new Vector3(0.2f, 0.38f, 0.2f), "VerdeElfo", new Color(0.08f, 0.68f, 0.22f));
        AddPart(elfo, PrimitiveType.Capsule, new Vector3(0.46f, 0.08f, 0.15f), new Vector3(0.2f, 0.38f, 0.2f), "VerdeElfo", new Color(0.08f, 0.68f, 0.22f));
        SaveAsModelPrefab(elfo, "Heroe_Elfo");

        // MUÑECO DE NIEVE
        GameObject muneco = new GameObject("Heroe_Muneco");
        AddPart(muneco, PrimitiveType.Sphere, new Vector3(0, -0.35f, 0), new Vector3(1.25f, 1.15f, 1.25f), "BlancoNieve", Color.white);
        AddPart(muneco, PrimitiveType.Sphere, new Vector3(0, 0.42f, 0), new Vector3(0.95f, 0.88f, 0.95f), "BlancoNieve", Color.white);
        AddPart(muneco, PrimitiveType.Sphere, new Vector3(0, 1.08f, 0), new Vector3(0.68f, 0.68f, 0.68f), "BlancoNieve", Color.white);
        AddPart(muneco, PrimitiveType.Sphere, new Vector3(0, 0.55f, 0.45f), new Vector3(0.13f, 0.13f, 0.13f), "Negro", Color.black);
        AddPart(muneco, PrimitiveType.Sphere, new Vector3(0, 0.32f, 0.47f), new Vector3(0.13f, 0.13f, 0.13f), "Negro", Color.black);
        AddPart(muneco, PrimitiveType.Sphere, new Vector3(-0.14f, 1.16f, 0.3f), new Vector3(0.11f, 0.11f, 0.11f), "Negro", Color.black);
        AddPart(muneco, PrimitiveType.Sphere, new Vector3(0.14f, 1.16f, 0.3f), new Vector3(0.11f, 0.11f, 0.11f), "Negro", Color.black);
        AddPart(muneco, PrimitiveType.Cube, new Vector3(0, 1.06f, 0.45f), new Vector3(0.14f, 0.14f, 0.48f), "NaranjaZanahoria", new Color(1f, 0.45f, 0f));
        AddPart(muneco, PrimitiveType.Cylinder, new Vector3(0, 0.78f, 0), new Vector3(0.75f, 0.11f, 0.75f), "AzulBufanda", new Color(0.1f, 0.55f, 0.95f));
        AddPart(muneco, PrimitiveType.Cube, new Vector3(0.28f, 0.48f, 0.32f), new Vector3(0.2f, 0.45f, 0.12f), "AzulBufanda", new Color(0.1f, 0.55f, 0.95f));
        AddPart(muneco, PrimitiveType.Cylinder, new Vector3(0, 1.40f, 0), new Vector3(0.9f, 0.06f, 0.9f), "SombreroOscuro", new Color(0.12f, 0.12f, 0.15f));
        AddPart(muneco, PrimitiveType.Cylinder, new Vector3(0, 1.66f, 0), new Vector3(0.55f, 0.26f, 0.55f), "SombreroOscuro", new Color(0.12f, 0.12f, 0.15f));
        AddPart(muneco, PrimitiveType.Cylinder, new Vector3(0, 1.46f, 0), new Vector3(0.58f, 0.06f, 0.58f), "RojoSanta", Color.red);
        AddPart(muneco, PrimitiveType.Cube, new Vector3(-0.62f, 0.42f, 0.1f), new Vector3(0.5f, 0.12f, 0.12f), "Madera", new Color(0.45f, 0.25f, 0.1f));
        AddPart(muneco, PrimitiveType.Cube, new Vector3(0.62f, 0.42f, 0.2f), new Vector3(0.5f, 0.12f, 0.12f), "Madera", new Color(0.45f, 0.25f, 0.1f));
        SaveAsModelPrefab(muneco, "Heroe_Muneco");
    }

    static void CreateWeaponPrefabs()
    {
        // Arma 0: Bastón Rifle
        GameObject a0 = new GameObject("Arma_0");
        AddPart(a0, PrimitiveType.Cube, new Vector3(0, 0, 0.35f), new Vector3(0.16f, 0.18f, 0.95f), "BlancoNieve", Color.white);
        AddPart(a0, PrimitiveType.Cube, new Vector3(0, 0.01f, 0.2f), new Vector3(0.18f, 0.2f, 0.16f), "RojoSanta", Color.red);
        AddPart(a0, PrimitiveType.Cube, new Vector3(0, 0.01f, 0.55f), new Vector3(0.18f, 0.2f, 0.16f), "RojoSanta", Color.red);
        AddPart(a0, PrimitiveType.Cube, new Vector3(0, 0.12f, 0.25f), new Vector3(0.1f, 0.1f, 0.35f), "Negro", Color.black);
        SaveAsModelPrefab(a0, "Arma_0");

        // Arma 1: Escopeta Regalo
        GameObject a1 = new GameObject("Arma_1");
        AddPart(a1, PrimitiveType.Cube, new Vector3(0, 0, 0.34f), new Vector3(0.38f, 0.32f, 0.88f), "VerdeElfo", new Color(0.1f, 0.62f, 0.22f));
        AddPart(a1, PrimitiveType.Cube, new Vector3(0, 0, 0.36f), new Vector3(0.42f, 0.14f, 0.18f), "DoradoBrillante", Color.yellow, true, 0.9f);
        AddPart(a1, PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0.82f), new Vector3(0.28f, 0.18f, 0.28f), "FuegoCanon", new Color(1f, 0.35f, 0.1f), true, 1.3f);
        SaveAsModelPrefab(a1, "Arma_1");

        // Arma 2: Báculo Estelar
        GameObject a2 = new GameObject("Arma_2");
        GameObject staff = AddPart(a2, PrimitiveType.Cylinder, new Vector3(0, 0, 0.55f), new Vector3(0.12f, 0.78f, 0.12f), "DoradoBrillante", new Color(0.95f, 0.75f, 0.15f), true, 0.8f);
        staff.transform.localRotation = Quaternion.Euler(90, 0, 0);
        AddPart(a2, PrimitiveType.Sphere, new Vector3(0, 0, 1.38f), new Vector3(0.42f, 0.42f, 0.42f), "EnergiaCyan", new Color(0.35f, 0.95f, 1f), true, 2.8f);
        AddPart(a2, PrimitiveType.Cube, new Vector3(0, 0, 1.38f), new Vector3(0.58f, 0.12f, 0.12f), "EnergiaMagenta", Color.magenta, true, 2.2f);
        AddPart(a2, PrimitiveType.Cube, new Vector3(0, 0, 1.38f), new Vector3(0.12f, 0.58f, 0.12f), "EnergiaMagenta", Color.magenta, true, 2.2f);
        SaveAsModelPrefab(a2, "Arma_2");
    }

    static void CreateEnemyAndBossPrefabs()
    {
        // Enemigo Duende
        GameObject duende = new GameObject("Enemigo_Duende");
        AddPart(duende, PrimitiveType.Capsule, new Vector3(0, -0.15f, 0), new Vector3(0.75f, 0.58f, 0.75f), "DuendeCuerpo", new Color(0.18f, 0.45f, 0.15f));
        AddPart(duende, PrimitiveType.Sphere, new Vector3(0, 0.65f, 0), new Vector3(0.6f, 0.55f, 0.6f), "DuendeCabeza", new Color(0.35f, 0.72f, 0.25f));
        AddPart(duende, PrimitiveType.Sphere, new Vector3(-0.14f, 0.7f, 0.26f), new Vector3(0.13f, 0.13f, 0.1f), "OjoRojo", Color.red, true, 2.2f);
        AddPart(duende, PrimitiveType.Sphere, new Vector3(0.14f, 0.7f, 0.26f), new Vector3(0.13f, 0.13f, 0.1f), "OjoRojo", Color.red, true, 2.2f);
        AddPart(duende, PrimitiveType.Cylinder, new Vector3(0, 1.08f, 0), new Vector3(0.45f, 0.28f, 0.45f), "MoradoOscuro", new Color(0.45f, 0.1f, 0.45f));
        SaveAsModelPrefab(duende, "Enemigo_Duende");

        // Enemigo Golem
        GameObject golem = new GameObject("Enemigo_Golem");
        AddPart(golem, PrimitiveType.Cube, new Vector3(0, 0.1f, 0), new Vector3(1.25f, 1.35f, 1.05f), "CarbonOscuro", new Color(0.18f, 0.16f, 0.2f));
        AddPart(golem, PrimitiveType.Cube, new Vector3(0, 0.95f, 0.1f), new Vector3(0.8f, 0.65f, 0.75f), "CarbonOscuro", new Color(0.15f, 0.14f, 0.18f));
        AddPart(golem, PrimitiveType.Cube, new Vector3(-0.18f, 1.0f, 0.48f), new Vector3(0.18f, 0.12f, 0.1f), "FuegoCanon", new Color(1f, 0.45f, 0f), true, 2.5f);
        AddPart(golem, PrimitiveType.Cube, new Vector3(0.18f, 1.0f, 0.48f), new Vector3(0.18f, 0.12f, 0.1f), "FuegoCanon", new Color(1f, 0.45f, 0f), true, 2.5f);
        AddPart(golem, PrimitiveType.Cube, new Vector3(-0.82f, 0.15f, 0.25f), new Vector3(0.42f, 0.9f, 0.45f), "CarbonOscuro", new Color(0.24f, 0.2f, 0.22f));
        AddPart(golem, PrimitiveType.Cube, new Vector3(0.82f, 0.15f, 0.25f), new Vector3(0.42f, 0.9f, 0.45f), "CarbonOscuro", new Color(0.24f, 0.2f, 0.22f));
        SaveAsModelPrefab(golem, "Enemigo_Golem");

        // Enemigo Cascanueces
        GameObject casca = new GameObject("Enemigo_Cascanueces");
        AddPart(casca, PrimitiveType.Cube, new Vector3(0, 0.05f, 0), new Vector3(0.8f, 1.25f, 0.65f), "RojoSanta", new Color(0.75f, 0.1f, 0.15f));
        AddPart(casca, PrimitiveType.Cube, new Vector3(0, 0.2f, 0.34f), new Vector3(0.55f, 0.12f, 0.06f), "DoradoBrillante", Color.yellow);
        AddPart(casca, PrimitiveType.Sphere, new Vector3(0, 0.95f, 0), new Vector3(0.65f, 0.65f, 0.65f), "Piel", new Color(0.95f, 0.8f, 0.68f));
        AddPart(casca, PrimitiveType.Cylinder, new Vector3(0, 1.55f, 0), new Vector3(0.55f, 0.42f, 0.55f), "Negro", Color.black);
        AddPart(casca, PrimitiveType.Sphere, new Vector3(-0.14f, 1.0f, 0.3f), new Vector3(0.12f, 0.12f, 0.1f), "DoradoBrillante", Color.yellow, true, 2f);
        AddPart(casca, PrimitiveType.Sphere, new Vector3(0.14f, 1.0f, 0.3f), new Vector3(0.12f, 0.12f, 0.1f), "DoradoBrillante", Color.yellow, true, 2f);
        SaveAsModelPrefab(casca, "Enemigo_Cascanueces");

        // Enemigo Muñeco Explosivo
        GameObject mExp = new GameObject("Enemigo_Muneco");
        AddPart(mExp, PrimitiveType.Sphere, new Vector3(0, -0.2f, 0), new Vector3(1.15f, 1.05f, 1.15f), "VioletaMuneco", new Color(0.65f, 0.55f, 0.9f));
        AddPart(mExp, PrimitiveType.Sphere, new Vector3(0, 0.68f, 0), new Vector3(0.8f, 0.78f, 0.8f), "VioletaMuneco", new Color(0.72f, 0.62f, 0.96f));
        AddPart(mExp, PrimitiveType.Sphere, new Vector3(-0.16f, 0.78f, 0.36f), new Vector3(0.16f, 0.16f, 0.12f), "EnergiaMagenta", Color.magenta, true, 2.5f);
        AddPart(mExp, PrimitiveType.Sphere, new Vector3(0.16f, 0.78f, 0.36f), new Vector3(0.16f, 0.16f, 0.12f), "EnergiaMagenta", Color.magenta, true, 2.5f);
        SaveAsModelPrefab(mExp, "Enemigo_Muneco");

        // Jefe 0: Grinch Mecánico
        GameObject j0 = new GameObject("Jefe_0");
        AddPart(j0, PrimitiveType.Cube, new Vector3(0, 0.8f, 0), new Vector3(2.4f, 2.6f, 1.8f), "DuendeCabeza", new Color(0.18f, 0.58f, 0.12f));
        AddPart(j0, PrimitiveType.Cube, new Vector3(0, 0.9f, 0.95f), new Vector3(1.6f, 1.4f, 0.25f), "MetalGris", new Color(0.3f, 0.32f, 0.36f));
        AddPart(j0, PrimitiveType.Sphere, new Vector3(0, 2.55f, 0), new Vector3(1.55f, 1.45f, 1.5f), "DuendeCabeza", new Color(0.22f, 0.72f, 0.15f));
        AddPart(j0, PrimitiveType.Cube, new Vector3(0, 2.7f, 0.72f), new Vector3(1.1f, 0.28f, 0.22f), "OjoRojo", Color.red, true, 3f);
        AddPart(j0, PrimitiveType.Cylinder, new Vector3(-1.55f, 2.1f, 0.4f), new Vector3(0.6f, 1.1f, 0.6f), "MetalGris", new Color(0.25f, 0.25f, 0.3f));
        AddPart(j0, PrimitiveType.Cylinder, new Vector3(1.55f, 2.1f, 0.4f), new Vector3(0.6f, 1.1f, 0.6f), "MetalGris", new Color(0.25f, 0.25f, 0.3f));
        SaveAsModelPrefab(j0, "Jefe_0");

        // Jefe 1: Rey Cascanueces
        GameObject j1 = new GameObject("Jefe_1");
        AddPart(j1, PrimitiveType.Cube, new Vector3(0, 1.0f, 0), new Vector3(2.2f, 3.0f, 1.6f), "RojoSanta", new Color(0.68f, 0.05f, 0.1f));
        AddPart(j1, PrimitiveType.Cube, new Vector3(0, 1.2f, -0.95f), new Vector3(2.4f, 2.7f, 0.2f), "MoradoOscuro", new Color(0.35f, 0.04f, 0.25f));
        AddPart(j1, PrimitiveType.Sphere, new Vector3(0, 2.9f, 0), new Vector3(1.5f, 1.5f, 1.5f), "Piel", new Color(0.95f, 0.82f, 0.7f));
        AddPart(j1, PrimitiveType.Cylinder, new Vector3(0, 3.85f, 0), new Vector3(1.45f, 0.55f, 1.45f), "DoradoBrillante", new Color(1f, 0.82f, 0.1f), true, 1.4f);
        AddPart(j1, PrimitiveType.Sphere, new Vector3(-0.35f, 3.0f, 0.7f), new Vector3(0.28f, 0.28f, 0.2f), "DoradoBrillante", Color.yellow, true, 3f);
        AddPart(j1, PrimitiveType.Sphere, new Vector3(0.35f, 3.0f, 0.7f), new Vector3(0.28f, 0.28f, 0.2f), "DoradoBrillante", Color.yellow, true, 3f);
        SaveAsModelPrefab(j1, "Jefe_1");

        // Jefe 2: Yeti de Hielo
        GameObject j2 = new GameObject("Jefe_2");
        AddPart(j2, PrimitiveType.Sphere, new Vector3(0, 0.7f, 0), new Vector3(2.8f, 2.6f, 2.4f), "HieloClaro", new Color(0.82f, 0.93f, 1f));
        AddPart(j2, PrimitiveType.Sphere, new Vector3(0, 2.55f, 0.2f), new Vector3(1.75f, 1.65f, 1.65f), "BlancoNieve", new Color(0.9f, 0.96f, 1f));
        AddPart(j2, PrimitiveType.Cube, new Vector3(-0.85f, 3.3f, 0.1f), new Vector3(0.35f, 0.9f, 0.35f), "EnergiaCyan", new Color(0.2f, 0.75f, 1f), true, 1.6f);
        AddPart(j2, PrimitiveType.Cube, new Vector3(0.85f, 3.3f, 0.1f), new Vector3(0.35f, 0.9f, 0.35f), "EnergiaCyan", new Color(0.2f, 0.75f, 1f), true, 1.6f);
        AddPart(j2, PrimitiveType.Sphere, new Vector3(-0.36f, 2.7f, 0.95f), new Vector3(0.3f, 0.3f, 0.2f), "EnergiaCyan", Color.cyan, true, 3f);
        AddPart(j2, PrimitiveType.Sphere, new Vector3(0.36f, 2.7f, 0.95f), new Vector3(0.3f, 0.3f, 0.2f), "EnergiaCyan", Color.cyan, true, 3f);
        AddPart(j2, PrimitiveType.Sphere, new Vector3(-1.65f, 1.1f, 0.4f), new Vector3(1.1f, 1.5f, 1.1f), "HieloClaro", new Color(0.75f, 0.9f, 1f));
        AddPart(j2, PrimitiveType.Sphere, new Vector3(1.65f, 1.1f, 0.4f), new Vector3(1.1f, 1.5f, 1.1f), "HieloClaro", new Color(0.75f, 0.9f, 1f));
        SaveAsModelPrefab(j2, "Jefe_2");
    }

    static void CreateEnvironmentPrefabs()
    {
        // Árbol de Navidad
        GameObject tree = new GameObject("ArbolNavidad");
        AddPart(tree, PrimitiveType.Cylinder, new Vector3(0, 0.85f, 0), new Vector3(0.95f, 0.9f, 0.95f), "Madera", new Color(0.34f, 0.18f, 0.09f));
        AddPart(tree, PrimitiveType.Sphere, new Vector3(0, 1.55f, 0), new Vector3(3.05f, 1.6f, 3.05f), "PinoOscuro", new Color(0.04f, 0.32f, 0.12f));
        AddPart(tree, PrimitiveType.Sphere, new Vector3(0, 2.65f, 0), new Vector3(2.3f, 1.45f, 2.3f), "PinoMedio", new Color(0.05f, 0.40f, 0.14f));
        AddPart(tree, PrimitiveType.Sphere, new Vector3(0, 3.65f, 0), new Vector3(1.45f, 1.25f, 1.45f), "PinoClaro", new Color(0.07f, 0.48f, 0.16f));
        AddPart(tree, PrimitiveType.Sphere, new Vector3(0, 4.15f, 0), new Vector3(0.78f, 0.4f, 0.78f), "BlancoNieve", Color.white);
        AddPart(tree, PrimitiveType.Sphere, new Vector3(0, 4.52f, 0), new Vector3(0.32f, 0.32f, 0.32f), "DoradoBrillante", Color.yellow, true, 1.8f);
        AddPart(tree, PrimitiveType.Sphere, new Vector3(1.15f, 1.75f, 0.4f), new Vector3(0.26f, 0.26f, 0.26f), "OjoRojo", Color.red, true, 1.2f);
        AddPart(tree, PrimitiveType.Sphere, new Vector3(-0.95f, 2.65f, 0.6f), new Vector3(0.24f, 0.24f, 0.24f), "EnergiaCyan", Color.cyan, true, 1.2f);
        SaveAsModelPrefab(tree, "ArbolNavidad");

        // Regalo
        GameObject gift = new GameObject("Regalo");
        AddPart(gift, PrimitiveType.Cube, Vector3.zero, Vector3.one, "RojoSanta", new Color(0.85f, 0.12f, 0.15f));
        AddPart(gift, PrimitiveType.Cube, Vector3.zero, new Vector3(1.05f, 1.05f, 0.2f), "DoradoBrillante", Color.yellow);
        AddPart(gift, PrimitiveType.Cube, Vector3.zero, new Vector3(0.2f, 1.05f, 1.05f), "DoradoBrillante", Color.yellow);
        SaveAsModelPrefab(gift, "Regalo");

        // Portal Mágico
        GameObject portal = new GameObject("Portal");
        AddPart(portal, PrimitiveType.Cylinder, Vector3.zero, new Vector3(3.4f, 0.18f, 3.4f), "EnergiaCyan", new Color(0.1f, 0.75f, 1f), true, 2.5f);
        AddPart(portal, PrimitiveType.Cylinder, new Vector3(0, 0.15f, 0), new Vector3(2.2f, 0.2f, 2.2f), "BlancoBrillante", Color.white, true, 2.8f);
        AddBeam(portal, "HazPortal", new Color(0.2f, 0.85f, 1f, 0.28f), 1.6f, 4.5f);
        Light pl = portal.AddComponent<Light>();
        pl.type = LightType.Point; pl.color = Color.cyan; pl.range = 14f; pl.intensity = 4.5f;
        SaveAsModelPrefab(portal, "Portal");

        // Cura Grande
        GameObject cura = new GameObject("Cura");
        AddPart(cura, PrimitiveType.Cube, Vector3.zero, new Vector3(1.1f, 0.35f, 0.35f), "VerdeCuracion", new Color(0.15f, 1f, 0.35f), true, 2.5f);
        AddPart(cura, PrimitiveType.Cube, Vector3.zero, new Vector3(0.35f, 1.1f, 0.35f), "VerdeCuracion", new Color(0.15f, 1f, 0.35f), true, 2.5f);
        AddBeam(cura, "HazCura", new Color(0.2f, 1f, 0.35f, 0.24f), 0.9f, 3.8f);
        Light hl = cura.AddComponent<Light>();
        hl.type = LightType.Point; hl.color = Color.green; hl.range = 10f; hl.intensity = 3.5f;
        SaveAsModelPrefab(cura, "Cura");

        // Suelo Nevado (cubre menú y los 5 niveles)
        GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
        suelo.name = "Suelo";
        suelo.transform.localScale = new Vector3(7f, 1f, 7f);
        suelo.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SueloNieve", new Color(0.80f, 0.88f, 0.96f), false, 0f);
        SaveAsModelPrefab(suelo, "Suelo");

        // Pared Perimetral con borde nevado
        GameObject pared = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pared.name = "Pared";
        pared.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ParedMadera", new Color(0.28f, 0.18f, 0.14f), false, 0f);
        AddPart(pared, PrimitiveType.Cube, new Vector3(0, 0.54f, 0), new Vector3(1.01f, 0.12f, 1.02f), "BlancoNieve", Color.white);
        SaveAsModelPrefab(pared, "Pared");
    }

    // =========================================================================
    // ORGANIZACIÓN DE HIERARCHY Y ESCENA 3D VISIBLE
    // =========================================================================
    static void SetupSceneHierarchy()
    {
        // Asegurar GameManager con el script principal
        ChristmasKnightGame gm = Object.FindFirstObjectByType<ChristmasKnightGame>();
        if (gm == null)
        {
            GameObject gmObj = new GameObject("GameManager_ChristmasKnight");
            gmObj.AddComponent<ChristmasKnightGame>();
        }
        else
        {
            gm.gameObject.name = "GameManager_ChristmasKnight";
        }

        // Configurar Cámara y Luz para vista previa elegante
        if (Camera.main != null)
        {
            Camera.main.transform.position = new Vector3(0, 3.8f, -9.2f);
            Camera.main.transform.LookAt(new Vector3(0, 1.35f, 0));
            Camera.main.backgroundColor = new Color(0.03f, 0.05f, 0.11f);
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
        }

        Light sun = Object.FindFirstObjectByType<Light>();
        if (sun != null && sun.type == LightType.Directional)
        {
            sun.color = new Color(0.75f, 0.85f, 1f);
            sun.intensity = 1.05f;
            sun.transform.rotation = Quaternion.Euler(35f, -35f, 0f);
        }

        // Reconstruir Escenario_VistaPrevia (etiquetado EditorOnly)
        GameObject oldPrev = GameObject.Find("Escenario_VistaPrevia");
        if (oldPrev != null) Object.DestroyImmediate(oldPrev);

        GameObject prevRoot = new GameObject("Escenario_VistaPrevia");
        prevRoot.tag = "EditorOnly";

        InstantiateModel("Suelo", Vector3.zero, Quaternion.identity, Vector3.one, prevRoot.transform, "Suelo_Nevado");

        // Árboles del fondo
        Vector3[] treePos = {
            new Vector3(-9, 0, 6), new Vector3(-5.5f, 0, 8), new Vector3(0, 0, 9),
            new Vector3(5.5f, 0, 8), new Vector3(9, 0, 6)
        };
        for (int i = 0; i < treePos.Length; i++)
            InstantiateModel("ArbolNavidad", treePos[i], Quaternion.Euler(0, i * 47f, 0), Vector3.one * 1.15f, prevRoot.transform, "Arbol_" + (i + 1));

        // Regalos decorativos
        InstantiateModel("Regalo", new Vector3(-7f, 0.5f, 2.5f), Quaternion.identity, Vector3.one, prevRoot.transform, "Regalo_1");
        InstantiateModel("Regalo", new Vector3(7f, 0.5f, 2.5f), Quaternion.Euler(0, 25, 0), Vector3.one, prevRoot.transform, "Regalo_2");

        // Los 3 Héroes sobre sus pedestales
        string[] heroPrefabs = { "Heroe_Santa", "Heroe_Elfo", "Heroe_Muneco" };
        float[] xs = { -4.2f, 0f, 4.2f };
        string[] pedMats = { "RojoSanta", "VerdeElfo", "AzulBufanda" };
        Color[] pedCols = { new Color(0.65f, 0.12f, 0.12f), new Color(0.12f, 0.55f, 0.2f), new Color(0.2f, 0.55f, 0.85f) };

        for (int i = 0; i < 3; i++)
        {
            GameObject ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.name = "Pedestal_" + (i + 1);
            ped.transform.parent = prevRoot.transform;
            ped.transform.position = new Vector3(xs[i], 0.25f, 0);
            ped.transform.localScale = new Vector3(2.5f, 0.25f, 2.5f);
            ped.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial(pedMats[i], pedCols[i], false, 0f);

            InstantiateModel(heroPrefabs[i], new Vector3(xs[i], 1.25f, 0), Quaternion.Euler(0, 180, 0), Vector3.one * 1.35f, prevRoot.transform, "Vista_" + heroPrefabs[i]);
        }

        // Luz focal cálida de menú
        GameObject spot = new GameObject("Luz_Escenario_Menu");
        spot.transform.parent = prevRoot.transform;
        spot.transform.position = new Vector3(0, 4.8f, -2.5f);
        Light l = spot.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.92f, 0.7f); l.range = 18f; l.intensity = 4.5f;
    }

    // =========================================================================
    // UTILIDADES DE ASSETS Y MATERIALES
    // =========================================================================
    static void EnsureFolder(string parent, string newFolder)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + newFolder))
            AssetDatabase.CreateFolder(parent, newFolder);
    }

    static GameObject AddPart(GameObject parent, PrimitiveType type, Vector3 pos, Vector3 scale, string matName, Color col, bool emissive = false, float intensity = 1.5f)
    {
        GameObject p = GameObject.CreatePrimitive(type);
        p.transform.parent = parent.transform;
        p.transform.localPosition = pos;
        p.transform.localScale = scale;
        Collider c = p.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
        p.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial(matName, col, emissive, intensity);
        return p;
    }

    static void AddBeam(GameObject parent, string matName, Color col, float width, float height)
    {
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "HazDeLuz";
        beam.transform.parent = parent.transform;
        beam.transform.localPosition = new Vector3(0, height * 0.9f, 0);
        beam.transform.localScale = new Vector3(width, height, width);
        Object.DestroyImmediate(beam.GetComponent<Collider>());

        string path = "Assets/Materiales/" + matName + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Sprites/Default"));
            m.color = col;
            AssetDatabase.CreateAsset(m, path);
        }
        beam.GetComponent<Renderer>().sharedMaterial = m;
    }

    static Material GetOrCreateMaterial(string name, Color col, bool emissive, float emissionIntensity)
    {
        if (matCache.TryGetValue(name, out Material cached) && cached != null) return cached;

        string path = "Assets/Materiales/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", col * emissionIntensity);
            }
            AssetDatabase.CreateAsset(mat, path);
        }
        matCache[name] = mat;
        return mat;
    }

    static void SaveAsModelPrefab(GameObject obj, string prefabName)
    {
        string path = "Assets/Resources/Modelos/" + prefabName + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(obj, path);
        Object.DestroyImmediate(obj);
    }

    static void InstantiateModel(string modelName, Vector3 pos, Quaternion rot, Vector3 scale, Transform parent, string customName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Modelos/" + modelName + ".prefab");
        if (prefab == null) return;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        inst.name = customName;
        inst.transform.position = pos;
        inst.transform.rotation = rot;
        inst.transform.localScale = scale;
    }
}
#endif