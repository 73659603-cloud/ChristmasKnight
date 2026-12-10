using UnityEngine;
using System.Collections.Generic;

public class ChristmasKnightGame : MonoBehaviour
{
    public static ChristmasKnightGame Instance;

    enum GameState { Menu, Playing, Victory, GameOver }
    enum EnemyType { Duende, Golem, Cascanueces, MunecoExplosivo, Jefe }
    GameState currentState = GameState.Menu;

    bool isPaused = false;
    bool showConfig = false;
    float masterVolume = 0.85f;

    // --- PERSONAJES, JEFES Y ARMAS ---
    int selectedHero = 0;
    string[] heroNames = { "Santa", "Elfo", "Muñeco" };
    string[] bossNames = { "RANA MECÁNICA", "REY SOMBRÍO", "BIG CHUNGUS" };

    int currentWeapon = 0;
    bool[] weaponUnlocked = new bool[3];
    Texture2D[] weaponIcons = new Texture2D[3];

    // --- SISTEMA DE BALAS, RECARGA MANUAL (R) Y ENERGÍA (ESTILO SOUL KNIGHT) ---
    int[] weaponMagMax = { 18, 8, 12 };
    int[] weaponMag = { 18, 8, 12 };
    int[] weaponEnergyCost = { 0, 3, 5 };
    float[] weaponReloadTime = { 1.0f, 1.35f, 1.45f };

    bool isReloading = false;
    float reloadStartTime;
    float reloadEndTime;
    float noEnergyFlashTimer;
    float nextNoEnergySfxTime;
    float emptyMagFlashTimer;
    float nextEmptyMagSfxTime;

    float playerEnergy, playerMaxEnergy = 200f;

    // --- NIVELES Y 3 OLEADAS ---
    int currentLevel = 1;
    const int MAX_LEVELS = 5;
    int currentWave = 1;
    const int MAX_WAVES = 3;
    float nextWaveSpawnTime = -1f;
    float arenaSize = 30f;

    // --- CONTENEDORES E ILUMINACIÓN ---
    GameObject menuContainer;
    GameObject levelContainer;
    GameObject[] menuHeroes = new GameObject[3];
    GameObject menuSpotlightObj;
    GameObject menuSelectRing;
    Light sunLight;

    // --- MATERIALES Y TEXTURAS PROCEDURALES ---
    Material sharedSpriteMat;
    Material softGlowMat;
    Texture2D softGlowTex;
    MaterialPropertyBlock hitMpb;

    // --- JUGADOR Y ANIMACIÓN ---
    GameObject player;
    Transform playerVisualPivot;
    GameObject playerWeaponPivot;
    GameObject playerWeaponObj;
    GameObject ultiReadyAuraObj;
    SaiyanAuraRig saiyanAura;
    Light playerLight;

    float playerHP, playerMaxHP;
    float playerShield, playerMaxShield;
    float lastDamageTime;
    float playerSpeed;
    float nextFireTime;
    float ultiCharge = 0f;
    float ultiActiveEndTime;
    float invulnEndTime;
    float visionBoostEndTime;

    float playerAnimPhase;
    float playerWeaponRecoil;
    float playerHitFlashTimer;
    float nextSpeedSparkTime;
    Renderer[] playerRenderers;

    // --- CÁMARA Y SHAKE ---
    float shakeTimer;
    float shakeMagnitude;

    // --- OBJETOS DE FIN DE NIVEL ---
    GameObject portal;
    GameObject weaponDropObj;
    int weaponDropIndex = -1;
    GameObject healDropObj;

    // --- ENTIDADES ---
    List<EnemyData> enemies = new List<EnemyData>();
    List<BulletData> bullets = new List<BulletData>();
    List<ObstacleData> obstacles = new List<ObstacleData>();
    List<PickupData> pickups = new List<PickupData>();
    List<EffectData> effects = new List<EffectData>();

    // --- AUDIO BALANCEADO Y UI ---
    AudioSource bgmSource;
    AudioSource sfxSource;
    Dictionary<string, AudioClip> sfxCache = new Dictionary<string, AudioClip>();
    Dictionary<string, float> lastSfxTime = new Dictionary<string, float>();
    float targetBgmVolume = 0.16f;

    Texture2D whiteTex;
    GUIStyle titleStyle, subStyle, hudBold, hudSmall, hudTiny, centerBold, bossStyle, configTitleStyle, configRowStyle;

    class SaiyanAuraRig
    {
        public GameObject root;
        public Transform innerRing;
        public Transform outerRing;
        public Transform orbitGroup;
        public LineRenderer[] bolts;
        public float nextBoltTime;
        public float nextIceHitTime;
        public Color primaryCol;
        public Color secondaryCol;
        public Color boltCol;
    }

    class EnemyData
    {
        public GameObject obj;
        public Transform visualPivot;
        public GameObject iceShell;
        public GameObject phase2Aura;
        public Renderer[] cachedRenderers;
        public EnemyType type;
        public float hp, maxHp, speed, radius, visualHeight;
        public float nextShoot, freezeEndTime, slowEndTime, revealUntil;
        public float animPhase, hitFlashTimer, shootRecoil;
        public float meleeLungeTimer, nextMeleeTime;
        public Vector3 lastPos;
        public bool isBoss, phase2, phase3, visibleInFog;
        public int attackStep;
        public bool isCharging, isTelegraphing;
        public float stateTimer;
        public Vector3 chargeDir;
        public GameObject telegraphRing;
    }

    class BulletData
    {
        public GameObject obj;
        public Transform spinPart;
        public Vector3 dir;
        public Color col;
        public float speed, damage, lifeTime, radius, knockback;
        public bool isPlayerBullet, piercing, slows, ignoreTrees;
        public HashSet<EnemyData> hitEnemies = new HashSet<EnemyData>();
    }

    class ObstacleData
    {
        public Vector3 pos;
        public float radius;
        public bool blocksBullets;
        public bool blocksVision;
    }

    class PickupData
    {
        public GameObject obj;
        public bool isHealth;
        public float amount;
    }

    class EffectData
    {
        public GameObject obj;
        public float life, maxLife, expandSpeed;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.volume = masterVolume;

        whiteTex = new Texture2D(1, 1);
        whiteTex.SetPixel(0, 0, Color.white);
        whiteTex.Apply();

        softGlowTex = CreateSoftGlowTexture(64);
        sharedSpriteMat = new Material(Shader.Find("Sprites/Default"));
        sharedSpriteMat.color = Color.white;

        softGlowMat = new Material(Shader.Find("Sprites/Default"));
        softGlowMat.mainTexture = softGlowTex;
        softGlowMat.color = Color.white;

        hitMpb = new MaterialPropertyBlock();

        // Dos canales de audio independientes para mezclar música y efectos con equilibrio óptimo
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.spatialBlend = 0f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        AudioClip bgm = Resources.Load<AudioClip>("Sonidos/MusicaNavidad");
        if (bgm != null)
        {
            bgmSource.clip = bgm;
            targetBgmVolume = 0.16f;
            bgmSource.volume = targetBgmVolume;
            bgmSource.Play();
        }

        SetupLightingAndAtmosphere();
        GenerateWeaponIcons();
        EnterMenu();
    }

    Texture2D CreateSoftGlowTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.Pow(1f - d, 2.3f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    // Genera capturas 3D limpias de Arma_0, Arma_1 y Arma_2 para los íconos del HUD
    void GenerateWeaponIcons()
    {
        bool prevFog = RenderSettings.fog;
        Color prevAmb = RenderSettings.ambientLight;
        RenderTexture prevRT = RenderTexture.active;

        GameObject camObj = new GameObject("TempWeaponIconCam");
        Camera cam = camObj.AddComponent<Camera>();
        cam.enabled = false;
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        Color keyColor = new Color(0.02f, 0.98f, 0.45f, 0f);
        cam.backgroundColor = keyColor;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 40f;

        GameObject lightObj = new GameObject("TempWeaponIconLight");
        Light keyLight = lightObj.AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.intensity = 1.65f;
        keyLight.color = Color.white;
        keyLight.shadows = LightShadows.None;

        try
        {
            RenderSettings.fog = false;
            RenderSettings.ambientLight = new Color(0.62f, 0.65f, 0.72f);

            for (int i = 0; i < 3; i++)
            {
                GameObject wModel = BuildWeaponModel(i);
                Vector3 stagePos = new Vector3(0f, -450f - i * 45f, 0f);
                wModel.transform.position = stagePos;
                wModel.transform.rotation = Quaternion.identity;

                Bounds b = GetCombinedBounds(wModel);
                if (b.size.sqrMagnitude < 0.0001f)
                {
                    wModel.SetActive(false);
                    Destroy(wModel);
                    continue;
                }

                Vector3 viewDir = new Vector3(1.0f, 0.24f, -0.28f).normalized;
                float dist = b.extents.magnitude * 3.5f + 2.0f;
                cam.transform.position = b.center + viewDir * dist;
                cam.transform.LookAt(b.center, Vector3.up);
                keyLight.transform.rotation = cam.transform.rotation * Quaternion.Euler(22f, -28f, 0f);

                Vector3 min = b.min;
                Vector3 max = b.max;
                float maxX = 0.05f, maxY = 0.05f;
                for (int cx = 0; cx < 2; cx++)
                    for (int cy = 0; cy < 2; cy++)
                        for (int cz = 0; cz < 2; cz++)
                        {
                            Vector3 corner = new Vector3(cx == 0 ? min.x : max.x, cy == 0 ? min.y : max.y, cz == 0 ? min.z : max.z);
                            Vector3 local = cam.transform.InverseTransformPoint(corner);
                            maxX = Mathf.Max(maxX, Mathf.Abs(local.x));
                            maxY = Mathf.Max(maxY, Mathf.Abs(local.y));
                        }
                cam.orthographicSize = Mathf.Max(maxX, maxY) * 1.18f;

                RenderTexture rt = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture.active = rt;
                Texture2D iconTex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
                iconTex.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);

                Color[] pixels = iconTex.GetPixels();
                if (pixels.Length > 0 && pixels[0].a > 0.08f)
                {
                    Color bg = pixels[0];
                    for (int p = 0; p < pixels.Length; p++)
                    {
                        float diff = Mathf.Abs(pixels[p].r - bg.r) + Mathf.Abs(pixels[p].g - bg.g) + Mathf.Abs(pixels[p].b - bg.b);
                        if (diff < 0.28f)
                            pixels[p].a = 0f;
                        else if (diff < 0.45f)
                            pixels[p].a *= Mathf.InverseLerp(0.28f, 0.45f, diff);
                    }
                    iconTex.SetPixels(pixels);
                }

                iconTex.Apply();
                weaponIcons[i] = iconTex;

                cam.targetTexture = null;
                RenderTexture.active = prevRT;
                rt.Release();
                Destroy(rt);

                wModel.SetActive(false);
                Destroy(wModel);
            }
        }
        finally
        {
            RenderSettings.fog = prevFog;
            RenderSettings.ambientLight = prevAmb;
            RenderTexture.active = prevRT;
            Destroy(camObj);
            Destroy(lightObj);
        }
    }

    void SetupLightingAndAtmosphere()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.02f, 0.03f, 0.07f);

        if (Camera.main != null)
        {
            Camera.main.backgroundColor = new Color(0.02f, 0.03f, 0.07f);
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.fieldOfView = 50f;
        }

        sunLight = RenderSettings.sun;
        if (sunLight == null)
        {
            GameObject sunObj = GameObject.Find("Directional Light");
            if (sunObj != null) sunLight = sunObj.GetComponent<Light>();
        }
        if (sunLight == null)
        {
            GameObject sunObj = new GameObject("LuzLunaNavidad");
            sunLight = sunObj.AddComponent<Light>();
            sunLight.type = LightType.Directional;
        }
        sunLight.color = new Color(0.62f, 0.76f, 1f);
        sunLight.shadows = LightShadows.Soft;
        sunLight.shadowStrength = 0.92f;
        sunLight.transform.rotation = Quaternion.Euler(24f, -40f, 0f);

        GameObject snowObj = new GameObject("NieveGlobal");
        snowObj.transform.position = new Vector3(0, 22, 0);
        snowObj.transform.rotation = Quaternion.Euler(90, 0, 0);
        ParticleSystem ps = snowObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 6.5f;
        main.startSpeed = 4.2f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        main.maxParticles = 600;
        main.startColor = new Color(1f, 1f, 1f, 0.85f);
        var emission = ps.emission;
        emission.rateOverTime = 75f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(74, 74, 1);

        snowObj.GetComponent<ParticleSystemRenderer>().material = softGlowMat;
    }

    void ApplyMenuLighting()
    {
        RenderSettings.ambientLight = new Color(0.24f, 0.30f, 0.45f);
        RenderSettings.fogStartDistance = 28f;
        RenderSettings.fogEndDistance = 78f;
        if (sunLight != null)
        {
            sunLight.intensity = 1.05f;
            sunLight.transform.rotation = Quaternion.Euler(35f, -35f, 0f);
        }
    }

    void ApplyGameplayLighting(bool visionBoosted)
    {
        float targetAmb = visionBoosted ? 0.38f : 0.06f;
        Color targetAmbientColor = new Color(targetAmb * 0.8f, targetAmb * 0.92f, targetAmb * 1.25f);
        RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, targetAmbientColor, 5f * Time.deltaTime);

        float targetFogStart = visionBoosted ? 36f : 14.5f;
        float targetFogEnd = visionBoosted ? 84f : 29.5f;
        RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, targetFogStart, 5f * Time.deltaTime);
        RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, targetFogEnd, 5f * Time.deltaTime);

        if (sunLight != null)
        {
            float targetSun = visionBoosted ? 1.15f : 0.28f;
            sunLight.intensity = Mathf.Lerp(sunLight.intensity, targetSun, 5f * Time.deltaTime);
            sunLight.transform.rotation = Quaternion.Euler(22f, -40f, 0f);
        }
    }

    // =========================================================================
    // MENÚ 3D INTERACTIVO ALINEADO Y ELEGANTE
    // =========================================================================
    void EnterMenu()
    {
        Time.timeScale = 1f;
        isPaused = false;
        showConfig = false;
        targetBgmVolume = 0.17f;

        if (levelContainer != null) Destroy(levelContainer);
        if (menuContainer != null) Destroy(menuContainer);
        enemies.Clear();
        bullets.Clear();
        obstacles.Clear();
        pickups.Clear();
        effects.Clear();
        portal = null;
        weaponDropObj = null;
        healDropObj = null;

        currentState = GameState.Menu;
        ApplyMenuLighting();
        menuContainer = new GameObject("Menu3D_Escenario");

        GameObject stageFloor = LoadOrPrimitive("Modelos/Suelo", PrimitiveType.Plane, new Vector3(4, 1, 4), new Color(0.82f, 0.90f, 0.98f));
        stageFloor.transform.parent = menuContainer.transform;
        stageFloor.transform.position = Vector3.zero;

        Vector3[] bgTrees = {
            new Vector3(-9, 0, 6), new Vector3(-5.5f, 0, 8), new Vector3(0, 0, 9),
            new Vector3(5.5f, 0, 8), new Vector3(9, 0, 6), new Vector3(-11, 0, 1), new Vector3(11, 0, 1)
        };
        foreach (var tp in bgTrees) CreateChristmasTreeVisual(tp, menuContainer.transform, 1.0f);

        CreateGiftBox(new Vector3(-7f, 0.5f, 2.5f), Color.red, Color.yellow, menuContainer.transform);
        CreateGiftBox(new Vector3(7f, 0.5f, 2.5f), new Color(0.1f, 0.5f, 0.9f), Color.white, menuContainer.transform);
        CreateGiftBox(new Vector3(-2.1f, 0.4f, 3.2f), new Color(0.15f, 0.7f, 0.25f), Color.red, menuContainer.transform);
        CreateGiftBox(new Vector3(2.1f, 0.4f, 3.2f), new Color(0.75f, 0.15f, 0.8f), Color.yellow, menuContainer.transform);

        float[] xPositions = { -4.2f, 0f, 4.2f };
        Color[] pedColors = { new Color(0.65f, 0.12f, 0.12f), new Color(0.12f, 0.55f, 0.2f), new Color(0.2f, 0.55f, 0.85f) };

        for (int i = 0; i < 3; i++)
        {
            GameObject ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.transform.parent = menuContainer.transform;
            ped.transform.position = new Vector3(xPositions[i], 0.25f, 0f);
            ped.transform.localScale = new Vector3(2.65f, 0.25f, 2.65f);
            SetColor(ped, pedColors[i]);

            GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trim.transform.parent = ped.transform;
            trim.transform.localPosition = new Vector3(0, 0.92f, 0);
            trim.transform.localScale = new Vector3(1.05f, 0.22f, 1.05f);
            SetColor(trim, new Color(1f, 0.82f, 0.2f), true, 0.65f);

            GameObject hero = new GameObject("MenuHero_" + i);
            Transform pivot = CreateNormalizedChild(hero.transform, BuildHeroModel(i), 2.15f);
            hero.transform.parent = menuContainer.transform;
            hero.transform.position = new Vector3(xPositions[i], 0.52f, 0f);
            hero.transform.rotation = Quaternion.Euler(0, 180, 0);
            hero.transform.localScale = Vector3.one * 1.15f;

            BoxCollider col = hero.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.05f, 0);
            col.size = new Vector3(1.6f, 2.3f, 1.6f);

            GameObject previewWeapon = BuildWeaponModel(0);
            previewWeapon.transform.parent = pivot;
            previewWeapon.transform.localPosition = new Vector3(0.40f, 0.96f, 0.42f);
            previewWeapon.transform.localRotation = Quaternion.Euler(0, -12f, 0);
            CleanImportedComponents(previewWeapon);
            AttachWeaponHands(previewWeapon.transform, i);

            menuHeroes[i] = hero;
        }

        menuSpotlightObj = new GameObject("MenuSpotlight");
        menuSpotlightObj.transform.parent = menuContainer.transform;
        Light spot = menuSpotlightObj.AddComponent<Light>();
        spot.type = LightType.Point;
        spot.color = new Color(1f, 0.92f, 0.65f);
        spot.range = 14f;
        spot.intensity = 4.8f;

        menuSelectRing = new GameObject("MenuSelectRing");
        menuSelectRing.transform.parent = menuContainer.transform;
        CreateHollowRing(menuSelectRing.transform, 1.48f, 0.08f, new Color(1f, 0.88f, 0.25f, 0.95f), 0.04f);
        CreateHollowRing(menuSelectRing.transform, 1.72f, 0.04f, new Color(1f, 0.95f, 0.65f, 0.65f), 0.06f);

        GameObject sparkObj = new GameObject("MenuGoldSparks");
        sparkObj.transform.parent = menuSelectRing.transform;
        sparkObj.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        sparkObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem mps = sparkObj.AddComponent<ParticleSystem>();
        var mm = mps.main;
        mm.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
        mm.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
        mm.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        mm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.2f), Color.white);
        var mem = mps.emission;
        mem.rateOverTime = 26f;
        var msh = mps.shape;
        msh.shapeType = ParticleSystemShapeType.Donut;
        msh.radius = 1.45f;
        msh.donutRadius = 0.12f;
        var mcol = mps.colorOverLifetime;
        mcol.enabled = true;
        Gradient mg = new Gradient();
        mg.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.84f, 0.2f), 0.5f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.2f), new GradientAlphaKey(0f, 1f) }
        );
        mcol.color = new ParticleSystem.MinMaxGradient(mg);
        sparkObj.GetComponent<ParticleSystemRenderer>().material = softGlowMat;

        if (Camera.main != null)
        {
            Camera.main.transform.position = new Vector3(0, 3.8f, -9.2f);
            Camera.main.transform.LookAt(new Vector3(0, 1.45f, 0));
        }
    }

    void UpdateMenu()
    {
        if (showConfig)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) showConfig = false;
            return;
        }

        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            selectedHero = (selectedHero + 2) % 3;
        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            selectedHero = (selectedHero + 1) % 3;
        if (Input.GetKeyDown(KeyCode.Return))
            StartGame(selectedHero);

        if (Input.GetMouseButtonDown(0) && Camera.main != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 50f))
            {
                if (hit.collider.name.StartsWith("MenuHero_"))
                {
                    selectedHero = int.Parse(hit.collider.name.Replace("MenuHero_", ""));
                    PlaySound("CambioArma");
                }
            }
        }

        float[] xPositions = { -4.2f, 0f, 4.2f };
        for (int i = 0; i < 3; i++)
        {
            if (menuHeroes[i] == null) continue;
            bool isSel = (i == selectedHero);

            Vector3 targetPos = new Vector3(xPositions[i], 0.52f, 0f);
            menuHeroes[i].transform.position = Vector3.Lerp(menuHeroes[i].transform.position, targetPos, 10f * Time.deltaTime);

            float targetScale = isSel ? 1.32f : 1.06f;
            float breath = 1f + Mathf.Sin(Time.time * (isSel ? 3.5f : 2.0f) + i) * (isSel ? 0.035f : 0.015f);
            Vector3 desiredScale = new Vector3(targetScale, targetScale * breath, targetScale);
            menuHeroes[i].transform.localScale = Vector3.Lerp(menuHeroes[i].transform.localScale, desiredScale, 7f * Time.deltaTime);

            if (isSel)
                menuHeroes[i].transform.Rotate(0, 36f * Time.deltaTime, 0);
            else
                menuHeroes[i].transform.rotation = Quaternion.Lerp(menuHeroes[i].transform.rotation, Quaternion.Euler(0, 180, 0), 4f * Time.deltaTime);
        }

        if (menuSpotlightObj != null && menuHeroes[selectedHero] != null)
        {
            Vector3 hp = menuHeroes[selectedHero].transform.position;
            menuSpotlightObj.transform.position = Vector3.Lerp(menuSpotlightObj.transform.position, new Vector3(hp.x, 4.8f, hp.z - 1.5f), 8f * Time.deltaTime);
            menuSelectRing.transform.position = Vector3.Lerp(menuSelectRing.transform.position, new Vector3(hp.x, 0.52f, 0f), 12f * Time.deltaTime);
            float pulse = 1.0f + Mathf.Sin(Time.time * 4.5f) * 0.05f;
            menuSelectRing.transform.localScale = new Vector3(pulse, 1f, pulse);
        }
    }

    // =========================================================================
    // INICIO DE PARTIDA Y CONSTRUCCIÓN DE NIVELES
    // =========================================================================
    void StartGame(int heroIndex)
    {
        Time.timeScale = 1f;
        isPaused = false;
        showConfig = false;
        targetBgmVolume = 0.13f;
        if (menuContainer != null) Destroy(menuContainer);

        selectedHero = heroIndex;
        currentLevel = 1;

        weaponUnlocked[0] = true;
        weaponUnlocked[1] = false;
        weaponUnlocked[2] = false;
        currentWeapon = 0;

        for (int i = 0; i < 3; i++) weaponMag[i] = weaponMagMax[i];
        isReloading = false;
        noEnergyFlashTimer = 0f;
        emptyMagFlashTimer = 0f;

        if (selectedHero == 0) { playerMaxHP = 125; playerMaxShield = 75; playerSpeed = 8.6f; }
        else if (selectedHero == 1) { playerMaxHP = 100; playerMaxShield = 65; playerSpeed = 10.9f; }
        else { playerMaxHP = 170; playerMaxShield = 105; playerSpeed = 7.6f; }

        playerHP = playerMaxHP;
        playerShield = playerMaxShield;
        playerEnergy = playerMaxEnergy;
        ultiCharge = 0f;
        ultiActiveEndTime = 0f;
        invulnEndTime = 0f;
        visionBoostEndTime = 0f;

        currentState = GameState.Playing;
        BuildLevel(currentLevel);
    }

    void BuildLevel(int level)
    {
        if (levelContainer != null) Destroy(levelContainer);
        enemies.Clear();
        bullets.Clear();
        obstacles.Clear();
        pickups.Clear();
        effects.Clear();
        portal = null;
        weaponDropObj = null;
        weaponDropIndex = -1;
        healDropObj = null;
        currentWave = 1;
        nextWaveSpawnTime = -1f;
        isReloading = false;
        emptyMagFlashTimer = 0f;
        for (int i = 0; i < 3; i++) weaponMag[i] = weaponMagMax[i];

        arenaSize = (level == MAX_LEVELS) ? 33f : (27f + level * 2f);
        levelContainer = new GameObject("Nivel_" + level);

        // 1. Suelo Nevado
        GameObject floor = LoadOrPrimitive("Modelos/Suelo", PrimitiveType.Plane, new Vector3(arenaSize / 5f, 1, arenaSize / 5f), new Color(0.78f, 0.85f, 0.92f));
        floor.transform.parent = levelContainer.transform;
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(Mathf.Max(floor.transform.localScale.x, arenaSize / 4.8f), 1f, Mathf.Max(floor.transform.localScale.z, arenaSize / 4.8f));

        Renderer floorRend = floor.GetComponentInChildren<Renderer>();
        for (int i = 0; i < 14; i++)
        {
            GameObject patch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            patch.transform.parent = levelContainer.transform;
            patch.transform.position = new Vector3(Random.Range(-arenaSize + 4, arenaSize - 4), 0.01f, Random.Range(-arenaSize + 4, arenaSize - 4));
            patch.transform.localScale = new Vector3(Random.Range(3f, 7.5f), 0.01f, Random.Range(3f, 7.5f));
            Destroy(patch.GetComponent<Collider>());
            if (floorRend != null) patch.GetComponent<Renderer>().sharedMaterial = floorRend.sharedMaterial;
            SetColor(patch, new Color(0.65f, 0.76f, 0.88f));
        }

        // 2. Paredes perimetrales sin huecos ni estiramientos
        Color wallCol = new Color(0.28f, 0.18f, 0.14f);
        CreateTiledWall(new Vector3(-arenaSize, 0, arenaSize), new Vector3(arenaSize, 0, arenaSize), Vector3.back, wallCol);
        CreateTiledWall(new Vector3(-arenaSize, 0, -arenaSize), new Vector3(arenaSize, 0, -arenaSize), Vector3.forward, wallCol);
        CreateTiledWall(new Vector3(arenaSize, 0, -arenaSize), new Vector3(arenaSize, 0, arenaSize), Vector3.left, wallCol);
        CreateTiledWall(new Vector3(-arenaSize, 0, -arenaSize), new Vector3(-arenaSize, 0, arenaSize), Vector3.right, wallCol);

        // 3. Bosque frondoso equilibrado
        Vector3 spawnPoint = new Vector3(0, 0f, -arenaSize + 6.5f);
        int treeCount = (level == MAX_LEVELS) ? 14 : (22 + level * 2);

        for (int i = 0; i < treeCount; i++)
        {
            for (int attempt = 0; attempt < 18; attempt++)
            {
                Vector3 pos = new Vector3(Random.Range(-arenaSize + 4.2f, arenaSize - 4.2f), 0, Random.Range(-arenaSize + 4.2f, arenaSize - 4.2f));
                if (Vector3.Distance(pos, spawnPoint) < 7.5f) continue;
                if (level == MAX_LEVELS && Vector3.Distance(pos, new Vector3(0, 0, arenaSize * 0.35f)) < 8.5f) continue;
                if (IsNearObstacle(pos, 4.6f)) continue;

                float treeScale = Random.Range(0.76f, 1.02f);
                CreateChristmasTreeVisual(pos, levelContainer.transform, treeScale);
                obstacles.Add(new ObstacleData { pos = pos, radius = 1.25f * treeScale, blocksBullets = true, blocksVision = true });
                break;
            }
        }

        // Regalos grandes como cobertura baja
        Color[] giftCols = { Color.red, new Color(0.1f, 0.58f, 0.2f), new Color(0.15f, 0.45f, 0.9f), new Color(0.68f, 0.15f, 0.72f) };
        for (int i = 0; i < 6; i++)
        {
            Vector3 pos = new Vector3(Random.Range(-arenaSize + 5, arenaSize - 5), 0.75f, Random.Range(-arenaSize + 5, arenaSize - 5));
            if (Vector3.Distance(pos, spawnPoint) < 7f || IsNearObstacle(pos, 3.6f)) continue;
            CreateGiftBox(pos, giftCols[i % giftCols.Length], Color.yellow, levelContainer.transform, 1.25f);
            obstacles.Add(new ObstacleData { pos = new Vector3(pos.x, 0, pos.z), radius = 1.05f, blocksBullets = true, blocksVision = false });
        }

        // 4. Jugador y cámara
        SpawnPlayer(spawnPoint);
        if (Camera.main != null)
        {
            Camera.main.transform.position = player.transform.position + new Vector3(0, 15.0f, -11.8f);
            Camera.main.transform.LookAt(player.transform.position + Vector3.up * 0.8f);
        }

        // 5. Iniciar Oleada 1 de 3
        SpawnWave(1);
    }

    void SpawnWave(int wave)
    {
        currentWave = wave;

        if (currentLevel < MAX_LEVELS)
        {
            int count = 3 + currentLevel + (wave * 2);
            for (int i = 0; i < count; i++)
            {
                Vector3 ePos = GetValidSpawnPos(player.transform.position, 13.5f);
                EnemyType type = PickEnemyTypeForLevelAndWave(currentLevel, wave);
                SpawnEnemy(ePos, type);
                SpawnShockwave(ePos, new Color(0.75f, 0.2f, 0.9f), 6f, 0.35f);
            }
        }
        else
        {
            if (wave == 1)
            {
                for (int i = 0; i < 7; i++)
                    SpawnEnemy(GetValidSpawnPos(player.transform.position, 13f), (i % 2 == 0) ? EnemyType.Cascanueces : EnemyType.Golem);
            }
            else if (wave == 2)
            {
                for (int i = 0; i < 8; i++)
                    SpawnEnemy(GetValidSpawnPos(player.transform.position, 13f), (i % 2 == 0) ? EnemyType.MunecoExplosivo : EnemyType.Cascanueces);
            }
            else
            {
                playerShield = playerMaxShield;
                playerEnergy = Mathf.Min(playerMaxEnergy, playerEnergy + 80f);
                Vector3 bossPos = GetValidSpawnPos(player.transform.position, 16f);
                SpawnEnemy(bossPos, EnemyType.Jefe);
                SpawnEnemy(GetValidSpawnPos(player.transform.position, 14f), EnemyType.Cascanueces);
                SpawnEnemy(GetValidSpawnPos(player.transform.position, 14f), EnemyType.Golem);
                SpawnShockwave(bossPos, Color.red, 24f, 0.65f);
                SpawnBurstParticles(bossPos + Vector3.up * 2f, Color.red, 40, 11f, 0.48f, 0.75f);
                AddCameraShake(0.55f, 0.5f);
                PlaySound("Poder");
            }
        }
    }

    EnemyType PickEnemyTypeForLevelAndWave(int level, int wave)
    {
        float r = Random.value;
        if (level == 1)
        {
            if (wave == 1) return EnemyType.Duende;
            if (wave == 2) return (r < 0.6f) ? EnemyType.Duende : EnemyType.Golem;
            return (r < 0.4f) ? EnemyType.Duende : (r < 0.8f ? EnemyType.Golem : EnemyType.Cascanueces);
        }
        if (level == 2)
        {
            if (wave == 1) return (r < 0.5f) ? EnemyType.Duende : EnemyType.Golem;
            return (r < 0.3f) ? EnemyType.Duende : (r < 0.65f ? EnemyType.Golem : EnemyType.Cascanueces);
        }
        if (level == 3)
        {
            if (r < 0.22f) return EnemyType.Duende;
            if (r < 0.48f) return EnemyType.Golem;
            if (r < 0.78f) return EnemyType.Cascanueces;
            return EnemyType.MunecoExplosivo;
        }
        if (r < 0.15f) return EnemyType.Duende;
        if (r < 0.40f) return EnemyType.Golem;
        if (r < 0.72f) return EnemyType.Cascanueces;
        return EnemyType.MunecoExplosivo;
    }

    Vector3 GetValidSpawnPos(Vector3 avoidPos, float minAvoidDist)
    {
        for (int i = 0; i < 35; i++)
        {
            Vector3 p = new Vector3(Random.Range(-arenaSize + 4.5f, arenaSize - 4.5f), 0f, Random.Range(-arenaSize + 4.5f, arenaSize - 4.5f));
            if (Vector3.Distance(p, avoidPos) < minAvoidDist) continue;
            if (IsNearObstacle(p, 2.6f)) continue;
            return p;
        }
        return new Vector3(0, 0f, arenaSize - 6f);
    }

    bool IsNearObstacle(Vector3 p, float minDist)
    {
        foreach (var o in obstacles)
        {
            if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(o.pos.x, o.pos.z)) < o.radius + minDist)
                return true;
        }
        return false;
    }

    // =========================================================================
    // VISIÓN Y NIEBLA DE GUERRA
    // =========================================================================
    bool HasVisionOf(Vector3 targetPos)
    {
        if (player == null) return true;
        if (Time.time < visionBoostEndTime) return true;

        Vector2 a = new Vector2(player.transform.position.x, player.transform.position.z);
        Vector2 b = new Vector2(targetPos.x, targetPos.z);
        float dist = Vector2.Distance(a, b);
        if (dist > 19.5f) return false;

        Vector2 ab = b - a;
        float abLenSq = ab.sqrMagnitude;
        if (abLenSq < 0.01f) return true;

        foreach (var o in obstacles)
        {
            if (!o.blocksVision) continue;
            Vector2 c = new Vector2(o.pos.x, o.pos.z);
            float t = Mathf.Clamp01(Vector2.Dot(c - a, ab) / abLenSq);
            if (t <= 0.05f || t >= 0.95f) continue;
            Vector2 closest = a + ab * t;
            if (Vector2.Distance(closest, c) < o.radius * 0.9f)
                return false;
        }
        return true;
    }

    void SetRenderersActive(GameObject obj, bool visible)
    {
        if (obj == null) return;
        Renderer[] rends = obj.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
            rends[i].enabled = visible;
        Light[] lights = obj.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++)
            lights[i].enabled = visible;
    }

    // =========================================================================
    // NORMALIZACIÓN DE MODELOS 3D (BIG CHUNGUS, ESCALAS, CURA LIMPIA)
    // =========================================================================
    void CleanImportedComponents(GameObject go)
    {
        if (go == null) return;
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (Light l in go.GetComponentsInChildren<Light>(true)) Destroy(l);
        foreach (Camera cam in go.GetComponentsInChildren<Camera>(true)) Destroy(cam);
        foreach (AudioListener al in go.GetComponentsInChildren<AudioListener>(true)) Destroy(al);
    }

    Transform CreateNormalizedChild(Transform parentRoot, GameObject visualModel, float targetHeight)
    {
        GameObject pivot = new GameObject("VisualPivot");
        pivot.transform.parent = parentRoot;
        pivot.transform.localPosition = Vector3.zero;
        pivot.transform.localRotation = Quaternion.identity;
        pivot.transform.localScale = Vector3.one;

        CleanImportedComponents(visualModel);

        visualModel.transform.parent = null;
        visualModel.transform.position = Vector3.zero;
        visualModel.transform.rotation = Quaternion.identity;

        Renderer[] rends = visualModel.GetComponentsInChildren<Renderer>(false);
        Bounds totalBounds = new Bounds();
        bool hasBounds = false;

        foreach (Renderer r in rends)
        {
            if (!r.gameObject.activeInHierarchy) continue;
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;

            if (!hasBounds) { totalBounds = r.bounds; hasBounds = true; }
            else totalBounds.Encapsulate(r.bounds);
        }

        if (hasBounds && totalBounds.size.y > 0.01f)
        {
            float factor = targetHeight / totalBounds.size.y;
            visualModel.transform.localScale *= factor;
            float offsetY = -totalBounds.min.y * factor;
            visualModel.transform.parent = pivot.transform;
            visualModel.transform.localPosition = new Vector3(0f, offsetY, 0f);
            visualModel.transform.localRotation = Quaternion.identity;
        }
        else
        {
            visualModel.transform.parent = pivot.transform;
            visualModel.transform.localPosition = Vector3.zero;
            visualModel.transform.localRotation = Quaternion.identity;
        }

        return pivot.transform;
    }

    GameObject BuildCleanHeartVisual(Transform parentRoot, float targetHeight)
    {
        GameObject customHeal = Resources.Load<GameObject>("Modelos/Cura");
        if (customHeal != null)
        {
            GameObject inst = Instantiate(customHeal);
            CleanImportedComponents(inst);

            Renderer[] allRends = inst.GetComponentsInChildren<Renderer>(true);
            List<GameObject> greenBeamsToHide = new List<GameObject>();
            int keptCount = 0;

            foreach (Renderer r in allRends)
            {
                string n = r.gameObject.name.ToLowerInvariant();
                Vector3 sz = r.bounds.size;
                bool isTallStick = sz.y > Mathf.Max(sz.x, sz.z) * 2.4f;
                bool isBeamName = n.Contains("haz") || n.Contains("beam") || n.Contains("luz") || n.Contains("cylinder");

                if (isBeamName || isTallStick)
                    greenBeamsToHide.Add(r.gameObject);
                else
                    keptCount++;
            }

            if (keptCount > 0)
            {
                foreach (var beamObj in greenBeamsToHide)
                {
                    beamObj.SetActive(false);
                    Destroy(beamObj);
                }
            }

            Transform piv = CreateNormalizedChild(parentRoot, inst, targetHeight);
            return piv.gameObject;
        }

        GameObject fallback = new GameObject("HeartFallback");
        fallback.transform.parent = parentRoot;
        fallback.transform.localPosition = Vector3.zero;
        AddPart(fallback, PrimitiveType.Sphere, new Vector3(-0.22f, 0.55f, 0), Vector3.one * 0.52f, new Color(1f, 0.15f, 0.25f), true, 2.2f);
        AddPart(fallback, PrimitiveType.Sphere, new Vector3(0.22f, 0.55f, 0), Vector3.one * 0.52f, new Color(1f, 0.15f, 0.25f), true, 2.2f);
        AddPart(fallback, PrimitiveType.Cube, new Vector3(0f, 0.34f, 0), Vector3.one * 0.45f, new Color(1f, 0.15f, 0.25f), true, 2.2f);
        fallback.transform.GetChild(2).localRotation = Quaternion.Euler(0, 0, 45f);
        fallback.transform.localScale = Vector3.one * targetHeight;
        return fallback;
    }

    // =========================================================================
    // CONSTRUCTORES VISUALES 3D + SUJECIÓN DE MANOS EN ARMAS
    // =========================================================================
    GameObject BuildHeroModel(int heroIdx)
    {
        string[] modelNames = { "Modelos/Heroe_Santa", "Modelos/Heroe_Elfo", "Modelos/Heroe_Muneco" };
        GameObject custom = Resources.Load<GameObject>(modelNames[heroIdx]);
        if (custom != null) return Instantiate(custom);

        GameObject root = new GameObject("Hero_" + heroIdx);
        if (heroIdx == 0)
        {
            AddPart(root, PrimitiveType.Capsule, new Vector3(0, 0.9f, 0), new Vector3(0.95f, 0.72f, 0.9f), new Color(0.82f, 0.08f, 0.1f));
            AddPart(root, PrimitiveType.Sphere, new Vector3(0, 1.85f, 0), new Vector3(0.68f, 0.68f, 0.68f), new Color(1f, 0.82f, 0.68f));
        }
        else if (heroIdx == 1)
        {
            AddPart(root, PrimitiveType.Capsule, new Vector3(0, 0.85f, 0), new Vector3(0.72f, 0.65f, 0.68f), new Color(0.08f, 0.68f, 0.22f));
            AddPart(root, PrimitiveType.Sphere, new Vector3(0, 1.75f, 0), new Vector3(0.62f, 0.62f, 0.62f), new Color(1f, 0.86f, 0.72f));
        }
        else
        {
            AddPart(root, PrimitiveType.Sphere, new Vector3(0, 0.6f, 0), new Vector3(1.25f, 1.15f, 1.25f), Color.white);
            AddPart(root, PrimitiveType.Sphere, new Vector3(0, 1.4f, 0), new Vector3(0.85f, 0.85f, 0.85f), Color.white);
        }
        return root;
    }

    // Agrega manos estilizadas del héroe sujetando firmemente la empuñadura y el cañón del arma
    void AttachWeaponHands(Transform weaponRoot, int heroIdx)
    {
        Color gloveCol, cuffCol;
        if (heroIdx == 0) // Santa: guante negro + puño blanco navideño
        {
            gloveCol = new Color(0.12f, 0.12f, 0.14f);
            cuffCol = Color.white;
        }
        else if (heroIdx == 1) // Elfo: mano piel + manga verde
        {
            gloveCol = new Color(0.96f, 0.80f, 0.64f);
            cuffCol = new Color(0.14f, 0.62f, 0.22f);
        }
        else // Muñeco: manopla de nieve + rama café
        {
            gloveCol = new Color(0.92f, 0.96f, 1f);
            cuffCol = new Color(0.42f, 0.24f, 0.12f);
        }

        GameObject gripHolder = new GameObject("HeroGripHands");
        gripHolder.transform.parent = weaponRoot;
        gripHolder.transform.localPosition = Vector3.zero;
        gripHolder.transform.localRotation = Quaternion.identity;

        // Mano derecha en empuñadura
        AddPart(gripHolder, PrimitiveType.Sphere, new Vector3(0.04f, -0.09f, 0.08f), new Vector3(0.18f, 0.17f, 0.19f), gloveCol);
        AddPart(gripHolder, PrimitiveType.Cylinder, new Vector3(0.08f, -0.10f, -0.05f), new Vector3(0.16f, 0.09f, 0.16f), cuffCol);
        gripHolder.transform.GetChild(1).localRotation = Quaternion.Euler(80f, -15f, 0f);

        // Mano izquierda sosteniendo el cañón por delante
        AddPart(gripHolder, PrimitiveType.Sphere, new Vector3(-0.07f, -0.06f, 0.42f), new Vector3(0.17f, 0.16f, 0.18f), gloveCol);
        AddPart(gripHolder, PrimitiveType.Cylinder, new Vector3(-0.16f, -0.08f, 0.30f), new Vector3(0.15f, 0.09f, 0.15f), cuffCol);
        gripHolder.transform.GetChild(3).localRotation = Quaternion.Euler(78f, 35f, 0f);
    }

    GameObject BuildWeaponModel(int weaponIdx)
    {
        GameObject custom = Resources.Load<GameObject>("Modelos/Arma_" + weaponIdx);
        if (custom != null)
        {
            GameObject wCustom = Instantiate(custom);
            CleanImportedComponents(wCustom);
            return wCustom;
        }

        GameObject w = new GameObject("Arma_" + weaponIdx);
        if (weaponIdx == 0)
        {
            AddPart(w, PrimitiveType.Cube, new Vector3(0, 0, 0.35f), new Vector3(0.16f, 0.18f, 0.95f), Color.white);
            AddPart(w, PrimitiveType.Cube, new Vector3(0, 0.01f, 0.2f), new Vector3(0.18f, 0.2f, 0.16f), Color.red);
        }
        else if (weaponIdx == 1)
        {
            AddPart(w, PrimitiveType.Cube, new Vector3(0, 0, 0.34f), new Vector3(0.38f, 0.32f, 0.88f), new Color(0.1f, 0.62f, 0.22f));
            AddPart(w, PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0.82f), new Vector3(0.28f, 0.18f, 0.28f), new Color(1f, 0.35f, 0.1f), true, 1.1f);
        }
        else
        {
            AddPart(w, PrimitiveType.Cylinder, new Vector3(0, 0, 0.55f), new Vector3(0.12f, 0.78f, 0.12f), new Color(0.95f, 0.75f, 0.15f), true, 0.8f);
            w.transform.GetChild(0).localRotation = Quaternion.Euler(90, 0, 0);
            AddPart(w, PrimitiveType.Sphere, new Vector3(0, 0, 1.38f), new Vector3(0.42f, 0.42f, 0.42f), new Color(0.35f, 0.95f, 1f), true, 3.0f);
        }
        return w;
    }

    GameObject BuildEnemyModel(EnemyType type)
    {
        string path = "Modelos/Enemigo";
        if (type == EnemyType.Duende) path = "Modelos/Enemigo_Duende";
        else if (type == EnemyType.Golem) path = "Modelos/Enemigo_Golem";
        else if (type == EnemyType.Cascanueces) path = "Modelos/Enemigo_Cascanueces";
        else if (type == EnemyType.MunecoExplosivo) path = "Modelos/Enemigo_Muneco";
        else if (type == EnemyType.Jefe) path = "Modelos/Jefe_" + selectedHero;

        GameObject custom = Resources.Load<GameObject>(path);
        if (custom == null && type != EnemyType.Jefe) custom = Resources.Load<GameObject>("Modelos/Enemigo");
        if (custom != null) return Instantiate(custom);

        GameObject root = new GameObject("Enemy_" + type);
        Color col = (type == EnemyType.Jefe) ? Color.red : new Color(0.35f, 0.72f, 0.25f);
        AddPart(root, PrimitiveType.Capsule, new Vector3(0, 1f, 0), Vector3.one * (type == EnemyType.Jefe ? 2.5f : 1f), col);
        return root;
    }

    void CreateChristmasTreeVisual(Vector3 pos, Transform parent, float scale)
    {
        GameObject custom = Resources.Load<GameObject>("Modelos/ArbolNavidad");
        if (custom != null)
        {
            GameObject t = Instantiate(custom, pos, Quaternion.Euler(0, Random.Range(0, 360), 0), parent);
            CleanImportedComponents(t);
            t.transform.localScale *= scale;
            return;
        }

        GameObject tree = new GameObject("ArbolNavidad");
        tree.transform.position = pos;
        tree.transform.parent = parent;
        tree.transform.localScale = Vector3.one * scale;
        AddPart(tree, PrimitiveType.Cylinder, new Vector3(0, 0.85f, 0), new Vector3(0.95f, 0.9f, 0.95f), new Color(0.34f, 0.18f, 0.09f));
        AddPart(tree, PrimitiveType.Sphere, new Vector3(0, 2.2f, 0), new Vector3(2.8f, 2.2f, 2.8f), new Color(0.05f, 0.40f, 0.14f));
    }

    void CreateGiftBox(Vector3 pos, Color boxCol, Color ribbonCol, Transform parent, float size = 1.0f)
    {
        GameObject custom = Resources.Load<GameObject>("Modelos/Regalo");
        if (custom != null)
        {
            GameObject g = Instantiate(custom, pos, Quaternion.identity, parent);
            CleanImportedComponents(g);
            g.transform.localScale *= size;
            return;
        }

        GameObject gift = new GameObject("Regalo");
        gift.transform.position = pos;
        gift.transform.parent = parent;
        AddPart(gift, PrimitiveType.Cube, Vector3.zero, Vector3.one * size, boxCol);
        AddPart(gift, PrimitiveType.Cube, Vector3.zero, new Vector3(size * 1.05f, size * 1.05f, size * 0.2f), ribbonCol);
    }

    void CreateTiledWall(Vector3 start, Vector3 end, Vector3 inwardNormal, Color fallbackCol)
    {
        float totalLen = Vector3.Distance(start, end) + 1.8f;
        Vector3 dir = (end - start).normalized;
        Vector3 wallCenter = (start + end) * 0.5f;
        GameObject customWall = Resources.Load<GameObject>("Modelos/Pared");

        if (customWall != null)
        {
            GameObject probe = new GameObject("WallProbe");
            Transform probePiv = CreateNormalizedChild(probe.transform, Instantiate(customWall), 4.0f);
            Bounds probeBounds = GetCombinedBounds(probePiv.gameObject);
            float baseWidth = Mathf.Max(1.2f, probeBounds.size.x);
            probe.SetActive(false);
            Destroy(probe);

            int count = Mathf.Max(1, Mathf.RoundToInt(totalLen / Mathf.Max(baseWidth, 3.8f)));
            float actualStep = totalLen / count;
            float widthRatio = (actualStep * 1.02f) / baseWidth;
            Quaternion rot = Quaternion.LookRotation(inwardNormal, Vector3.up);
            Vector3 segOrigin = wallCenter - dir * (totalLen * 0.5f);

            for (int i = 0; i < count; i++)
            {
                Vector3 segPos = segOrigin + dir * ((i + 0.5f) * actualStep);
                GameObject holder = new GameObject("WallSeg");
                holder.transform.parent = levelContainer.transform;
                holder.transform.position = Vector3.zero;
                holder.transform.rotation = Quaternion.identity;

                Transform piv = CreateNormalizedChild(holder.transform, Instantiate(customWall), 4.0f);
                piv.localScale = new Vector3(widthRatio, 1f, 1f);

                holder.transform.position = segPos;
                holder.transform.rotation = rot;
            }
            return;
        }

        GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.transform.parent = levelContainer.transform;
        w.transform.position = wallCenter + Vector3.up * 2.1f;
        w.transform.rotation = Quaternion.LookRotation(inwardNormal, Vector3.up);
        w.transform.localScale = new Vector3(totalLen, 4.2f, 1.6f);
        SetColor(w, fallbackCol);

        GameObject snowCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
        snowCap.transform.parent = w.transform;
        snowCap.transform.localPosition = new Vector3(0, 0.54f, 0);
        snowCap.transform.localScale = new Vector3(1.01f, 0.12f, 1.02f);
        Destroy(snowCap.GetComponent<Collider>());
        SetColor(snowCap, Color.white);
    }

    Bounds GetCombinedBounds(GameObject go)
    {
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(false);
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        bool init = false;
        foreach (Renderer r in rends)
        {
            if (!r.gameObject.activeInHierarchy) continue;
            if (!init) { b = r.bounds; init = true; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    // =========================================================================
    // JUGADOR, ARMAS Y AURA SUPER SAIYAJIN PULIDA
    // =========================================================================
    void SpawnPlayer(Vector3 pos)
    {
        player = new GameObject("Player_" + heroNames[selectedHero]);
        player.transform.parent = levelContainer.transform;

        playerVisualPivot = CreateNormalizedChild(player.transform, BuildHeroModel(selectedHero), 2.1f);
        player.transform.position = pos;
        playerRenderers = playerVisualPivot.GetComponentsInChildren<Renderer>(true);

        // Pivote centrado delante del pecho/hombro derecho para que las manos sujeten el arma de forma natural
        playerWeaponPivot = new GameObject("WeaponPivot");
        playerWeaponPivot.transform.parent = playerVisualPivot;
        playerWeaponPivot.transform.localPosition = new Vector3(0.36f, 0.96f, 0.44f);
        EquipWeapon(currentWeapon, false);

        GameObject lightObj = new GameObject("PlayerVisionLight");
        lightObj.transform.parent = player.transform;
        lightObj.transform.localPosition = new Vector3(0, 2.5f, 0);
        playerLight = lightObj.AddComponent<Light>();
        playerLight.type = LightType.Point;
        playerLight.color = new Color(1f, 0.92f, 0.78f);
        playerLight.range = 22f;
        playerLight.intensity = 6.5f;
        playerLight.shadows = LightShadows.Soft;
        playerLight.shadowStrength = 0.92f;

        ultiReadyAuraObj = new GameObject("UltiReadyAura");
        ultiReadyAuraObj.transform.parent = player.transform;
        ultiReadyAuraObj.transform.localPosition = new Vector3(0, 0.06f, 0);

        Color readyCol = GetHeroPrimaryColor(selectedHero);
        CreateHollowRing(ultiReadyAuraObj.transform, 1.25f, 0.08f, readyCol, 0f);

        for (int i = 0; i < 4; i++)
        {
            float ang = i * 90f * Mathf.Deg2Rad;
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.transform.parent = ultiReadyAuraObj.transform;
            orb.transform.localPosition = new Vector3(Mathf.Cos(ang) * 1.15f, 0.95f, Mathf.Sin(ang) * 1.15f);
            orb.transform.localScale = Vector3.one * 0.20f;
            Destroy(orb.GetComponent<Collider>());
            SetColor(orb, readyCol, true, 3.2f);
        }
        ultiReadyAuraObj.SetActive(ultiCharge >= 100f);

        saiyanAura = CreateSaiyanAuraRig(player.transform, selectedHero);
        saiyanAura.root.SetActive(false);
    }

    Color GetHeroPrimaryColor(int heroIdx)
    {
        if (heroIdx == 0) return new Color(1f, 0.82f, 0.1f);
        if (heroIdx == 1) return new Color(0.15f, 1f, 0.45f);
        return new Color(0.85f, 0.96f, 1f);
    }

    Color GetHeroSecondaryColor(int heroIdx)
    {
        if (heroIdx == 0) return new Color(1f, 0.35f, 0.05f);
        if (heroIdx == 1) return new Color(0.2f, 0.95f, 1f);
        return new Color(0.2f, 0.82f, 1f);
    }

    GameObject CreateHollowRing(Transform parent, float radius, float width, Color col, float yOffset)
    {
        GameObject ringObj = new GameObject("HollowRing");
        ringObj.transform.parent = parent;
        ringObj.transform.localPosition = new Vector3(0f, yOffset, 0f);
        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        int segs = 48;
        lr.positionCount = segs;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.material = sharedSpriteMat;
        lr.startColor = col;
        lr.endColor = col;
        for (int i = 0; i < segs; i++)
        {
            float ang = (i / (float)segs) * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius));
        }
        return ringObj;
    }

    SaiyanAuraRig CreateSaiyanAuraRig(Transform parent, int heroIdx)
    {
        Color primary = GetHeroPrimaryColor(heroIdx);
        Color secondary = GetHeroSecondaryColor(heroIdx);
        Color boltCol = Color.Lerp(primary, Color.white, 0.55f);

        GameObject root = new GameObject("SaiyanAuraRig");
        root.transform.parent = parent;
        root.transform.localPosition = Vector3.zero;

        GameObject flameObj = new GameObject("KiFlames");
        flameObj.transform.parent = root.transform;
        flameObj.transform.localPosition = new Vector3(0, 0.12f, 0);
        flameObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem ps = flameObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.36f, 0.62f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4.6f, 8.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.58f);
        main.maxParticles = 220;
        var em = ps.emission;
        em.rateOverTime = 95f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Donut;
        sh.radius = 0.78f;
        sh.donutRadius = 0.22f;
        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(primary, 0.28f), new GradientColorKey(secondary, 0.78f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.88f, 0.15f), new GradientAlphaKey(0.65f, 0.65f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = new ParticleSystem.MinMaxGradient(grad);
        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.35f, 1.1f), new Keyframe(1f, 0.05f)));

        ParticleSystemRenderer psr = flameObj.GetComponent<ParticleSystemRenderer>();
        psr.material = softGlowMat;
        psr.renderMode = ParticleSystemRenderMode.Stretch;
        psr.velocityScale = 0.08f;
        psr.lengthScale = 2.2f;

        GameObject sparkObj = new GameObject("KiSparks");
        sparkObj.transform.parent = root.transform;
        sparkObj.transform.localPosition = new Vector3(0, 0.1f, 0);
        sparkObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem sps = sparkObj.AddComponent<ParticleSystem>();
        var sm = sps.main;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(7.5f, 12.5f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
        sm.startColor = Color.Lerp(primary, Color.white, 0.5f);
        var sem = sps.emission;
        sem.rateOverTime = 55f;
        var ssh = sps.shape;
        ssh.shapeType = ParticleSystemShapeType.Circle;
        ssh.radius = 1.15f;
        sparkObj.GetComponent<ParticleSystemRenderer>().material = softGlowMat;

        GameObject innerRing = CreateHollowRing(root.transform, 1.32f, 0.12f, new Color(primary.r, primary.g, primary.b, 0.95f), 0.05f);
        GameObject outerRing = CreateHollowRing(root.transform, 1.85f, 0.06f, new Color(secondary.r, secondary.g, secondary.b, 0.72f), 0.07f);

        LineRenderer[] bolts = new LineRenderer[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject bObj = new GameObject("KiBolt_" + i);
            bObj.transform.parent = root.transform;
            bObj.transform.localPosition = Vector3.zero;
            LineRenderer lr = bObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 7;
            lr.startWidth = 0.08f;
            lr.endWidth = 0.02f;
            lr.material = sharedSpriteMat;
            lr.startColor = boltCol;
            lr.endColor = secondary;
            bolts[i] = lr;
        }

        GameObject orbitGroup = new GameObject("SaiyanOrbits");
        orbitGroup.transform.parent = root.transform;
        orbitGroup.transform.localPosition = new Vector3(0, 1.1f, 0);
        int orbCount = (heroIdx == 2) ? 4 : 3;
        float orbDist = (heroIdx == 2) ? 2.15f : 1.45f;
        for (int i = 0; i < orbCount; i++)
        {
            float ang = i * (360f / orbCount) * Mathf.Deg2Rad;
            GameObject crystal = GameObject.CreatePrimitive(heroIdx == 2 ? PrimitiveType.Cube : PrimitiveType.Sphere);
            crystal.transform.parent = orbitGroup.transform;
            crystal.transform.localPosition = new Vector3(Mathf.Cos(ang) * orbDist, 0f, Mathf.Sin(ang) * orbDist);
            crystal.transform.localScale = (heroIdx == 2) ? new Vector3(0.24f, 0.72f, 0.24f) : Vector3.one * 0.22f;
            crystal.transform.localRotation = Quaternion.Euler(25f, ang * Mathf.Rad2Deg, 25f);
            Destroy(crystal.GetComponent<Collider>());
            SetColor(crystal, (i % 2 == 0) ? primary : secondary, true, 3.8f);
        }

        return new SaiyanAuraRig
        {
            root = root,
            innerRing = innerRing.transform,
            outerRing = outerRing.transform,
            orbitGroup = orbitGroup.transform,
            bolts = bolts,
            primaryCol = primary,
            secondaryCol = secondary,
            boltCol = boltCol
        };
    }

    void EquipWeapon(int index, bool playSfx = true)
    {
        if (index < 0 || index >= 3 || !weaponUnlocked[index]) return;
        currentWeapon = index;
        isReloading = false;
        emptyMagFlashTimer = 0f;
        if (playerWeaponObj != null) Destroy(playerWeaponObj);
        playerWeaponObj = BuildWeaponModel(currentWeapon);
        playerWeaponObj.transform.parent = playerWeaponPivot.transform;
        playerWeaponObj.transform.localPosition = Vector3.zero;
        playerWeaponObj.transform.localRotation = Quaternion.identity;
        AttachWeaponHands(playerWeaponObj.transform, selectedHero);
        if (playSfx) PlaySound("CambioArma");
    }

    void StartReload()
    {
        if (isReloading) return;
        if (weaponMag[currentWeapon] >= weaponMagMax[currentWeapon]) return;
        isReloading = true;
        emptyMagFlashTimer = 0f;
        reloadStartTime = Time.time;
        reloadEndTime = Time.time + weaponReloadTime[currentWeapon];
        PlaySound("CambioArma");
    }

    void SpawnEnemy(Vector3 pos, EnemyType type)
    {
        GameObject eRoot = new GameObject("Enemy_" + type);
        eRoot.transform.parent = levelContainer.transform;

        float targetHeight = 1.9f;
        float levelMult = 1f + (currentLevel - 1) * 0.38f;
        float hp = 58f * levelMult;
        float spd = 4.3f + currentLevel * 0.35f;
        float rad = 1.0f;

        if (type == EnemyType.Duende) { targetHeight = 1.65f; }
        else if (type == EnemyType.Golem) { targetHeight = 2.55f; hp = 115f * levelMult; spd = 5.4f + currentLevel * 0.35f; rad = 1.3f; }
        else if (type == EnemyType.Cascanueces) { targetHeight = 1.95f; hp = 84f * levelMult; spd = 3.8f + currentLevel * 0.25f; rad = 1.0f; }
        else if (type == EnemyType.MunecoExplosivo) { targetHeight = 1.55f; hp = 98f * levelMult; spd = 4.2f + currentLevel * 0.3f; rad = 1.15f; }
        else if (type == EnemyType.Jefe) { targetHeight = 4.75f; hp = 5200f; spd = 6.0f; rad = 2.55f; }

        Transform pivot = CreateNormalizedChild(eRoot.transform, BuildEnemyModel(type), targetHeight);
        eRoot.transform.position = new Vector3(pos.x, 0f, pos.z);

        EnemyData ed = new EnemyData
        {
            obj = eRoot,
            visualPivot = pivot,
            cachedRenderers = pivot.GetComponentsInChildren<Renderer>(true),
            type = type,
            isBoss = (type == EnemyType.Jefe),
            maxHp = hp,
            hp = hp,
            speed = spd,
            radius = rad,
            visualHeight = targetHeight,
            nextShoot = Time.time + Random.Range(0.9f, 2.0f),
            animPhase = Random.Range(0f, 10f),
            lastPos = eRoot.transform.position,
            visibleInFog = true
        };
        enemies.Add(ed);
    }

    // =========================================================================
    // BUCLE PRINCIPAL (UPDATE)
    // =========================================================================
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F11))
        {
            if (Screen.fullScreen) Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }

        if (bgmSource != null)
            bgmSource.volume = Mathf.Lerp(bgmSource.volume, targetBgmVolume, 4f * Time.unscaledDeltaTime);

        if (sfxSource != null && sfxSource.isPlaying && (currentState != GameState.Playing || isPaused))
            sfxSource.Stop();

        if (currentState == GameState.Menu)
        {
            UpdateMenu();
            return;
        }

        if (currentState == GameState.Playing && Input.GetKeyDown(KeyCode.Escape))
        {
            if (showConfig) showConfig = false;
            else TogglePause();
        }

        if (currentState != GameState.Playing || isPaused || player == null) return;

        bool visionBoosted = Time.time < visionBoostEndTime;
        ApplyGameplayLighting(visionBoosted);

        HandlePlayerInput();
        UpdateShieldAndSaiyanVisuals(visionBoosted);
        UpdateEnemies();
        UpdateBullets();
        UpdatePickupsAndLevelDrops();
        UpdateEffects();
        CheckPortal();
        UpdateCamera();

        if (nextWaveSpawnTime > 0f && Time.time >= nextWaveSpawnTime)
        {
            nextWaveSpawnTime = -1f;
            SpawnWave(currentWave + 1);
        }
    }

    void TogglePause()
    {
        isPaused = !isPaused;
        showConfig = false;
        Time.timeScale = isPaused ? 0f : 1f;
    }

    void HandlePlayerInput()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) && weaponUnlocked[0]) EquipWeapon(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2) && weaponUnlocked[1]) EquipWeapon(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3) && weaponUnlocked[2]) EquipWeapon(2);

        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.1f)
        {
            int dir = scroll > 0 ? 1 : 2;
            for (int step = 1; step <= 3; step++)
            {
                int cand = (currentWeapon + dir * step) % 3;
                if (weaponUnlocked[cand]) { if (cand != currentWeapon) EquipWeapon(cand); break; }
            }
        }

        bool isSaiyan = Time.time < ultiActiveEndTime;

        // Recarga 100% MANUAL: solo con R
        if (isSaiyan && isReloading)
        {
            isReloading = false;
            weaponMag[currentWeapon] = weaponMagMax[currentWeapon];
        }
        if (Input.GetKeyDown(KeyCode.R) && !isSaiyan)
            StartReload();

        if (isReloading && Time.time >= reloadEndTime)
        {
            isReloading = false;
            weaponMag[currentWeapon] = weaponMagMax[currentWeapon];
            PlaySound("Recoger");
        }
        if (noEnergyFlashTimer > 0f) noEnergyFlashTimer -= Time.deltaTime;
        if (emptyMagFlashTimer > 0f) emptyMagFlashTimer -= Time.deltaTime;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 moveInput = new Vector3(h, 0, v);
        bool isMoving = moveInput.sqrMagnitude > 0.01f;

        float speedMult = 1f;
        if (isSaiyan) speedMult = (selectedHero == 1) ? 1.72f : 1.28f;

        Vector3 move = moveInput.normalized * playerSpeed * speedMult * Time.deltaTime;
        Vector3 nextPos = player.transform.position + move;
        nextPos = ResolveObstacles(nextPos, 0.85f);
        nextPos.x = Mathf.Clamp(nextPos.x, -arenaSize + 1.8f, arenaSize - 1.8f);
        nextPos.z = Mathf.Clamp(nextPos.z, -arenaSize + 1.8f, arenaSize - 1.8f);
        nextPos.y = 0f;
        player.transform.position = nextPos;

        AnimatePlayer(isMoving, isSaiyan, moveInput.normalized);

        if (Camera.main != null)
        {
            Plane ground = new Plane(Vector3.up, new Vector3(0, 0.8f, 0));
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (ground.Raycast(ray, out float dist))
            {
                Vector3 lookPt = ray.GetPoint(dist);
                lookPt.y = 0f;
                if (Vector3.Distance(lookPt, player.transform.position) > 0.2f)
                    player.transform.LookAt(lookPt);
            }
        }

        float rateMult = isSaiyan ? (selectedHero == 1 ? 0.42f : 0.68f) : 1f;

        if (Input.GetMouseButton(0) && Time.time >= nextFireTime && !isReloading)
        {
            if (!isSaiyan)
            {
                if (weaponMag[currentWeapon] <= 0)
                {
                    emptyMagFlashTimer = 0.7f;
                    if (Time.time >= nextEmptyMagSfxTime)
                    {
                        nextEmptyMagSfxTime = Time.time + 0.32f;
                        PlaySoundCustom("CambioArma", 0.26f, 1.35f, 1.48f, 0.25f);
                    }
                    return;
                }
                int cost = weaponEnergyCost[currentWeapon];
                if (playerEnergy < cost)
                {
                    noEnergyFlashTimer = 0.55f;
                    if (Time.time >= nextNoEnergySfxTime)
                    {
                        nextNoEnergySfxTime = Time.time + 0.45f;
                        PlaySoundCustom("CambioArma", 0.28f, 0.78f, 0.85f, 0.35f);
                    }
                    return;
                }
                playerEnergy = Mathf.Max(0f, playerEnergy - cost);
                weaponMag[currentWeapon]--;
            }

            Vector3 fwd = player.transform.forward;
            Vector3 muzzle = playerWeaponPivot.transform.position + fwd * 0.85f;

            if (currentWeapon == 0)
            {
                nextFireTime = Time.time + 0.20f * rateMult;
                Color bCol = isSaiyan ? GetHeroPrimaryColor(selectedHero) : new Color(1f, 0.88f, 0.18f);
                SpawnBullet(muzzle, fwd, 28f, isSaiyan ? 28f : 22f, true, bCol, 0.36f, false, false, false, 0f, 2.2f, 0);
                if (isSaiyan)
                {
                    SpawnBullet(muzzle, Quaternion.Euler(0, 10, 0) * fwd, 27f, 20f, true, GetHeroSecondaryColor(selectedHero), 0.30f, false, false, false, 0f, 2.0f, 0);
                    SpawnBullet(muzzle, Quaternion.Euler(0, -10, 0) * fwd, 27f, 20f, true, GetHeroSecondaryColor(selectedHero), 0.30f, false, false, false, 0f, 2.0f, 0);
                }
                playerWeaponRecoil = 0.26f;
                SpawnMuzzleFlash(muzzle, bCol, 0.65f);
                PlaySound("Disparo");
            }
            else if (currentWeapon == 1)
            {
                nextFireTime = Time.time + 0.46f * rateMult;
                int half = isSaiyan ? 4 : 3;
                for (int i = -half; i <= half; i++)
                {
                    Vector3 spreadDir = Quaternion.Euler(0, i * 6.0f, 0) * fwd;
                    SpawnBullet(muzzle, spreadDir, 25f, 33f, true, new Color(1f, 0.42f, 0.08f), 0.42f, false, false, false, 2.6f, 0.95f, 1);
                }
                playerWeaponRecoil = 0.48f;
                AddCameraShake(0.14f, 0.10f);
                SpawnMuzzleFlash(muzzle, new Color(1f, 0.55f, 0.15f), 1.15f);
                PlaySound("DisparoEscopeta");
            }
            else
            {
                nextFireTime = Time.time + 0.34f * rateMult;
                SpawnBullet(muzzle, fwd, 27f, 84f, true, new Color(0.25f, 0.98f, 1f), 0.72f, true, true, true, 1.5f, 2.2f, 2);
                SpawnBullet(muzzle, Quaternion.Euler(0, 12, 0) * fwd, 26f, 44f, true, Color.magenta, 0.46f, true, true, true, 0.8f, 1.9f, 2);
                SpawnBullet(muzzle, Quaternion.Euler(0, -12, 0) * fwd, 26f, 44f, true, Color.magenta, 0.46f, true, true, true, 0.8f, 1.9f, 2);
                playerWeaponRecoil = 0.38f;
                AddCameraShake(0.12f, 0.09f);
                SpawnMuzzleFlash(muzzle, new Color(0.35f, 0.98f, 1f), 1.25f);
                PlayTrimmedSound("DisparoMagico", 0.44f, 0.45f, 0.24f);
            }
        }

        if ((Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(1)) && ultiCharge >= 100f)
        {
            ActivateUlti();
        }
    }

    // Movimiento natural: inclinación direccional real + zancada suave + balanceo coordinado del arma
    void AnimatePlayer(bool isMoving, bool isSaiyan, Vector3 moveDir)
    {
        if (playerVisualPivot == null) return;

        if (isMoving)
        {
            playerAnimPhase += Time.deltaTime * (isSaiyan ? 15f : 11.5f);
            float stride = Mathf.Sin(playerAnimPhase);
            float hop = Mathf.Abs(stride) * (isSaiyan ? 0.18f : 0.12f);
            float hover = isSaiyan ? 0.14f : 0f;

            // Inclinación acorde a la dirección real del movimiento respecto a donde mira
            Vector3 localMove = player.transform.InverseTransformDirection(moveDir);
            float pitch = localMove.z * 7.5f;
            float roll = -localMove.x * 6.5f + stride * 2.4f;
            float yawSway = stride * 3.2f;

            float squashY = 1f + (hop - 0.06f) * 0.22f;
            float squashXZ = 1f / Mathf.Sqrt(Mathf.Max(0.85f, squashY));

            playerVisualPivot.localPosition = Vector3.Lerp(playerVisualPivot.localPosition, new Vector3(0, hop + hover, 0), 18f * Time.deltaTime);
            playerVisualPivot.localRotation = Quaternion.Lerp(playerVisualPivot.localRotation, Quaternion.Euler(pitch, yawSway, roll), 14f * Time.deltaTime);
            playerVisualPivot.localScale = Vector3.Lerp(playerVisualPivot.localScale, new Vector3(squashXZ, squashY, squashXZ), 14f * Time.deltaTime);

            if (isSaiyan && Time.time >= nextSpeedSparkTime)
            {
                nextSpeedSparkTime = Time.time + (selectedHero == 1 ? 0.07f : 0.14f);
                SpawnBurstParticles(player.transform.position + Vector3.up * 0.4f, GetHeroPrimaryColor(selectedHero), 4, 3.5f, 0.22f, 0.28f);
            }
        }
        else
        {
            float breath = Mathf.Sin(Time.time * (isSaiyan ? 6.5f : 2.8f)) * (isSaiyan ? 0.045f : 0.025f);
            float hover = isSaiyan ? (0.16f + Mathf.Sin(Time.time * 4.8f) * 0.07f) : 0f;
            playerVisualPivot.localPosition = Vector3.Lerp(playerVisualPivot.localPosition, new Vector3(0, hover, 0), 10f * Time.deltaTime);
            playerVisualPivot.localRotation = Quaternion.Lerp(playerVisualPivot.localRotation, Quaternion.identity, 10f * Time.deltaTime);
            playerVisualPivot.localScale = Vector3.Lerp(playerVisualPivot.localScale, new Vector3(1f - breath * 0.35f, 1f + breath, 1f - breath * 0.35f), 10f * Time.deltaTime);
        }

        // Balanceo suave del arma en mano, recarga o retroceso
        if (playerWeaponObj != null)
        {
            if (isReloading)
            {
                float t = Mathf.Clamp01((Time.time - reloadStartTime) / Mathf.Max(0.1f, reloadEndTime - reloadStartTime));
                float spinAngle = t * 360f;
                float dip = Mathf.Sin(t * Mathf.PI) * 0.22f;
                playerWeaponObj.transform.localPosition = new Vector3(0f, -dip, -0.1f);
                playerWeaponObj.transform.localRotation = Quaternion.Euler(spinAngle, 0f, Mathf.Sin(t * Mathf.PI) * 20f);
            }
            else
            {
                playerWeaponRecoil = Mathf.Lerp(playerWeaponRecoil, 0f, 16f * Time.deltaTime);
                float swayX = isMoving ? Mathf.Sin(playerAnimPhase) * 0.035f : 0f;
                float swayY = isMoving ? Mathf.Abs(Mathf.Cos(playerAnimPhase)) * 0.03f : Mathf.Sin(Time.time * 2.8f) * 0.015f;
                playerWeaponObj.transform.localPosition = new Vector3(swayX, swayY, -playerWeaponRecoil);
                playerWeaponObj.transform.localRotation = Quaternion.Euler(-playerWeaponRecoil * 24f, swayX * 40f, 0f);
            }
        }

        if (playerHitFlashTimer > 0f)
        {
            playerHitFlashTimer -= Time.deltaTime;
            ApplyHitFlash(playerRenderers, playerHitFlashTimer > 0f, Color.red);
        }
    }

    void ActivateUlti()
    {
        ultiCharge = 0f;
        isReloading = false;
        emptyMagFlashTimer = 0f;
        for (int i = 0; i < 3; i++) weaponMag[i] = weaponMagMax[i];

        ultiActiveEndTime = Time.time + 6.5f;
        visionBoostEndTime = Time.time + 7.2f;
        PlaySound("Poder");
        AddCameraShake(0.55f, 0.5f);

        Color primary = GetHeroPrimaryColor(selectedHero);
        Color secondary = GetHeroSecondaryColor(selectedHero);

        SpawnShockwave(player.transform.position, primary, 32f, 0.55f);
        SpawnShockwave(player.transform.position, secondary, 20f, 0.45f);
        SpawnBurstParticles(player.transform.position + Vector3.up * 1.1f, primary, 42, 11f, 0.42f, 0.65f);
        SpawnBurstParticles(player.transform.position + Vector3.up * 1.1f, Color.white, 20, 8f, 0.30f, 0.5f);

        if (selectedHero == 0)
        {
            playerShield = playerMaxShield;
            invulnEndTime = Time.time + 1.8f;
            for (int i = 0; i < 24; i++)
            {
                Vector3 dir = Quaternion.Euler(0, i * 15f, 0) * Vector3.forward;
                SpawnBullet(player.transform.position + Vector3.up * 1.0f, dir, 24f, 75f, true, primary, 0.65f, true, false, true, 2.2f, 1.8f, 4);
            }
        }
        else if (selectedHero == 1)
        {
            playerShield = Mathf.Min(playerMaxShield, playerShield + 50f);
            invulnEndTime = Time.time + 1.0f;
            for (int i = 0; i < 12; i++)
            {
                Vector3 dir = Quaternion.Euler(0, i * 30f, 0) * Vector3.forward;
                SpawnBullet(player.transform.position + Vector3.up * 1.0f, dir, 28f, 55f, true, primary, 0.5f, true, false, true, 1.5f, 1.5f, 4);
            }
        }
        else
        {
            playerHP = Mathf.Min(playerMaxHP, playerHP + 45f);
            playerShield = playerMaxShield;
            invulnEndTime = Time.time + 1.5f;
            foreach (var e in enemies)
            {
                e.freezeEndTime = Time.time + (e.isBoss ? 3.2f : 5.5f);
                e.hp -= e.isBoss ? 140f : 90f;
                e.hitFlashTimer = 0.22f;
                EnsureIceShell(e);
                SpawnBurstParticles(e.obj.transform.position + Vector3.up * 1.0f, secondary, 16, 6f, 0.30f, 0.45f);
            }
        }
    }

    void UpdateShieldAndSaiyanVisuals(bool visionBoosted)
    {
        bool isSaiyan = Time.time < ultiActiveEndTime;

        if (!isSaiyan)
            ultiCharge = Mathf.Min(100f, ultiCharge + 1.5f * Time.deltaTime);

        if (Time.time - lastDamageTime > 4.5f && playerShield < playerMaxShield)
            playerShield = Mathf.Min(playerMaxShield, playerShield + 14f * Time.deltaTime);

        bool ultiReady = !isSaiyan && ultiCharge >= 100f;
        if (ultiReadyAuraObj != null)
        {
            ultiReadyAuraObj.SetActive(ultiReady);
            if (ultiReady)
            {
                ultiReadyAuraObj.transform.Rotate(0, 165f * Time.deltaTime, 0);
                float pulse = 1f + Mathf.Sin(Time.time * 7.5f) * 0.10f;
                ultiReadyAuraObj.transform.localScale = new Vector3(pulse, 1f, pulse);
            }
        }

        if (saiyanAura != null)
        {
            if (saiyanAura.root.activeSelf != isSaiyan)
                saiyanAura.root.SetActive(isSaiyan);

            if (isSaiyan)
            {
                float p1 = 1.0f + Mathf.Sin(Time.time * 14f) * 0.12f;
                float p2 = 1.0f + Mathf.Cos(Time.time * 10f) * 0.14f;
                saiyanAura.innerRing.localScale = new Vector3(p1, 1f, p1);
                saiyanAura.outerRing.localScale = new Vector3(p2, 1f, p2);
                saiyanAura.orbitGroup.Rotate(0f, (selectedHero == 2 ? 260f : 190f) * Time.deltaTime, 0f);

                if (Time.time >= saiyanAura.nextBoltTime)
                {
                    saiyanAura.nextBoltTime = Time.time + 0.055f;
                    foreach (var lr in saiyanAura.bolts)
                    {
                        float baseAngle = Random.Range(0f, Mathf.PI * 2f);
                        float rad = Random.Range(0.75f, 1.35f);
                        for (int p = 0; p < lr.positionCount; p++)
                        {
                            float t = p / (float)(lr.positionCount - 1);
                            float ang = baseAngle + Random.Range(-0.45f, 0.45f);
                            float r = rad + Random.Range(-0.35f, 0.35f);
                            lr.SetPosition(p, new Vector3(Mathf.Cos(ang) * r, 0.1f + t * 2.5f, Mathf.Sin(ang) * r));
                        }
                    }
                }

                if (selectedHero == 2 && Time.time >= saiyanAura.nextIceHitTime)
                {
                    saiyanAura.nextIceHitTime = Time.time + 0.32f;
                    foreach (var e in enemies)
                    {
                        float d = Vector2.Distance(new Vector2(player.transform.position.x, player.transform.position.z), new Vector2(e.obj.transform.position.x, e.obj.transform.position.z));
                        if (d < 3.4f + e.radius)
                        {
                            e.hp -= 28f;
                            e.slowEndTime = Time.time + 2.0f;
                            e.hitFlashTimer = 0.12f;
                            SpawnBurstParticles(e.obj.transform.position + Vector3.up, saiyanAura.secondaryCol, 8, 5f, 0.25f, 0.3f);
                        }
                    }
                }
            }
        }

        if (playerLight != null)
        {
            if (isSaiyan)
            {
                playerLight.color = Color.Lerp(GetHeroPrimaryColor(selectedHero), Color.white, 0.35f);
                playerLight.intensity = 15.5f + Mathf.Sin(Time.time * 22f) * 2.2f;
                playerLight.range = Mathf.Lerp(playerLight.range, 60f, 7f * Time.deltaTime);
            }
            else if (visionBoosted)
            {
                playerLight.color = new Color(1f, 0.97f, 0.85f);
                playerLight.intensity = Mathf.Lerp(playerLight.intensity, 13f, 6f * Time.deltaTime);
                playerLight.range = Mathf.Lerp(playerLight.range, 52f, 6f * Time.deltaTime);
            }
            else if (ultiReady)
            {
                playerLight.color = GetHeroPrimaryColor(selectedHero);
                playerLight.intensity = 8.0f + Mathf.Sin(Time.time * 8f) * 1.4f;
                playerLight.range = Mathf.Lerp(playerLight.range, 24f, 5f * Time.deltaTime);
            }
            else
            {
                playerLight.color = new Color(1f, 0.92f, 0.78f);
                playerLight.intensity = Mathf.Lerp(playerLight.intensity, 6.5f, 5f * Time.deltaTime);
                playerLight.range = Mathf.Lerp(playerLight.range, 21.5f, 5f * Time.deltaTime);
            }
        }
    }

    // =========================================================================
    // IA, GOLPE POR PROXIMIDAD Y JEFES REFORZADOS (3 FASES)
    // =========================================================================
    void UpdateEnemies()
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            EnemyData e = enemies[i];

            if (e.hp <= 0)
            {
                OnEnemyKilled(e);
                enemies.RemoveAt(i);
                continue;
            }

            bool canSee = e.isBoss || Time.time < e.revealUntil || HasVisionOf(e.obj.transform.position);
            if (canSee != e.visibleInFog)
            {
                e.visibleInFog = canSee;
                SetRenderersActive(e.obj, canSee);
            }

            if (e.hitFlashTimer > 0f)
            {
                e.hitFlashTimer -= Time.deltaTime;
                ApplyHitFlash(e.cachedRenderers, e.hitFlashTimer > 0f, Color.white);
            }

            if (Time.time < e.freezeEndTime) continue;
            if (e.iceShell != null) { Destroy(e.iceShell); e.iceShell = null; }

            float speedMult = (Time.time < e.slowEndTime) ? 0.45f : 1f;
            if (e.isBoss && e.phase3) speedMult *= 1.48f;
            else if (e.isBoss && e.phase2) speedMult *= 1.28f;

            Vector3 toPlayer = player.transform.position - e.obj.transform.position;
            toPlayer.y = 0;
            float dist = toPlayer.magnitude;

            if (e.isBoss) UpdateBossAI(e, toPlayer, dist, speedMult);
            else UpdateNormalEnemyAI(e, toPlayer, dist, speedMult);

            Vector3 separation = Vector3.zero;
            foreach (var other in enemies)
            {
                if (other == e) continue;
                Vector3 diff = e.obj.transform.position - other.obj.transform.position;
                diff.y = 0;
                float minSep = e.radius + other.radius + 0.35f;
                if (diff.magnitude < minSep && diff.magnitude > 0.01f)
                    separation += diff.normalized * (minSep - diff.magnitude) * 5f * Time.deltaTime;
            }

            Vector3 pos = e.obj.transform.position + separation;
            pos = ResolveObstacles(pos, e.radius);
            pos.x = Mathf.Clamp(pos.x, -arenaSize + 2f, arenaSize - 2f);
            pos.z = Mathf.Clamp(pos.z, -arenaSize + 2f, arenaSize - 2f);
            pos.y = 0f;
            e.obj.transform.position = pos;

            // Golpe cuerpo a cuerpo por proximidad (con movimiento de embestida y efecto de impacto)
            float meleeReach = e.isBoss ? (e.radius + 1.95f) : (e.type == EnemyType.Golem ? (e.radius + 1.65f) : (e.radius + 1.25f));
            if (dist < meleeReach && Time.time >= e.nextMeleeTime)
            {
                e.meleeLungeTimer = 0.28f;
                e.nextMeleeTime = Time.time + (e.isBoss ? (e.phase3 ? 0.95f : 1.25f) : (e.type == EnemyType.Golem ? 0.95f : 1.15f));

                Vector3 strikePos = e.obj.transform.position + toPlayer.normalized * (e.radius * 0.9f) + Vector3.up * 0.9f;
                Color strikeCol = e.isBoss ? Color.red : (e.type == EnemyType.Golem ? new Color(1f, 0.55f, 0.15f) : Color.white);
                SpawnBurstParticles(strikePos, strikeCol, e.isBoss ? 18 : 10, e.isBoss ? 8f : 5.5f, e.isBoss ? 0.32f : 0.20f, 0.28f);
                if (e.isBoss || e.type == EnemyType.Golem)
                    SpawnShockwave(e.obj.transform.position, strikeCol, e.isBoss ? 14f : 7f, 0.25f);

                if (Time.time >= invulnEndTime)
                {
                    float meleeDmg = e.isBoss ? (e.phase3 ? 30f : 24f) : (e.type == EnemyType.Golem ? 20f : 13f);
                    DamagePlayer(meleeDmg);
                    invulnEndTime = Time.time + 0.60f;

                    // Empuje físico al recibir golpe pesado
                    if (dist > 0.05f)
                    {
                        float push = e.isBoss ? 2.4f : (e.type == EnemyType.Golem ? 1.5f : 0.8f);
                        Vector3 knocked = ResolveObstacles(player.transform.position + toPlayer.normalized * push, 0.85f);
                        knocked.x = Mathf.Clamp(knocked.x, -arenaSize + 1.8f, arenaSize - 1.8f);
                        knocked.z = Mathf.Clamp(knocked.z, -arenaSize + 1.8f, arenaSize - 1.8f);
                        knocked.y = 0f;
                        player.transform.position = knocked;
                    }
                }
            }

            AnimateEnemy(e);
            e.lastPos = pos;
        }

        if (enemies.Count == 0 && portal == null && nextWaveSpawnTime < 0f)
        {
            if (currentWave < MAX_WAVES)
            {
                nextWaveSpawnTime = Time.time + 1.8f;
            }
            else
            {
                if (currentLevel >= MAX_LEVELS)
                {
                    currentState = GameState.Victory;
                    targetBgmVolume = 0.04f;
                    PlaySound("Victoria");
                    return;
                }
                SpawnEndOfLevelObjects();
            }
        }
    }

    void AnimateEnemy(EnemyData e)
    {
        if (e.visualPivot == null) return;

        float moved = Vector3.Distance(e.obj.transform.position, e.lastPos) / Mathf.Max(0.001f, Time.deltaTime);
        bool moving = moved > 0.35f;
        e.shootRecoil = Mathf.Lerp(e.shootRecoil, 0f, 12f * Time.deltaTime);

        float hitPunch = (e.hitFlashTimer > 0f) ? 0.12f : 0f;

        // Animación de golpe por proximidad (embestida hacia adelante + giro de golpe)
        if (e.meleeLungeTimer > 0f)
        {
            e.meleeLungeTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(e.meleeLungeTimer / 0.28f);
            float thrust = Mathf.Sin(t * Mathf.PI);
            float reach = e.isBoss ? 1.25f : 0.72f;
            float twist = (e.type == EnemyType.Golem || e.isBoss) ? (thrust * 26f) : (thrust * 16f);

            e.visualPivot.localPosition = new Vector3(0f, thrust * 0.25f, thrust * reach);
            e.visualPivot.localRotation = Quaternion.Euler(thrust * 24f, twist, -thrust * 10f);
            e.visualPivot.localScale = new Vector3(1f + thrust * 0.14f, 1f - thrust * 0.08f, 1f + thrust * 0.18f);
            return;
        }

        if (e.isBoss)
        {
            if (e.phase2Aura != null) e.phase2Aura.transform.Rotate(0, (e.phase3 ? 220f : 140f) * Time.deltaTime, 0);

            if (e.isTelegraphing)
            {
                Vector3 jitter = new Vector3(Random.Range(-0.18f, 0.18f), 0f, Random.Range(-0.18f, 0.18f));
                e.visualPivot.localPosition = jitter;
                e.visualPivot.localScale = new Vector3(1.18f, 0.78f, 1.18f);
                e.visualPivot.localRotation = Quaternion.Euler(14f, 0f, 0f);
                return;
            }
            if (e.isCharging)
            {
                e.visualPivot.localPosition = new Vector3(0f, 0.25f, 0f);
                e.visualPivot.localScale = new Vector3(0.92f, 1.08f, 1.15f);
                e.visualPivot.localRotation = Quaternion.Euler(22f, 0f, Mathf.Sin(Time.time * 24f) * 6f);
                return;
            }

            e.animPhase += Time.deltaTime * (moving ? (e.phase3 ? 11f : (e.phase2 ? 9.5f : 7f)) : 2.5f);
            float stomp = moving ? Mathf.Abs(Mathf.Sin(e.animPhase)) * 0.32f : 0f;
            float sway = moving ? Mathf.Sin(e.animPhase) * 6.5f : 0f;
            float breath = Mathf.Sin(Time.time * 3.5f) * 0.04f;
            e.visualPivot.localPosition = new Vector3(0f, stomp, -e.shootRecoil * 0.4f);
            e.visualPivot.localRotation = Quaternion.Euler(moving ? 5f : 0f, 0f, sway);
            e.visualPivot.localScale = new Vector3(1f + hitPunch, 1f + breath - hitPunch * 0.5f, 1f + hitPunch);
        }
        else if (e.type == EnemyType.Duende)
        {
            e.animPhase += Time.deltaTime * 4.8f;
            float hover = 0.55f + Mathf.Sin(e.animPhase) * 0.22f;
            e.visualPivot.localPosition = new Vector3(0f, hover, -e.shootRecoil * 0.35f);
            e.visualPivot.localRotation = Quaternion.Euler(moving ? 12f : 0f, 0f, Mathf.Sin(e.animPhase * 0.7f) * 7f);
            e.visualPivot.localScale = new Vector3(1f + hitPunch, 1f - hitPunch * 0.5f, 1f + hitPunch);
        }
        else if (e.type == EnemyType.MunecoExplosivo)
        {
            e.animPhase += Time.deltaTime * (moving ? 9.5f : 4.2f);
            float s = Mathf.Sin(e.animPhase);
            float hop = Mathf.Max(0f, s) * 0.42f;
            float sy = 1f + s * 0.22f - hitPunch * 0.6f;
            float sxz = 1f - s * 0.14f + hitPunch;
            e.visualPivot.localPosition = new Vector3(0f, hop, 0f);
            e.visualPivot.localRotation = Quaternion.identity;
            e.visualPivot.localScale = new Vector3(sxz, Mathf.Max(0.65f, sy), sxz);
        }
        else if (e.type == EnemyType.Golem)
        {
            e.animPhase += Time.deltaTime * (moving ? 8.2f : 2.5f);
            float stomp = moving ? Mathf.Abs(Mathf.Sin(e.animPhase)) * 0.22f : 0f;
            float sway = moving ? Mathf.Sin(e.animPhase) * 10f : 0f;
            e.visualPivot.localPosition = new Vector3(0f, stomp, 0f);
            e.visualPivot.localRotation = Quaternion.Euler(moving ? 8f : 0f, 0f, sway);
            e.visualPivot.localScale = new Vector3(1f + hitPunch, 1f + (stomp * 0.3f) - hitPunch * 0.4f, 1f + hitPunch);
        }
        else
        {
            e.animPhase += Time.deltaTime * (moving ? 11.5f : 3f);
            float hop = moving ? Mathf.Abs(Mathf.Sin(e.animPhase)) * 0.18f : 0f;
            float sway = moving ? Mathf.Sin(e.animPhase) * 7f : 0f;
            e.visualPivot.localPosition = new Vector3(0f, hop, -e.shootRecoil * 0.3f);
            e.visualPivot.localRotation = Quaternion.Euler(moving ? 6f : -e.shootRecoil * 12f, 0f, sway);
            e.visualPivot.localScale = new Vector3(1f + hitPunch, 1f - hitPunch * 0.4f, 1f + hitPunch);
        }
    }

    void UpdateNormalEnemyAI(EnemyData e, Vector3 toPlayer, float dist, float speedMult)
    {
        if (dist > 0.1f) e.obj.transform.LookAt(new Vector3(player.transform.position.x, 0f, player.transform.position.z));

        float desiredDist = (e.type == EnemyType.Golem) ? 0.5f : (e.type == EnemyType.Cascanueces ? 11f : 6.5f);
        if (dist > desiredDist)
            e.obj.transform.position += toPlayer.normalized * e.speed * speedMult * Time.deltaTime;
        else if (dist < desiredDist - 2.5f && e.type == EnemyType.Cascanueces)
            e.obj.transform.position -= toPlayer.normalized * (e.speed * 0.6f) * speedMult * Time.deltaTime;

        if (e.type != EnemyType.Golem && dist < 24f && Time.time >= e.nextShoot)
        {
            e.revealUntil = Time.time + 1.2f;
            e.shootRecoil = 1.0f;
            Vector3 origin = e.obj.transform.position + new Vector3(0, 1.15f, 0);
            Vector3 dir = toPlayer.normalized;
            float bulletSpd = 10.5f + currentLevel * 1.1f;

            if (e.type == EnemyType.Duende)
            {
                e.nextShoot = Time.time + Mathf.Max(1.1f, 2.1f - currentLevel * 0.18f);
                SpawnBullet(origin, dir, bulletSpd, 12f + currentLevel * 2f, false, Color.cyan, 0.44f, false, false, false, 0f, 2.8f, 3);
            }
            else if (e.type == EnemyType.Cascanueces)
            {
                e.nextShoot = Time.time + Mathf.Max(1.4f, 2.4f - currentLevel * 0.15f);
                SpawnBullet(origin, dir, bulletSpd * 1.35f, 16f + currentLevel * 2f, false, Color.red, 0.42f, false, false, false, 0f, 2.8f, 3);
                SpawnBullet(origin, Quaternion.Euler(0, 12, 0) * dir, bulletSpd * 1.25f, 14f, false, Color.red, 0.38f, false, false, false, 0f, 2.8f, 3);
                SpawnBullet(origin, Quaternion.Euler(0, -12, 0) * dir, bulletSpd * 1.25f, 14f, false, Color.red, 0.38f, false, false, false, 0f, 2.8f, 3);
            }
            else if (e.type == EnemyType.MunecoExplosivo)
            {
                e.nextShoot = Time.time + 2.2f;
                for (int k = 0; k < 6; k++)
                    SpawnBullet(origin, Quaternion.Euler(0, k * 60f, 0) * dir, bulletSpd * 0.85f, 15f, false, Color.magenta, 0.46f, false, false, false, 0f, 2.8f, 3);
            }
        }
    }

    void UpdateBossAI(EnemyData b, Vector3 toPlayer, float dist, float speedMult)
    {
        // FASE 2 al 60% de vida
        if (!b.phase2 && b.hp <= b.maxHp * 0.60f)
        {
            b.phase2 = true;
            AddCameraShake(0.6f, 0.55f);
            SpawnShockwave(b.obj.transform.position, new Color(1f, 0.35f, 0.1f), 28f, 0.6f);
            SpawnBurstParticles(b.obj.transform.position + Vector3.up * 2.2f, Color.red, 45, 11f, 0.45f, 0.7f);
            b.phase2Aura = CreateHollowRing(b.obj.transform, 2.95f, 0.16f, new Color(1f, 0.25f, 0.15f, 0.95f), 0.1f);

            for (int i = 0; i < 22; i++)
                SpawnBullet(b.obj.transform.position + Vector3.up * 2.0f, Quaternion.Euler(0, i * (360f / 22f), 0) * Vector3.forward, 13.5f, 18f, false, Color.red, 0.55f, false, false, false, 0f, 2.8f, 3);

            SpawnEnemy(GetValidSpawnPos(player.transform.position, 12f), EnemyType.Golem);
            SpawnEnemy(GetValidSpawnPos(player.transform.position, 12f), EnemyType.Cascanueces);
            PlaySound("Poder");
        }

        // FASE 3 (FURIA FINAL) al 25% de vida
        if (!b.phase3 && b.hp <= b.maxHp * 0.25f)
        {
            b.phase3 = true;
            AddCameraShake(0.75f, 0.65f);
            SpawnShockwave(b.obj.transform.position, Color.red, 34f, 0.65f);
            SpawnShockwave(b.obj.transform.position, Color.yellow, 22f, 0.5f);
            SpawnBurstParticles(b.obj.transform.position + Vector3.up * 2.4f, Color.yellow, 55, 13f, 0.5f, 0.8f);
            if (b.phase2Aura != null) CreateHollowRing(b.phase2Aura.transform, 3.65f, 0.12f, new Color(1f, 0.82f, 0.15f, 0.9f), 0.05f);

            for (int i = 0; i < 28; i++)
                SpawnBullet(b.obj.transform.position + Vector3.up * 2.0f, Quaternion.Euler(0, i * (360f / 28f), 0) * Vector3.forward, 15.5f, 20f, false, new Color(1f, 0.12f, 0.25f), 0.58f, false, false, false, 0f, 3.0f, 3);

            SpawnEnemy(GetValidSpawnPos(player.transform.position, 12f), EnemyType.MunecoExplosivo);
            SpawnEnemy(GetValidSpawnPos(player.transform.position, 12f), EnemyType.Golem);
            PlaySound("Poder");
        }

        if (b.isTelegraphing)
        {
            b.stateTimer -= Time.deltaTime;
            b.obj.transform.LookAt(new Vector3(player.transform.position.x, 0f, player.transform.position.z));
            if (b.stateTimer <= 0)
            {
                b.isTelegraphing = false;
                b.isCharging = true;
                b.stateTimer = b.phase3 ? 0.82f : 0.74f;
                b.chargeDir = toPlayer.normalized;
                AddCameraShake(0.28f, 0.25f);
                if (b.telegraphRing != null) { Destroy(b.telegraphRing); b.telegraphRing = null; }
            }
            return;
        }

        if (b.isCharging)
        {
            b.stateTimer -= Time.deltaTime;
            float chargeSpd = b.phase3 ? 26f : (b.phase2 ? 23f : 19f);
            b.obj.transform.position += b.chargeDir * chargeSpd * Time.deltaTime;
            if (Random.value < (b.phase3 ? 0.38f : 0.28f))
                SpawnBullet(b.obj.transform.position + Vector3.up * 1.6f, Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward, 10.5f, 15f, false, Color.magenta, 0.46f, false, false, false, 0f, 2.6f, 3);

            if (b.stateTimer <= 0)
            {
                b.isCharging = false;
                b.nextShoot = Time.time + (b.phase3 ? 0.55f : (b.phase2 ? 0.75f : 1.15f));
            }
            return;
        }

        if (dist > 0.1f) b.obj.transform.LookAt(new Vector3(player.transform.position.x, 0f, player.transform.position.z));
        if (dist > 5.5f) b.obj.transform.position += toPlayer.normalized * b.speed * speedMult * Time.deltaTime;

        if (Time.time >= b.nextShoot)
        {
            b.attackStep = (b.attackStep + 1) % 5;
            b.shootRecoil = 1.0f;
            Vector3 origin = b.obj.transform.position + new Vector3(0, 2.2f, 0);
            Vector3 dir = toPlayer.normalized;

            if (b.attackStep == 0) // Anillo espiral
            {
                int count = b.phase3 ? 22 : (b.phase2 ? 18 : 14);
                float offset = Time.time * 45f;
                for (int i = 0; i < count; i++)
                    SpawnBullet(origin, Quaternion.Euler(0, offset + i * (360f / count), 0) * Vector3.forward, b.phase3 ? 15.5f : (b.phase2 ? 13.5f : 11.5f), 18f, false, new Color(1f, 0.2f, 0.5f), 0.55f, false, false, false, 0f, 2.8f, 3);
                b.nextShoot = Time.time + (b.phase3 ? 0.72f : (b.phase2 ? 0.92f : 1.35f));
            }
            else if (b.attackStep == 1) // Abanico rápido dirigido
            {
                int half = b.phase3 ? 4 : (b.phase2 ? 3 : 2);
                for (int i = -half; i <= half; i++)
                    SpawnBullet(origin, Quaternion.Euler(0, i * 10f, 0) * dir, b.phase3 ? 19f : (b.phase2 ? 17.5f : 15f), 20f, false, Color.cyan, 0.52f, false, false, false, 0f, 2.8f, 3);
                b.nextShoot = Time.time + (b.phase3 ? 0.65f : (b.phase2 ? 0.85f : 1.25f));
            }
            else if (b.attackStep == 2) // Embestida telegrafiada
            {
                b.isTelegraphing = true;
                b.stateTimer = b.phase3 ? 0.45f : (b.phase2 ? 0.52f : 0.7f);
                b.telegraphRing = CreateHollowRing(b.obj.transform, 3.35f, 0.22f, Color.red, 0.12f);
            }
            else if (b.attackStep == 3) // Doble ráfaga cruzada
            {
                int count = b.phase3 ? 16 : 12;
                for (int i = 0; i < count; i++)
                {
                    float ang = i * (360f / count);
                    SpawnBullet(origin, Quaternion.Euler(0, ang, 0) * Vector3.forward, 14.5f, 18f, false, Color.yellow, 0.50f, false, false, false, 0f, 2.8f, 3);
                    if (b.phase2)
                        SpawnBullet(origin, Quaternion.Euler(0, ang + (180f / count), 0) * Vector3.forward, 10.5f, 16f, false, new Color(1f, 0.45f, 0.1f), 0.46f, false, false, false, 0f, 3.0f, 3);
                }
                b.nextShoot = Time.time + (b.phase3 ? 0.78f : 1.15f);
            }
            else // Invocación de refuerzos o lluvia de energía
            {
                int maxMinions = b.phase3 ? 6 : (b.phase2 ? 5 : 3);
                if (enemies.Count < maxMinions)
                {
                    Vector3 mPos = GetValidSpawnPos(player.transform.position, 11f);
                    SpawnEnemy(mPos, b.phase2 ? EnemyType.MunecoExplosivo : EnemyType.Duende);
                    SpawnShockwave(mPos, Color.magenta, 6f, 0.35f);
                }
                else
                {
                    for (int i = 0; i < 16; i++)
                        SpawnBullet(origin, Quaternion.Euler(0, i * (360f / 16f), 0) * Vector3.forward, 15f, 19f, false, Color.yellow, 0.52f, false, false, false, 0f, 2.8f, 3);
                }
                b.nextShoot = Time.time + (b.phase3 ? 0.8f : (b.phase2 ? 1.0f : 1.45f));
            }
        }
    }

    void OnEnemyKilled(EnemyData e)
    {
        Vector3 deathPos = e.obj.transform.position;
        if (Time.time >= ultiActiveEndTime)
            ultiCharge = Mathf.Min(100f, ultiCharge + (e.isBoss ? 100f : 5.5f));
        PlaySound("MuerteEnemigo");
        SpawnShockwave(deathPos, e.isBoss ? Color.yellow : Color.white, e.isBoss ? 22f : 5f, 0.35f);
        SpawnBurstParticles(deathPos + Vector3.up * (e.visualHeight * 0.5f), e.isBoss ? Color.yellow : new Color(1f, 0.5f, 0.2f), e.isBoss ? 60 : 18, e.isBoss ? 12f : 6.5f, e.isBoss ? 0.45f : 0.26f, 0.6f);
        if (e.isBoss) AddCameraShake(0.65f, 0.6f);

        if (e.type == EnemyType.MunecoExplosivo)
        {
            for (int k = 0; k < 8; k++)
                SpawnBullet(deathPos + Vector3.up * 1.0f, Quaternion.Euler(0, k * 45f, 0) * Vector3.forward, 11f, 14f, false, Color.magenta, 0.45f, false, false, false, 0f, 2.5f, 3);
        }

        int energyOrbs = e.isBoss ? 8 : (Random.value < 0.75f ? Random.Range(1, 3) : 0);
        for (int k = 0; k < energyOrbs; k++)
        {
            Vector3 offset = new Vector3(Random.Range(-1.1f, 1.1f), 0f, Random.Range(-1.1f, 1.1f));
            SpawnPickup(deathPos + offset, false, 14f);
        }

        if (Random.value < 0.22f)
            SpawnPickup(deathPos, true, 24f);

        Destroy(e.obj);
    }

    // =========================================================================
    // FIN DE NIVEL: PORTAL + ARMA NUEVA + CURA GRANDE (CORAZÓN 3D LIMPIO)
    // =========================================================================
    void SpawnEndOfLevelObjects()
    {
        Vector3 portalPos = GetValidSpawnPos(player.transform.position, 16f);
        portalPos.y = 0.25f;

        GameObject customPortal = Resources.Load<GameObject>("Modelos/Portal");
        portal = new GameObject("PortalMagico");
        portal.transform.position = portalPos;
        portal.transform.parent = levelContainer.transform;

        if (customPortal != null)
        {
            CreateNormalizedChild(portal.transform, Instantiate(customPortal), 3.2f);
            CreateHollowRing(portal.transform, 1.85f, 0.12f, new Color(0.2f, 0.9f, 1f, 0.95f), 0.04f);
        }
        else
        {
            AddPart(portal, PrimitiveType.Cylinder, Vector3.zero, new Vector3(3.4f, 0.18f, 3.4f), new Color(0.1f, 0.75f, 1f), true, 2.5f);
            AddPart(portal, PrimitiveType.Cylinder, new Vector3(0, 0.15f, 0), new Vector3(2.2f, 0.2f, 2.2f), Color.white, true, 3.0f);
        }
        CreateLightBeam(portal.transform, new Color(0.2f, 0.85f, 1f, 0.24f), 1.4f, 4.4f);
        Light pl = portal.AddComponent<Light>();
        pl.type = LightType.Point;
        pl.color = Color.cyan;
        pl.range = 15f;
        pl.intensity = 5.0f;
        PlaySound("Portal");

        Vector3 healPos = GetValidSpawnPos(portalPos, 11f);
        healPos.y = 0.45f;
        healDropObj = new GameObject("CuraGrande");
        healDropObj.transform.position = healPos;
        healDropObj.transform.parent = levelContainer.transform;

        BuildCleanHeartVisual(healDropObj.transform, 1.5f);
        CreateHollowRing(healDropObj.transform, 1.15f, 0.08f, new Color(1f, 0.35f, 0.45f, 0.9f), -0.36f);
        Light hl = healDropObj.AddComponent<Light>();
        hl.type = LightType.Point;
        hl.color = new Color(1f, 0.35f, 0.45f);
        hl.range = 11f;
        hl.intensity = 4.2f;

        if (currentLevel == 1 || currentLevel == 2)
        {
            weaponDropIndex = currentLevel;
            Vector3 wPos = GetValidSpawnPos(portalPos, 12f);
            wPos.y = 1.0f;

            weaponDropObj = new GameObject("ArmaDrop_" + weaponDropIndex);
            weaponDropObj.transform.position = wPos;
            weaponDropObj.transform.parent = levelContainer.transform;

            GameObject wVisual = BuildWeaponModel(weaponDropIndex);
            wVisual.transform.parent = weaponDropObj.transform;
            wVisual.transform.localPosition = Vector3.zero;
            wVisual.transform.localScale = Vector3.one * 1.45f;

            Color beamCol = (weaponDropIndex == 1) ? new Color(1f, 0.72f, 0.12f, 0.26f) : new Color(0.75f, 0.2f, 1f, 0.28f);
            CreateLightBeam(weaponDropObj.transform, beamCol, 1.0f, 4.0f);
            Light wl = weaponDropObj.AddComponent<Light>();
            wl.type = LightType.Point;
            wl.color = (weaponDropIndex == 1) ? new Color(1f, 0.75f, 0.15f) : Color.magenta;
            wl.range = 12f;
            wl.intensity = 4.5f;
        }
    }

    void CreateLightBeam(Transform parent, Color col, float width, float height)
    {
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.transform.parent = parent;
        beam.transform.localPosition = new Vector3(0, height * 0.9f, 0);
        beam.transform.localScale = new Vector3(width, height, width);
        Destroy(beam.GetComponent<Collider>());
        Material bMat = new Material(sharedSpriteMat);
        bMat.color = col;
        beam.GetComponent<Renderer>().material = bMat;
    }

    // =========================================================================
    // PROYECTILES, PICKUPS CON IMÁN Y PORTAL
    // =========================================================================
    void SpawnBullet(Vector3 pos, Vector3 dir, float speed, float dmg, bool isPlayer, Color col, float size, bool piercing, bool slows, bool ignoreTrees, float knockback, float life = 2.8f, int visualStyle = 0)
    {
        string bulletPath = "Modelos/Bala_Enemigo";
        if (isPlayer)
        {
            if (piercing) bulletPath = "Modelos/Bala_2";
            else if (knockback > 0f) bulletPath = "Modelos/Bala_1";
            else bulletPath = "Modelos/Bala_0";
        }

        GameObject custom = Resources.Load<GameObject>(bulletPath);
        GameObject b = new GameObject("Bullet");
        Transform spinPart = null;

        if (custom != null)
        {
            GameObject cInst = Instantiate(custom, b.transform);
            CleanImportedComponents(cInst);
            cInst.transform.localPosition = Vector3.zero;
            cInst.transform.localScale = custom.transform.localScale * (size * 2.2f);
        }
        else if (visualStyle == 0)
        {
            AddPart(b, PrimitiveType.Capsule, Vector3.zero, new Vector3(size * 0.55f, size * 1.45f, size * 0.55f), col, true, 3.2f);
            b.transform.GetChild(0).localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPart(b, PrimitiveType.Capsule, Vector3.zero, new Vector3(size * 0.28f, size * 1.2f, size * 0.28f), Color.white, true, 4.2f);
            b.transform.GetChild(1).localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        else if (visualStyle == 1)
        {
            AddPart(b, PrimitiveType.Sphere, Vector3.zero, new Vector3(size * 0.85f, size * 0.85f, size * 1.45f), col, true, 3.5f);
            AddPart(b, PrimitiveType.Sphere, Vector3.zero, Vector3.one * (size * 0.45f), Color.yellow, true, 4.5f);
        }
        else if (visualStyle == 2 || visualStyle == 4)
        {
            AddPart(b, PrimitiveType.Sphere, Vector3.zero, Vector3.one * (size * 0.9f), col, true, 3.6f);
            AddPart(b, PrimitiveType.Sphere, Vector3.zero, Vector3.one * (size * 0.48f), Color.white, true, 4.8f);
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ring.transform.parent = b.transform;
            ring.transform.localPosition = Vector3.zero;
            ring.transform.localScale = new Vector3(size * 1.45f, size * 0.16f, size * 1.45f);
            Destroy(ring.GetComponent<Collider>());
            SetColor(ring, visualStyle == 4 ? Color.white : Color.magenta, true, 3.5f);
            spinPart = ring.transform;
        }
        else
        {
            AddPart(b, PrimitiveType.Sphere, Vector3.zero, Vector3.one * size, col, true, 3.2f);
            AddPart(b, PrimitiveType.Sphere, Vector3.zero, Vector3.one * (size * 0.48f), Color.white, true, 3.8f);
        }

        b.transform.position = pos;
        if (dir.sqrMagnitude > 0.001f) b.transform.forward = dir.normalized;
        b.transform.parent = levelContainer.transform;

        TrailRenderer tr = b.AddComponent<TrailRenderer>();
        tr.time = (visualStyle == 2 || visualStyle == 4) ? 0.24f : (isPlayer ? 0.14f : 0.18f);
        tr.startWidth = size * ((visualStyle == 2 || visualStyle == 4) ? 0.95f : 0.72f);
        tr.endWidth = 0.02f;
        tr.material = sharedSpriteMat;
        tr.startColor = new Color(col.r, col.g, col.b, 0.95f);
        tr.endColor = new Color(col.r, col.g, col.b, 0f);

        bullets.Add(new BulletData
        {
            obj = b,
            spinPart = spinPart,
            dir = dir.normalized,
            col = col,
            speed = speed,
            damage = dmg,
            lifeTime = life,
            radius = size * 0.68f,
            isPlayerBullet = isPlayer,
            piercing = piercing,
            slows = slows,
            ignoreTrees = ignoreTrees,
            knockback = knockback
        });
    }

    void UpdateBullets()
    {
        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            BulletData b = bullets[i];
            b.obj.transform.position += b.dir * b.speed * Time.deltaTime;
            if (b.spinPart != null) b.spinPart.Rotate(240f * Time.deltaTime, 480f * Time.deltaTime, 180f * Time.deltaTime);
            b.lifeTime -= Time.deltaTime;

            bool destroyBullet = b.lifeTime <= 0 || Mathf.Abs(b.obj.transform.position.x) > arenaSize - 0.5f || Mathf.Abs(b.obj.transform.position.z) > arenaSize - 0.5f;
            bool hitSomething = false;

            if (!destroyBullet && !b.ignoreTrees)
            {
                foreach (var o in obstacles)
                {
                    if (!o.blocksBullets) continue;
                    if (Vector2.Distance(new Vector2(b.obj.transform.position.x, b.obj.transform.position.z), new Vector2(o.pos.x, o.pos.z)) < o.radius)
                    {
                        destroyBullet = true;
                        hitSomething = true;
                        break;
                    }
                }
            }

            if (!destroyBullet && b.isPlayerBullet)
            {
                foreach (var e in enemies)
                {
                    if (b.hitEnemies.Contains(e)) continue;
                    float dist2D = Vector2.Distance(new Vector2(b.obj.transform.position.x, b.obj.transform.position.z), new Vector2(e.obj.transform.position.x, e.obj.transform.position.z));
                    if (dist2D < e.radius + b.radius)
                    {
                        e.hp -= b.damage;
                        e.revealUntil = Time.time + 1.5f;
                        e.hitFlashTimer = 0.11f;
                        if (Time.time >= ultiActiveEndTime)
                            ultiCharge = Mathf.Min(100f, ultiCharge + 0.65f);
                        if (b.slows) e.slowEndTime = Time.time + 3.0f;
                        if (b.knockback > 0f && !e.isBoss)
                            e.obj.transform.position += b.dir * b.knockback * 0.35f;

                        SpawnBurstParticles(b.obj.transform.position, b.col, b.piercing ? 10 : 6, 6.5f, 0.22f, 0.26f);
                        b.hitEnemies.Add(e);
                        if (!b.piercing) { destroyBullet = true; break; }
                    }
                }
            }
            else if (!destroyBullet && !b.isPlayerBullet)
            {
                float dist2D = Vector2.Distance(new Vector2(b.obj.transform.position.x, b.obj.transform.position.z), new Vector2(player.transform.position.x, player.transform.position.z));
                if (dist2D < 0.85f + b.radius)
                {
                    if (Time.time >= invulnEndTime) DamagePlayer(b.damage);
                    hitSomething = true;
                    destroyBullet = true;
                }
            }

            if (destroyBullet)
            {
                if (hitSomething) SpawnBurstParticles(b.obj.transform.position, b.col, 6, 5f, 0.18f, 0.22f);
                Destroy(b.obj);
                bullets.RemoveAt(i);
            }
        }
    }

    void DamagePlayer(float amount)
    {
        lastDamageTime = Time.time;
        playerHitFlashTimer = 0.16f;
        AddCameraShake(0.28f, 0.22f);
        PlaySound("DanioJugador");
        SpawnBurstParticles(player.transform.position + Vector3.up, Color.red, 10, 6f, 0.24f, 0.3f);

        if (playerShield > 0)
        {
            float absorbed = Mathf.Min(playerShield, amount);
            playerShield -= absorbed;
            amount -= absorbed;
        }
        if (amount > 0) playerHP -= amount;

        if (playerHP <= 0)
        {
            playerHP = 0;
            currentState = GameState.GameOver;
            targetBgmVolume = 0.04f;
            PlaySound("Derrota");
        }
    }

    void SpawnPickup(Vector3 pos, bool isHealth, float amount)
    {
        GameObject p = new GameObject(isHealth ? "HeartPickup" : "EnergyOrb");
        p.transform.position = new Vector3(pos.x, 0.45f, pos.z);
        p.transform.parent = levelContainer.transform;

        if (isHealth)
        {
            // Corazones pequeños y discretos al caer de monstruos
            BuildCleanHeartVisual(p.transform, 0.48f);
        }
        else
        {
            AddPart(p, PrimitiveType.Sphere, new Vector3(0, 0.25f, 0), Vector3.one * 0.44f, new Color(0.15f, 0.88f, 1f), true, 3.2f);
            AddPart(p, PrimitiveType.Sphere, new Vector3(0, 0.25f, 0), Vector3.one * 0.22f, Color.white, true, 4.2f);
        }

        pickups.Add(new PickupData { obj = p, isHealth = isHealth, amount = amount });
    }

    void UpdatePickupsAndLevelDrops()
    {
        Vector3 pPos = player.transform.position;
        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            var pk = pickups[i];
            pk.obj.transform.Rotate(0, 125f * Time.deltaTime, 0);

            Vector3 cur = pk.obj.transform.position;
            float dist2D = Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(cur.x, cur.z));

            float magnetRange = pk.isHealth ? 4.2f : 8.5f;
            if (dist2D < magnetRange)
            {
                Vector3 target = new Vector3(pPos.x, 0.5f, pPos.z);
                float pullSpeed = pk.isHealth ? 10.5f : 15.5f;
                cur = Vector3.MoveTowards(cur, target, pullSpeed * Time.deltaTime);
            }
            cur.y = 0.45f + Mathf.Sin(Time.time * 4.5f + i) * 0.14f;
            pk.obj.transform.position = cur;

            SetRenderersActive(pk.obj, HasVisionOf(cur));

            if (dist2D < 1.55f)
            {
                if (pk.isHealth)
                {
                    playerHP = Mathf.Min(playerMaxHP, playerHP + pk.amount);
                    SpawnBurstParticles(cur, new Color(1f, 0.25f, 0.35f), 10, 4.5f, 0.22f, 0.3f);
                }
                else
                {
                    playerEnergy = Mathf.Min(playerMaxEnergy, playerEnergy + pk.amount);
                    if (Time.time >= ultiActiveEndTime) ultiCharge = Mathf.Min(100f, ultiCharge + 5f);
                    SpawnBurstParticles(cur, new Color(0.2f, 0.92f, 1f), 8, 4.5f, 0.20f, 0.28f);
                }
                PlaySound("Recoger");
                Destroy(pk.obj);
                pickups.RemoveAt(i);
            }
        }

        if (healDropObj != null)
        {
            healDropObj.transform.Rotate(0, 90f * Time.deltaTime, 0);
            Vector3 hpPos = healDropObj.transform.position;
            hpPos.y = 0.45f + Mathf.Sin(Time.time * 3.2f) * 0.14f;
            healDropObj.transform.position = hpPos;
            SetRenderersActive(healDropObj, HasVisionOf(hpPos));

            if (Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(hpPos.x, hpPos.z)) < 2.1f)
            {
                playerHP = playerMaxHP;
                playerShield = playerMaxShield;
                playerEnergy = playerMaxEnergy;
                SpawnShockwave(pPos, new Color(1f, 0.3f, 0.45f), 14f, 0.4f);
                SpawnBurstParticles(pPos + Vector3.up, new Color(1f, 0.35f, 0.5f), 24, 7f, 0.28f, 0.45f);
                PlaySound("Recoger");
                Destroy(healDropObj);
                healDropObj = null;
            }
        }

        if (weaponDropObj != null)
        {
            weaponDropObj.transform.Rotate(0, 110f * Time.deltaTime, 0);
            SetRenderersActive(weaponDropObj, HasVisionOf(weaponDropObj.transform.position));
            if (Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(weaponDropObj.transform.position.x, weaponDropObj.transform.position.z)) < 2.1f)
            {
                weaponUnlocked[weaponDropIndex] = true;
                weaponMag[weaponDropIndex] = weaponMagMax[weaponDropIndex];
                EquipWeapon(weaponDropIndex, true);
                SpawnShockwave(pPos, (weaponDropIndex == 1) ? Color.yellow : Color.magenta, 16f, 0.45f);
                SpawnBurstParticles(pPos + Vector3.up, (weaponDropIndex == 1) ? Color.yellow : Color.magenta, 25, 8f, 0.30f, 0.5f);
                PlaySound("Poder");
                Destroy(weaponDropObj);
                weaponDropObj = null;
            }
        }
    }

    void CheckPortal()
    {
        if (portal == null) return;
        portal.transform.Rotate(0, 55f * Time.deltaTime, 0);
        SetRenderersActive(portal, HasVisionOf(portal.transform.position));

        if (Vector2.Distance(new Vector2(player.transform.position.x, player.transform.position.z), new Vector2(portal.transform.position.x, portal.transform.position.z)) < 2.25f)
        {
            playerEnergy = Mathf.Min(playerMaxEnergy, playerEnergy + 75f);
            currentLevel++;
            BuildLevel(currentLevel);
        }
    }

    void EnsureIceShell(EnemyData e)
    {
        if (e.iceShell != null) return;

        GameObject iceRoot = new GameObject("IceCrystalPrison");
        iceRoot.transform.parent = e.obj.transform;
        iceRoot.transform.localPosition = Vector3.zero;

        CreateHollowRing(iceRoot.transform, e.radius * 1.15f, 0.11f, new Color(0.55f, 0.95f, 1f, 0.85f), 0.06f);

        Material crystalMat = new Material(sharedSpriteMat);
        crystalMat.color = new Color(0.45f, 0.92f, 1f, 0.36f);

        Material innerShardMat = new Material(sharedSpriteMat);
        innerShardMat.color = new Color(0.85f, 0.98f, 1f, 0.48f);

        int shardCount = e.isBoss ? 9 : 6;
        for (int i = 0; i < shardCount; i++)
        {
            float ang = (i / (float)shardCount) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
            float dist = e.radius * Random.Range(0.72f, 0.98f);
            float h = e.visualHeight * Random.Range(0.48f, 0.92f);
            float w = e.radius * Random.Range(0.24f, 0.36f);

            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.transform.parent = iceRoot.transform;
            shard.transform.localPosition = new Vector3(Mathf.Cos(ang) * dist, h * 0.42f, Mathf.Sin(ang) * dist);
            shard.transform.localScale = new Vector3(w, h, w);
            shard.transform.localRotation = Quaternion.Euler(Random.Range(-22f, 22f), ang * Mathf.Rad2Deg, Random.Range(-22f, 22f));
            Destroy(shard.GetComponent<Collider>());
            shard.GetComponent<Renderer>().material = (i % 2 == 0) ? crystalMat : innerShardMat;
        }

        GameObject mist = new GameObject("ColdMist");
        mist.transform.parent = iceRoot.transform;
        mist.transform.localPosition = new Vector3(0, e.visualHeight * 0.5f, 0);
        ParticleSystem ps = mist.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.45f);
        main.startColor = new Color(0.75f, 0.96f, 1f, 0.55f);
        var em = ps.emission;
        em.rateOverTime = 14f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = e.radius * 0.9f;
        mist.GetComponent<ParticleSystemRenderer>().material = softGlowMat;

        e.iceShell = iceRoot;
    }

    // =========================================================================
    // EFECTOS VISUALES, PARTÍCULAS Y CAMERA SHAKE
    // =========================================================================
    void SpawnMuzzleFlash(Vector3 pos, Color col, float size)
    {
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.transform.position = pos;
        flash.transform.localScale = Vector3.one * size;
        Destroy(flash.GetComponent<Collider>());
        SetColor(flash, Color.Lerp(col, Color.white, 0.5f), true, 4.5f);
        flash.transform.parent = levelContainer.transform;
        effects.Add(new EffectData { obj = flash, life = 0.055f, maxLife = 0.055f, expandSpeed = -size * 6f });
    }

    void SpawnBurstParticles(Vector3 pos, Color col, int count, float speed, float size, float life)
    {
        if (levelContainer == null) return;
        GameObject go = new GameObject("BurstFX");
        go.transform.position = pos;
        go.transform.parent = levelContainer.transform;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.3f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, col);
        main.gravityModifier = 0.35f;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.25f;

        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

        go.GetComponent<ParticleSystemRenderer>().material = softGlowMat;
        ps.Play();
        Destroy(go, life + 0.25f);
    }

    void SpawnShockwave(Vector3 pos, Color col, float expandSpeed, float duration)
    {
        GameObject ring = CreateHollowRing(levelContainer.transform, 0.7f, 0.22f, new Color(col.r, col.g, col.b, 0.85f), 0.15f);
        ring.transform.position = new Vector3(pos.x, 0.15f, pos.z);
        effects.Add(new EffectData { obj = ring, life = duration, maxLife = duration, expandSpeed = expandSpeed });
    }

    void UpdateEffects()
    {
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            var ef = effects[i];
            if (ef.obj == null) { effects.RemoveAt(i); continue; }
            ef.life -= Time.deltaTime;
            ef.obj.transform.localScale += new Vector3(ef.expandSpeed, 0, ef.expandSpeed) * Time.deltaTime;
            if (ef.life <= 0) { Destroy(ef.obj); effects.RemoveAt(i); }
        }
    }

    void ApplyHitFlash(Renderer[] rends, bool active, Color tint)
    {
        if (rends == null) return;
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] == null) continue;
            if (active)
            {
                hitMpb.SetColor("_BaseColor", tint);
                hitMpb.SetColor("_Color", tint);
                rends[i].SetPropertyBlock(hitMpb);
            }
            else
            {
                rends[i].SetPropertyBlock(null);
            }
        }
    }

    void AddCameraShake(float intensity, float duration)
    {
        shakeMagnitude = Mathf.Max(shakeMagnitude, intensity);
        shakeTimer = Mathf.Max(shakeTimer, duration);
    }

    Vector3 ResolveObstacles(Vector3 pos, float entityRadius)
    {
        foreach (var o in obstacles)
        {
            Vector2 p2 = new Vector2(pos.x, pos.z);
            Vector2 o2 = new Vector2(o.pos.x, o.pos.z);
            Vector2 diff = p2 - o2;
            float minDist = entityRadius + o.radius;
            if (diff.magnitude < minDist && diff.magnitude > 0.001f)
            {
                Vector2 pushed = o2 + diff.normalized * minDist;
                pos.x = pushed.x;
                pos.z = pushed.y;
            }
        }
        return pos;
    }

    void UpdateCamera()
    {
        if (Camera.main == null) return;
        float mx = Mathf.Clamp((Input.mousePosition.x / Screen.width - 0.5f) * 2f, -1f, 1f);
        float my = Mathf.Clamp((Input.mousePosition.y / Screen.height - 0.5f) * 2f, -1f, 1f);
        Vector3 mousePan = new Vector3(mx * 10.0f, 0f, my * 8.0f);

        Vector3 focusPoint = player.transform.position + mousePan;
        focusPoint.x = Mathf.Clamp(focusPoint.x, -arenaSize + 4f, arenaSize - 4f);
        focusPoint.z = Mathf.Clamp(focusPoint.z, -arenaSize + 4f, arenaSize - 4f);

        Vector3 targetPos = focusPoint + new Vector3(0, 14.8f, -11.6f);
        Vector3 smoothPos = Vector3.Lerp(Camera.main.transform.position, targetPos, 5.5f * Time.deltaTime);

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            smoothPos += Random.insideUnitSphere * shakeMagnitude;
            if (shakeTimer <= 0f) shakeMagnitude = 0f;
        }

        Camera.main.transform.position = smoothPos;
        Camera.main.transform.LookAt(focusPoint + Vector3.up * 0.8f);
    }

    // =========================================================================
    // INTERFAZ ELEGANTE + ENERGÍA + ÍCONOS 3D REALES + RECARGA MANUAL
    // =========================================================================
    void InitStyles()
    {
        if (titleStyle != null) return;

        Font elegantFont = Resources.Load<Font>("Fuentes/FuenteElegante");
        if (elegantFont == null)
            elegantFont = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Book Antiqua", "Times New Roman" }, 24);

        GUI.skin.font = elegantFont;
        GUI.skin.button.font = elegantFont;
        GUI.skin.button.fontStyle = FontStyle.Bold;
        GUI.skin.button.fontSize = 15;

        titleStyle = new GUIStyle(GUI.skin.label) { font = elegantFont, fontSize = 42, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        titleStyle.normal.textColor = Color.white;
        subStyle = new GUIStyle(GUI.skin.label) { font = elegantFont, fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        subStyle.normal.textColor = new Color(0.88f, 0.94f, 1f);
        hudBold = new GUIStyle(GUI.skin.label) { font = elegantFont, fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        hudBold.normal.textColor = Color.white;
        hudSmall = new GUIStyle(GUI.skin.label) { font = elegantFont, fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        hudSmall.normal.textColor = Color.white;
        hudTiny = new GUIStyle(GUI.skin.label) { font = elegantFont, fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        hudTiny.normal.textColor = Color.white;
        centerBold = new GUIStyle(GUI.skin.label) { font = elegantFont, fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        centerBold.normal.textColor = Color.white;
        bossStyle = new GUIStyle(GUI.skin.label) { font = elegantFont, fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        bossStyle.normal.textColor = Color.white;
        configTitleStyle = new GUIStyle(GUI.skin.label) { font = elegantFont, fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        configTitleStyle.normal.textColor = new Color(1f, 0.88f, 0.3f);
        configRowStyle = new GUIStyle(GUI.skin.label) { font = elegantFont, fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        configRowStyle.normal.textColor = Color.white;
    }

    void OnGUI()
    {
        InitStyles();

        if (currentState == GameState.Menu)
        {
            GUI.enabled = !showConfig;
            DrawMenuUI();
            GUI.enabled = true;
            if (showConfig) DrawConfigOverlay();
        }
        else if (currentState == GameState.Playing)
        {
            GUI.enabled = !isPaused;
            DrawEnemyHealthBars();
            DrawPlayerHUD();
            DrawWeaponIconsBar();
            DrawBossBar();
            DrawMinimap();

            if (!isPaused && GUI.Button(new Rect(Screen.width - 54, 182, 36, 32), "II"))
                TogglePause();

            GUI.enabled = true;
            if (isPaused)
            {
                if (showConfig) DrawConfigOverlay();
                else DrawPauseMenu();
            }
        }
        else
        {
            bool win = currentState == GameState.Victory;
            DrawPanel(new Rect(Screen.width / 2 - 230, Screen.height / 2 - 110, 460, 220), new Color(0.05f, 0.08f, 0.14f, 0.92f), win ? Color.yellow : Color.red);
            GUI.Label(new Rect(Screen.width / 2 - 220, Screen.height / 2 - 85, 440, 50), win ? "¡VICTORIA!" : "DERROTA", titleStyle);
            GUI.Label(new Rect(Screen.width / 2 - 220, Screen.height / 2 - 28, 440, 30), $"Nivel {currentLevel} / {MAX_LEVELS}", subStyle);

            if (GUI.Button(new Rect(Screen.width / 2 - 105, Screen.height / 2 + 25, 210, 50), "MENÚ"))
                EnterMenu();
        }
    }

    void DrawMenuUI()
    {
        DrawPanel(new Rect(Screen.width / 2 - 260, 18, 520, 74), new Color(0.04f, 0.06f, 0.13f, 0.84f), new Color(1f, 0.84f, 0.28f, 0.9f));
        GUI.color = new Color(0, 0, 0, 0.85f);
        GUI.Label(new Rect(Screen.width / 2 - 257, 23, 520, 64), "ChristmasKnight", titleStyle);
        GUI.color = new Color(1f, 0.94f, 0.72f);
        GUI.Label(new Rect(Screen.width / 2 - 260, 20, 520, 64), "ChristmasKnight", titleStyle);
        GUI.color = Color.white;

        float panelW = 540f;
        float panelH = 112f;
        float px = Screen.width / 2 - panelW / 2;
        float py = Screen.height - panelH - 22f;

        DrawPanel(new Rect(px, py, panelW, panelH), new Color(0.04f, 0.07f, 0.14f, 0.85f), new Color(0.45f, 0.75f, 1f, 0.6f));

        for (int i = 0; i < 3; i++)
        {
            GUI.color = (i == selectedHero) ? new Color(1f, 0.85f, 0.25f) : Color.white;
            if (GUI.Button(new Rect(px + 14 + i * 174, py + 12, 164, 34), heroNames[i]))
            {
                selectedHero = i;
                PlaySound("CambioArma");
            }
        }
        GUI.color = Color.white;

        GUI.color = new Color(0.22f, 0.92f, 0.35f);
        if (GUI.Button(new Rect(px + 14, py + 56, 250, 44), "JUGAR"))
            StartGame(selectedHero);

        GUI.color = new Color(0.75f, 0.88f, 1f);
        if (GUI.Button(new Rect(px + 274, py + 56, 125, 44), "CONFIG"))
            showConfig = true;

        GUI.color = new Color(0.95f, 0.35f, 0.35f);
        if (GUI.Button(new Rect(px + 409, py + 56, 117, 44), "SALIR"))
            Application.Quit();
        GUI.color = Color.white;
    }

    void DrawPauseMenu()
    {
        GUI.color = new Color(0, 0, 0, 0.55f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTex);
        GUI.color = Color.white;

        float w = 320f, h = 250f;
        Rect r = new Rect(Screen.width / 2 - w / 2, Screen.height / 2 - h / 2, w, h);
        DrawPanel(r, new Color(0.05f, 0.08f, 0.15f, 0.94f), new Color(1f, 0.85f, 0.25f, 0.85f));
        GUI.Label(new Rect(r.x, r.y + 16, r.width, 40), "PAUSA", configTitleStyle);

        if (GUI.Button(new Rect(r.x + 40, r.y + 70, 240, 42), "REANUDAR")) TogglePause();
        if (GUI.Button(new Rect(r.x + 40, r.y + 124, 240, 42), "CONFIG")) showConfig = true;
        if (GUI.Button(new Rect(r.x + 40, r.y + 178, 240, 42), "MENÚ PRINCIPAL")) EnterMenu();
    }

    void DrawConfigOverlay()
    {
        GUI.color = new Color(0, 0, 0, 0.72f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTex);
        GUI.color = Color.white;

        float w = 660f, h = 456f;
        Rect r = new Rect(Screen.width / 2 - w / 2, Screen.height / 2 - h / 2, w, h);
        DrawPanel(r, new Color(0.04f, 0.07f, 0.14f, 0.96f), new Color(1f, 0.84f, 0.3f, 0.85f));

        GUI.Label(new Rect(r.x, r.y + 16, r.width, 40), "CONFIGURACIÓN Y CONTROLES", configTitleStyle);

        string[] keys = {
            "W / A / S / D",
            "Mouse",
            "Clic Izquierdo",
            "R",
            "1 / 2 / 3 o Rueda",
            "Espacio / Clic Der.",
            "ESC",
            "Fin de Nivel"
        };
        string[] actions = {
            "Mover al personaje",
            "Mover cámara y apuntar",
            "Disparar (consume balas y energía)",
            "Recargar cargador manualmente (obligatorio al llegar a 0)",
            "Cambiar entre armas desbloqueadas",
            "Modo Saiyajin (al 100%: balas y energía infinitas)",
            "Pausar partida / Cerrar ventana",
            "Busca el Arma nueva y el Corazón antes del Portal"
        };

        for (int i = 0; i < keys.Length; i++)
        {
            float rowY = r.y + 66 + i * 33;
            GUI.color = new Color(1f, 0.86f, 0.35f);
            GUI.Label(new Rect(r.x + 28, rowY, 195, 28), keys[i], configRowStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 230, rowY, 405, 28), actions[i], configRowStyle);
        }

        GUI.color = new Color(0.8f, 0.92f, 1f);
        GUI.Label(new Rect(r.x + 28, r.y + 348, 150, 26), $"Volumen: {Mathf.RoundToInt(masterVolume * 100)}%", configRowStyle);
        GUI.color = Color.white;
        masterVolume = GUI.HorizontalSlider(new Rect(r.x + 185, r.y + 357, 440, 20), masterVolume, 0f, 1f);
        AudioListener.volume = masterVolume;

        if (GUI.Button(new Rect(r.x + r.width / 2 - 95, r.y + h - 56, 190, 40), "CERRAR"))
            showConfig = false;
    }

    void DrawPlayerHUD()
    {
        bool isSaiyan = Time.time < ultiActiveEndTime;
        Rect box = new Rect(16, 16, 268, 144);
        DrawPanel(box, new Color(0.05f, 0.07f, 0.13f, 0.84f), isSaiyan ? GetHeroPrimaryColor(selectedHero) : new Color(0.65f, 0.82f, 1f, 0.45f));

        GUI.Label(new Rect(26, 20, 155, 22), $"{heroNames[selectedHero]}  •  N{currentLevel}/{MAX_LEVELS}", hudSmall);
        for (int w = 1; w <= MAX_WAVES; w++)
        {
            GUI.color = (w <= currentWave) ? new Color(1f, 0.82f, 0.2f) : new Color(0.3f, 0.35f, 0.45f, 0.7f);
            GUI.DrawTexture(new Rect(212 + (w - 1) * 18, 26, 11, 11), whiteTex);
        }
        GUI.color = Color.white;

        DrawStyledBar(new Rect(26, 46, 248, 21), playerHP / playerMaxHP, new Color(0.88f, 0.16f, 0.2f), $"{Mathf.Ceil(playerHP)} / {playerMaxHP}");
        DrawStyledBar(new Rect(26, 72, 248, 18), playerShield / playerMaxShield, new Color(0.35f, 0.52f, 0.92f), $"{Mathf.Ceil(playerShield)} / {playerMaxShield}");

        Color energyCol = (noEnergyFlashTimer > 0f)
            ? Color.Lerp(new Color(0.12f, 0.82f, 1f), Color.red, Mathf.PingPong(Time.time * 18f, 1f))
            : (isSaiyan ? new Color(0.45f, 1f, 1f) : new Color(0.12f, 0.82f, 1f));
        DrawStyledBar(new Rect(26, 95, 248, 18), playerEnergy / playerMaxEnergy, energyCol, isSaiyan ? "ENERGÍA ∞" : $"{Mathf.Floor(playerEnergy)} / {playerMaxEnergy}");

        float ultiPct = isSaiyan ? Mathf.Clamp01((ultiActiveEndTime - Time.time) / 6.5f) : (ultiCharge / 100f);
        Color ultiCol = isSaiyan
            ? Color.Lerp(GetHeroPrimaryColor(selectedHero), Color.white, Mathf.PingPong(Time.time * 8f, 0.55f))
            : (ultiCharge >= 100f ? Color.Lerp(GetHeroPrimaryColor(selectedHero), Color.white, Mathf.PingPong(Time.time * 5f, 0.5f)) : new Color(0.85f, 0.6f, 0.1f));
        DrawStyledBar(new Rect(26, 118, 248, 18), ultiPct, ultiCol, isSaiyan ? "PODER ACTIVO" : (ultiCharge >= 100f ? "ESPACIO: ULTI" : ""));
    }

    void DrawWeaponIconsBar()
    {
        bool isSaiyan = Time.time < ultiActiveEndTime;
        float slotSize = 72f, gap = 14f;
        float totalW = slotSize * 3 + gap * 2;
        float startX = Screen.width / 2 - totalW / 2;
        float y = Screen.height - slotSize - 16f;

        if (isReloading)
        {
            float pct = Mathf.Clamp01((Time.time - reloadStartTime) / Mathf.Max(0.1f, reloadEndTime - reloadStartTime));
            DrawStyledBar(new Rect(startX, y - 24f, totalW, 18f), pct, new Color(1f, 0.82f, 0.18f), "RECARGANDO...");
        }
        else if (!isSaiyan && (emptyMagFlashTimer > 0f || weaponMag[currentWeapon] <= 0))
        {
            Color warnCol = Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(1f, 0.35f, 0.35f), Mathf.PingPong(Time.time * 8f, 1f));
            DrawShadowLabel(new Rect(startX - 20f, y - 26f, totalW + 40f, 22f), "¡SIN BALAS! PRESIONA [R]", hudBold, warnCol);
        }
        else if (noEnergyFlashTimer > 0f)
        {
            DrawShadowLabel(new Rect(startX, y - 26f, totalW, 22f), "¡SIN ENERGÍA! USA ARMA 1", hudBold, new Color(1f, 0.45f, 0.45f));
        }

        for (int i = 0; i < 3; i++)
        {
            Rect r = new Rect(startX + i * (slotSize + gap), y, slotSize, slotSize);
            bool unlocked = weaponUnlocked[i];
            bool active = unlocked && (i == currentWeapon);

            Color border = active ? new Color(1f, 0.88f, 0.22f, 1f) : (unlocked ? new Color(0.55f, 0.7f, 0.85f, 0.65f) : new Color(0.25f, 0.28f, 0.35f, 0.45f));
            Color bg = active ? new Color(0.16f, 0.22f, 0.34f, 0.92f) : (unlocked ? new Color(0.06f, 0.08f, 0.14f, 0.82f) : new Color(0.03f, 0.04f, 0.07f, 0.65f));
            DrawPanel(r, bg, border);

            if (!unlocked)
            {
                GUI.color = new Color(0.45f, 0.48f, 0.55f, 0.6f);
                GUI.DrawTexture(new Rect(r.x + 28, r.y + 32, 16, 15), whiteTex);
                GUI.DrawTexture(new Rect(r.x + 31, r.y + 24, 10, 8), whiteTex);
                GUI.color = Color.white;
                continue;
            }

            if (weaponIcons[i] != null)
            {
                GUI.color = active ? Color.white : new Color(0.82f, 0.85f, 0.9f, 0.92f);
                GUI.DrawTexture(new Rect(r.x + 6, r.y + 8, r.width - 12, r.height - 20), weaponIcons[i], ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }

            DrawShadowLabel(new Rect(r.x + 3, r.y + 1, 18, 16), (i + 1).ToString(), hudTiny, new Color(0.85f, 0.92f, 1f));

            string costText = isSaiyan ? "∞" : weaponEnergyCost[i].ToString();
            Color costCol = isSaiyan ? new Color(1f, 0.9f, 0.3f) : (weaponEnergyCost[i] == 0 ? new Color(0.45f, 1f, 0.55f) : new Color(0.3f, 0.92f, 1f));
            DrawShadowLabel(new Rect(r.x + r.width - 24, r.y + 1, 22, 16), costText, hudTiny, costCol);

            string ammoText = isSaiyan ? "∞" : $"{weaponMag[i]}/{weaponMagMax[i]}";
            Color ammoCol = isSaiyan ? new Color(1f, 0.92f, 0.35f) : (weaponMag[i] == 0 ? new Color(1f, 0.35f, 0.35f) : Color.white);
            DrawShadowLabel(new Rect(r.x + 2, r.y + r.height - 17, r.width - 4, 16), ammoText, hudTiny, ammoCol);
        }
    }

    void DrawBossBar()
    {
        if (currentLevel != MAX_LEVELS) return;
        EnemyData boss = enemies.Find(e => e.isBoss);
        if (boss == null) return;

        float w = 440f;
        Rect bg = new Rect(Screen.width / 2 - w / 2, 16, w, 54);
        Color borderCol = boss.phase3
            ? Color.Lerp(Color.red, Color.yellow, Mathf.PingPong(Time.time * 8f, 1f))
            : (boss.phase2 ? Color.red : new Color(1f, 0.75f, 0.2f));
        Color barCol = boss.phase3 ? new Color(1f, 0.08f, 0.12f) : (boss.phase2 ? new Color(0.95f, 0.28f, 0.12f) : new Color(0.75f, 0.12f, 0.85f));

        DrawPanel(bg, new Color(0.1f, 0.03f, 0.06f, 0.88f), borderCol);
        GUI.Label(new Rect(bg.x, bg.y + 3, bg.width, 24), bossNames[selectedHero], bossStyle);
        DrawStyledBar(new Rect(bg.x + 14, bg.y + 28, bg.width - 28, 18), boss.hp / boss.maxHp, barCol, $"{Mathf.Ceil(boss.hp)} / {boss.maxHp}");
    }

    void DrawEnemyHealthBars()
    {
        if (Camera.main == null) return;
        foreach (var e in enemies)
        {
            if (e.isBoss || !e.visibleInFog || e.hp >= e.maxHp) continue;
            Vector3 sp = Camera.main.WorldToScreenPoint(e.obj.transform.position + new Vector3(0, e.visualHeight + 0.5f, 0));
            if (sp.z <= 0) continue;
            DrawStyledBar(new Rect(sp.x - 28f, Screen.height - sp.y, 56, 8), e.hp / e.maxHp, new Color(0.95f, 0.2f, 0.2f), "");
        }
    }

    void DrawMinimap()
    {
        float mapSize = 154f;
        float margin = 18f;
        Rect mapRect = new Rect(Screen.width - mapSize - margin, margin, mapSize, mapSize);
        bool visionBoost = Time.time < visionBoostEndTime;

        DrawPanel(mapRect, visionBoost ? new Color(0.08f, 0.14f, 0.22f, 0.85f) : new Color(0.02f, 0.04f, 0.08f, 0.86f), visionBoost ? Color.yellow : new Color(0.55f, 0.8f, 1f, 0.55f));

        foreach (var o in obstacles)
            DrawMapDot(mapRect, o.pos, new Color(0.14f, 0.32f, 0.18f, 0.65f), 4f);

        foreach (var e in enemies)
        {
            if (e.visibleInFog || visionBoost)
                DrawMapDot(mapRect, e.obj.transform.position, e.isBoss ? Color.magenta : Color.red, e.isBoss ? 11f : 6f);
        }

        if (healDropObj != null && (HasVisionOf(healDropObj.transform.position) || visionBoost))
            DrawMapDot(mapRect, healDropObj.transform.position, new Color(1f, 0.3f, 0.45f), 8f);

        if (weaponDropObj != null && (HasVisionOf(weaponDropObj.transform.position) || visionBoost))
            DrawMapDot(mapRect, weaponDropObj.transform.position, Color.yellow, 9f);

        if (portal != null && (HasVisionOf(portal.transform.position) || visionBoost))
            DrawMapDot(mapRect, portal.transform.position, Color.cyan, 10f);

        DrawMapDot(mapRect, player.transform.position, new Color(0.3f, 1f, 0.45f), 8f);
        GUI.color = Color.white;
    }

    void DrawMapDot(Rect mapRect, Vector3 worldPos, Color col, float size)
    {
        float nx = Mathf.Clamp01((worldPos.x + arenaSize) / (arenaSize * 2f));
        float nz = Mathf.Clamp01(1f - ((worldPos.z + arenaSize) / (arenaSize * 2f)));
        float px = mapRect.x + nx * mapRect.width - size / 2f;
        float py = mapRect.y + nz * mapRect.height - size / 2f;
        GUI.color = col;
        GUI.DrawTexture(new Rect(px, py, size, size), whiteTex);
    }

    void DrawPanel(Rect r, Color bg, Color border)
    {
        GUI.color = border;
        GUI.DrawTexture(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), whiteTex);
        GUI.color = bg;
        GUI.DrawTexture(r, whiteTex);
        GUI.color = Color.white;
    }

    void DrawShadowLabel(Rect r, string text, GUIStyle style, Color col)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.88f);
        GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
        GUI.color = col;
        GUI.Label(r, text, style);
        GUI.color = Color.white;
    }

    void DrawStyledBar(Rect r, float pct, Color fillCol, string label)
    {
        pct = Mathf.Clamp01(pct);
        GUI.color = new Color(0.05f, 0.05f, 0.08f, 0.9f);
        GUI.DrawTexture(r, whiteTex);

        if (pct > 0.001f)
        {
            GUI.color = fillCol;
            GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, (r.width - 4) * pct, r.height - 4), whiteTex);
            GUI.color = new Color(1f, 1f, 1f, 0.22f);
            GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, (r.width - 4) * pct, (r.height - 4) * 0.4f), whiteTex);
        }

        GUI.color = Color.white;
        if (!string.IsNullOrEmpty(label))
            DrawShadowLabel(r, label, hudBold, Color.white);
    }

    // =========================================================================
    // UTILIDADES Y MEZCLA ESTRATÉGICA DE AUDIO
    // =========================================================================
    void AddPart(GameObject parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Color col, bool emissive = false, float intensity = 1.5f)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.transform.parent = parent.transform;
        part.transform.localPosition = localPos;
        part.transform.localScale = scale;
        Destroy(part.GetComponent<Collider>());
        SetColor(part, col, emissive, intensity);
    }

    Material baseLitMat;
    void SetColor(GameObject obj, Color col, bool emissive = false, float emissionIntensity = 1.5f)
    {
        Renderer r = obj.GetComponent<Renderer>();
        if (r == null) return;
        if (baseLitMat == null)
        {
            GameObject refModel = Resources.Load<GameObject>("Modelos/Suelo");
            if (refModel != null && refModel.GetComponentInChildren<Renderer>() != null)
                baseLitMat = refModel.GetComponentInChildren<Renderer>().sharedMaterial;
        }
        if (baseLitMat != null) r.sharedMaterial = baseLitMat;
        Material m = r.material;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        m.color = col;
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", col * emissionIntensity);
        }
    }

    GameObject LoadOrPrimitive(string resourcePath, PrimitiveType fallback, Vector3 scale, Color col)
    {
        GameObject prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab != null)
        {
            GameObject inst = Instantiate(prefab);
            CleanImportedComponents(inst);
            return inst;
        }
        GameObject obj = GameObject.CreatePrimitive(fallback);
        obj.transform.localScale = scale;
        SetColor(obj, col);
        return obj;
    }

    void PlaySound(string clipName)
    {
        switch (clipName)
        {
            case "Disparo": PlaySoundCustom(clipName, 0.36f, 0.94f, 1.07f, 0.05f); break;
            case "DisparoEscopeta": PlaySoundCustom(clipName, 0.54f, 0.92f, 1.04f, 0.08f); break;
            case "DisparoMagico": PlaySoundCustom(clipName, 0.44f, 0.95f, 1.08f, 0.06f); break;
            case "MuerteEnemigo": PlaySoundCustom(clipName, 0.46f, 0.88f, 1.12f, 0.07f); break;
            case "DanioJugador": PlaySoundCustom(clipName, 0.62f, 0.95f, 1.05f, 0.14f); break;
            case "Recoger": PlaySoundCustom(clipName, 0.34f, 1.00f, 1.16f, 0.06f); break;
            case "CambioArma": PlaySoundCustom(clipName, 0.42f, 0.97f, 1.04f, 0.08f); break;
            case "Poder": PlaySoundCustom(clipName, 0.72f, 0.98f, 1.02f, 0.20f); break;
            case "Portal": PlaySoundCustom(clipName, 0.60f, 1.00f, 1.00f, 0.25f); break;
            case "Victoria": PlaySoundCustom(clipName, 0.76f, 1.00f, 1.00f, 0.30f); break;
            case "Derrota": PlaySoundCustom(clipName, 0.74f, 1.00f, 1.00f, 0.30f); break;
            default: PlaySoundCustom(clipName, 0.50f, 0.98f, 1.02f, 0.06f); break;
        }
    }

    AudioClip GetTrimmedClip(string clipName, float maxSeconds)
    {
        string key = clipName + "_head_" + maxSeconds.ToString("0.00");
        if (sfxCache.TryGetValue(key, out AudioClip cached)) return cached;

        AudioClip source = Resources.Load<AudioClip>("Sonidos/" + clipName);
        if (source == null)
        {
            sfxCache[key] = null;
            return null;
        }

        int channels = Mathf.Max(1, source.channels);
        int sampleRate = Mathf.Max(1, source.frequency);
        int maxSamples = Mathf.Clamp(Mathf.CeilToInt(maxSeconds * sampleRate), 1, source.samples);
        if (maxSamples >= source.samples)
        {
            sfxCache[key] = source;
            return source;
        }

        float[] data = new float[maxSamples * channels];
        source.GetData(data, 0);

        int fadeSamples = Mathf.Min(maxSamples, Mathf.CeilToInt(0.04f * sampleRate));
        int fadeStart = maxSamples - fadeSamples;
        for (int i = fadeStart; i < maxSamples; i++)
        {
            float fade = (maxSamples - i) / (float)fadeSamples;
            for (int c = 0; c < channels; c++)
                data[i * channels + c] *= fade;
        }

        AudioClip trimmed = AudioClip.Create(key, maxSamples, channels, sampleRate, false);
        trimmed.SetData(data, 0);
        sfxCache[key] = trimmed;
        return trimmed;
    }

    void PlayTrimmedSound(string clipName, float volume, float maxSeconds, float minInterval)
    {
        if (sfxSource == null) return;
        float now = Time.unscaledTime;
        if (lastSfxTime.TryGetValue(clipName, out float prev) && now - prev < minInterval) return;
        lastSfxTime[clipName] = now;

        AudioClip clip = GetTrimmedClip(clipName, maxSeconds);
        if (clip != null)
        {
            sfxSource.Stop();
            sfxSource.loop = false;
            sfxSource.pitch = Random.Range(0.97f, 1.04f);
            sfxSource.PlayOneShot(clip, volume);
        }
    }

    void PlaySoundCustom(string clipName, float volume, float pitchMin, float pitchMax, float minInterval)
    {
        if (sfxSource == null) return;
        float now = Time.unscaledTime;
        if (lastSfxTime.TryGetValue(clipName, out float prev) && now - prev < minInterval) return;
        lastSfxTime[clipName] = now;

        if (!sfxCache.TryGetValue(clipName, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Sonidos/" + clipName);
            sfxCache[clipName] = clip;
        }
        if (clip != null)
        {
            sfxSource.pitch = Random.Range(pitchMin, pitchMax);
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}