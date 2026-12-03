using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed class VeyraRange : MonoBehaviour
{
    public bool Demo;
    public int Ammo { get; private set; } = 24;
    public int Hits { get; private set; }
    public bool Sparks = true;
    public bool CameraMotion = true;
    CharacterController controller;
    Camera eye;
    Transform body, weaponPivot, weapon, muzzle, magazine;
    Vector3 magazineHome;
    Animation bodyAnimation;
    Material concrete, dark, orange, steel, sand, white, suit;
    readonly List<VeyraTarget> targets = new List<VeyraTarget>();
    readonly List<GameObject> spawned = new List<GameObject>();
    float elapsed, yaw, pitch, cooldown, recoil, reload, vertical;
    Vector2 touchMove;
    int moveFinger = -1, lookFinger = -1, selected, demoShots;
    Vector2 touchOrigin;
    bool aiming, arsenal, settings;
    string caption = "СВОБОДНЫЙ ПОЛИГОН";
    string captureFolder;
    int captureFrame;
    GUIStyle titleStyle, subtitleStyle, buttonStyle, textStyle, captionStyle;
    Texture2D panelTexture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartEmptyScene()
    {
        if (FindObjectOfType<VeyraRange>() == null)
            new GameObject("Veyra Range", typeof(VeyraRange));
    }

    void Awake()
    {
        string[] args = Environment.GetCommandLineArgs();
        Demo = Array.IndexOf(args, "--demo") >= 0;
        int capture = Array.IndexOf(args, "--capture");
        if (capture >= 0 && capture + 1 < args.Length)
        {
            captureFolder = Path.GetFullPath(args[capture + 1]);
            Directory.CreateDirectory(captureFolder);
            Time.captureFramerate = 30;
        }
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 70;
        QualitySettings.antiAliasing = 4;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Sparks = PlayerPrefs.GetInt("sparks", 1) == 1;
        CameraMotion = PlayerPrefs.GetInt("cameraMotion", 1) == 1;
        BuildRange();
        BuildPlayer();
        Equip(0);
        SetCursor(false);
        if (captureFolder != null) StartCoroutine(Capture());
    }

    Material Mat(string name, string hex, float metal = 0, float smooth = 0.25f)
    {
        Color color;
        ColorUtility.TryParseHtmlString("#" + hex, out color);
        var m = new Material(Shader.Find("Standard")) { name = name, color = color };
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Glossiness", smooth);
        return m;
    }
    GameObject Box(string name, Vector3 pos, Vector3 size, Material mat, bool collision = true)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name = name;
        o.transform.position = pos;
        o.transform.localScale = size;
        o.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collision) Destroy(o.GetComponent<Collider>());
        return o;
    }
    void Mark(string text, Vector3 pos, int size = 60)
    {
        var o = new GameObject(text);
        o.transform.position = pos;
        o.transform.rotation = Quaternion.identity;
        var mesh = o.AddComponent<TextMesh>();
        mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mesh.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
        mesh.text = text; mesh.fontSize = size; mesh.characterSize = 0.07f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.color = new Color(0.85f, 0.87f, 0.81f);
    }
    void BuildRange()
    {
        concrete = Mat("Weathered concrete", "767F7C");
        dark = Mat("Graphite", "233137", 0.3f);
        orange = Mat("Range marking", "DA9D58");
        steel = Mat("Steel", "697C80", 0.7f, 0.4f);
        sand = Mat("Ground", "8C8778");
        white = Mat("Marking", "C9D0BD");
        suit = Mat("Cesium source texture", "FFFFFF");
        var texture = Resources.Load<Texture2D>("Textures/CesiumMan");
        if (texture == null)
        {
            var textures = Resources.LoadAll<Texture2D>("Textures");
            foreach (var tx in textures) if (tx.name.ToLowerInvariant().Contains("cesium")) { texture = tx; break; }
        }
        suit.mainTexture = texture;
        var noise = new Texture2D(128, 128);
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
        {
            float v = Mathf.PerlinNoise(x * .2f, y * .2f) * .17f + .70f;
            noise.SetPixel(x, y, new Color(v, v, v));
        }
        noise.Apply(); concrete.mainTexture = noise;
        concrete.mainTextureScale = new Vector2(6, 6);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.44f, .52f, .58f);
        RenderSettings.ambientEquatorColor = new Color(.34f, .37f, .36f);
        RenderSettings.ambientGroundColor = new Color(.22f, .22f, .20f);
        RenderSettings.fog = true; RenderSettings.fogColor = new Color(.56f, .65f, .68f);
        RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .009f;
        var sun = new GameObject("Late afternoon sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.05f;
        sun.color = new Color(1f, .90f, .74f); sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(40, -30, 0);
        Box("Ground", new Vector3(0, -.2f, 12), new Vector3(100, .3f, 100), sand);
        Box("Range floor", new Vector3(0, -.05f, 12), new Vector3(24, .2f, 38), concrete);
        foreach (float x in new[] { -12f, 12f })
        {
            Box("Perimeter", new Vector3(x, 2, 12), new Vector3(.5f, 4, 38), concrete);
            for (float z = -6; z < 32; z += 4)
                Box("Steel upright", new Vector3(x, 2.1f, z), new Vector3(.65f, 4.2f, .4f), dark);
        }
        Box("Backstop", new Vector3(0, 2.5f, 31), new Vector3(24, 5, .6f), concrete);
        Mark("V E Y R A  /  R A N G E", new Vector3(0, 3.8f, 30.65f), 100);
        Mark("SECTOR 07   /   SYNTHETIC TARGETS", new Vector3(0, 2.8f, 30.64f), 30);
        foreach (float x in new[] { -8f, 0f, 8f })
            Box("Lane", new Vector3(x, .065f, 12), new Vector3(.05f, .015f, 34), orange, false);
        for (float z = 0; z <= 25; z += 5)
            Box("Distance", new Vector3(0, .07f, z), new Vector3(23, .015f, .045f), white, false);
        foreach (float x in new[] { -8f, 8f }) foreach (float z in new[] { 9f, 20f })
        {
            Box("Cover", new Vector3(x, .5f, z), new Vector3(2.4f, 1, .7f), concrete);
            Box("Cover cap", new Vector3(x, 1.05f, z), new Vector3(2.4f, .1f, .72f), orange);
        }
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = new Vector3((i - 1) * 4, .1f, 13 + i * 2);
            AddTarget(p);
            Mark("0" + (i + 1) + " / SYNTH", p + new Vector3(0, 2.5f, .5f), 25);
        }
        foreach (float x in new[] { -10f, 10f }) foreach (float z in new[] { -4f, 2f })
            Box("Shelter column", new Vector3(x, 2, z), new Vector3(.2f, 4, .2f), dark);
        for (float z = -4; z <= 2; z += 3)
            Box("Shelter beam", new Vector3(0, 4, z), new Vector3(20, .2f, .2f), dark);
        for (int i = 0; i < 5; i++) AddCrate(new Vector3(-9 + i * 4, .1f, 28));
    }

    // Normalize imported, ready-made FBX assets using their renderer bounds.
    GameObject Model(string resource, Transform parent, float height, Material overrideMaterial = null)
    {
        var asset = Resources.Load<GameObject>("Models/" + resource);
        if (!asset) throw new InvalidOperationException("Missing ready-made asset: " + resource);
        var root = new GameObject(resource + " pivot");
        root.transform.SetParent(parent, false);
        var model = Instantiate(asset, root.transform);
        model.name = resource;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) throw new InvalidOperationException("Asset has no renderer: " + resource);
        Bounds bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        float scale = height / Mathf.Max(bounds.size.y, .001f);
        // Center the model before applying its normalized scale.
        Vector3 bottom = bounds.center - Vector3.up * bounds.extents.y;
        model.transform.localPosition -= model.transform.InverseTransformPoint(bottom);
        root.transform.localScale = Vector3.one * scale;
        foreach (var r in renderers)
        {
            if (overrideMaterial) r.sharedMaterial = overrideMaterial;
            else
            {
                var materials = r.materials;
                foreach (var m in materials)
                {
                    var tex = Resources.Load<Texture2D>("Textures/Kenney-colormap");
                    if (tex) { m.shader = Shader.Find("Standard"); m.mainTexture = tex; m.color = Color.white; }
                }
                r.materials = materials;
            }
        }
        return root;
    }
    void AddTarget(Vector3 position)
    {
        var root = new GameObject("Training mannequin");
        root.transform.position = position;
        Model("CesiumMan", root.transform, 1.8f, suit);
        root.transform.rotation = Quaternion.Euler(0, 180, 0);
        var collider = root.AddComponent<CapsuleCollider>();
        collider.center = Vector3.up * .94f; collider.height = 1.88f; collider.radius = .34f;
        var target = root.AddComponent<VeyraTarget>();
        targets.Add(target);
    }
    void AddCrate(Vector3 position)
    {
        var root = new GameObject("Kenney supply crate");
        root.transform.position = position;
        Model("Crate", root.transform, .8f);
        var collider = root.AddComponent<BoxCollider>();
        collider.center = Vector3.up * .4f; collider.size = new Vector3(1, .8f, 1);
        spawned.Add(root);
    }
    void BuildPlayer()
    {
        var root = new GameObject("Player");
        root.transform.position = new Vector3(0, .15f, -3);
        controller = root.AddComponent<CharacterController>();
        controller.height = 1.8f; controller.radius = .28f; controller.center = Vector3.up * .9f;
        body = Model("CesiumMan", root.transform, 1.8f, suit).transform;
        bodyAnimation = body.GetComponentInChildren<Animation>();
        if (bodyAnimation) { bodyAnimation.wrapMode = WrapMode.Loop; bodyAnimation.Play(); }
        eye = new GameObject("Body camera").AddComponent<Camera>();
        eye.transform.SetParent(root.transform, false);
        eye.transform.localPosition = new Vector3(0, 1.67f, .24f);
        eye.nearClipPlane = .025f; eye.fieldOfView = 76;
        eye.backgroundColor = new Color(.56f, .65f, .68f);
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.tag = "MainCamera";
        eye.gameObject.AddComponent<AudioListener>();
        weaponPivot = new GameObject("Viewmodel animation pivot").transform;
        weaponPivot.SetParent(eye.transform, false);
        // Prevent player mesh from obscuring its own camera by culling backfaces normally.
    }
    void Equip(int index)
    {
        selected = index;
        if (weapon) Destroy(weapon.gameObject);
        weapon = Model(index == 0 ? "Carbine" : "Sidearm", weaponPivot, index == 0 ? .23f : .19f).transform;
        weapon.localRotation = Quaternion.Euler(0, 180, 0);
        weapon.localPosition = Vector3.zero;
        magazine = null;
        foreach (Transform child in weapon.GetComponentsInChildren<Transform>())
            if (child.name.ToLowerInvariant().Contains("magazine")) { magazine = child; magazineHome = child.localPosition; break; }
        Ammo = index == 0 ? 24 : 12;
        if (!muzzle)
        {
            muzzle = new GameObject("Muzzle effect anchor").transform;
            muzzle.SetParent(weaponPivot, false);
        }
        muzzle.localPosition = new Vector3(0, .08f, .65f);
    }
    void SetCursor(bool visible)
    {
        Cursor.visible = visible || Application.isMobilePlatform || Demo;
        Cursor.lockState = Cursor.visible ? CursorLockMode.None : CursorLockMode.Locked;
    }
    public bool Shoot()
    {
        if (cooldown > 0 || reload > 0 || Ammo == 0) return false;
        Ammo--; cooldown = .15f; recoil = 1;
        RaycastHit hit;
        if (Physics.Raycast(eye.transform.position, eye.transform.forward, out hit, 70))
        {
            var target = hit.collider.GetComponent<VeyraTarget>();
            if (target && target.React()) Hits++;
            if (Sparks)
                for (int i = 0; i < 6; i++)
                {
                    var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    p.name = "Synthetic impact spark";
                    p.transform.position = hit.point;
                    p.transform.localScale = Vector3.one * .025f;
                    p.GetComponent<Renderer>().sharedMaterial = orange;
                    Destroy(p.GetComponent<Collider>());
                    p.AddComponent<VeyraSpark>().Velocity = UnityEngine.Random.onUnitSphere * 2 + Vector3.up;
                }
        }
        return true;
    }
    public void Reload() { if (reload <= 0) reload = 2.4f; }

    void Update()
    {
        float dt = Time.deltaTime;
        elapsed += dt;
        cooldown = Mathf.Max(0, cooldown - dt);
        recoil = Mathf.MoveTowards(recoil, 0, dt * 7);
        if (Demo) DemoSequence(dt);
        else ReadControls(dt);
        controller.transform.rotation = Quaternion.Euler(0, yaw, 0);
        eye.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        float speed = controller.velocity.magnitude;
        float bob = CameraMotion ? Mathf.Sin(elapsed * 11) * .015f * Mathf.Min(speed, 1) : 0;
        eye.transform.localPosition = new Vector3(0, 1.67f + bob, .24f);
        eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, aiming ? 56 : 76, dt * 9);
        Vector3 pose = aiming ? new Vector3(0, -.13f, .3f) : new Vector3(.23f, -.24f, .36f);
        weaponPivot.localPosition = Vector3.Lerp(weaponPivot.localPosition, pose, dt * 12) - Vector3.forward * recoil * .045f;
        float reloadCurve = 0;
        if (reload > 0)
        {
            reload = Mathf.Max(0, reload - dt);
            reloadCurve = Mathf.Sin((1 - reload / 2.4f) * Mathf.PI);
            if (reload == 0) Ammo = selected == 0 ? 24 : 12;
        }
        weaponPivot.localRotation = Quaternion.Euler(-recoil * 5 + reloadCurve * 25, 0, reloadCurve * 38 + Mathf.Sin(elapsed * 1.8f) * .4f);
        weaponPivot.localPosition += Vector3.down * reloadCurve * .1f;
        if (magazine)
            magazine.localPosition = magazineHome - magazine.parent.InverseTransformVector(weaponPivot.up * reloadCurve * .18f);
        if (bodyAnimation)
        {
            foreach (AnimationState state in bodyAnimation) state.speed = Demo && elapsed > 3 && elapsed < 7 ? 1 : Mathf.Min(speed * .5f, 1.4f);
        }
        if (!Demo) caption = reload > 0 ? "ПЕРЕЗАРЯДКА" : aiming ? "ПРИЦЕЛИВАНИЕ" : "СВОБОДНЫЙ ПОЛИГОН";
    }
    void ReadControls(float dt)
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { arsenal = settings = false; SetCursor(!Cursor.visible); }
        if (Input.GetKeyDown(KeyCode.Tab)) { arsenal = !arsenal; settings = false; SetCursor(arsenal); }
        if (arsenal || settings) return;
        if (Input.GetKeyDown(KeyCode.R)) Reload();
        if (!Application.isMobilePlatform && Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * 2.2f;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.2f, -80, 80);
            aiming = Input.GetMouseButton(1);
            if (Input.GetMouseButton(0)) Shoot();
        }
        Vector2 direction = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        foreach (Touch touch in Input.touches)
        {
            Vector2 p = touch.position;
            if (touch.phase == TouchPhase.Began)
            {
                if (p.x < Screen.width * .35f && p.y < Screen.height * .65f)
                { moveFinger = touch.fingerId; touchOrigin = p; }
                else if (p.y > Screen.height * .35f && p.y < Screen.height * .85f) lookFinger = touch.fingerId;
            }
            if (touch.fingerId == moveFinger) touchMove = Vector2.ClampMagnitude((p - touchOrigin) / (Screen.height * .11f), 1);
            if (touch.fingerId == lookFinger && touch.phase == TouchPhase.Moved)
            { yaw += touch.deltaPosition.x * .16f; pitch = Mathf.Clamp(pitch - touch.deltaPosition.y * .16f, -80, 80); }
            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                if (touch.fingerId == moveFinger) { moveFinger = -1; touchMove = Vector2.zero; }
                if (touch.fingerId == lookFinger) lookFinger = -1;
            }
        }
        direction += touchMove;
        Vector3 movement = controller.transform.TransformDirection(new Vector3(direction.x, 0, direction.y).normalized) * (aiming ? 1.8f : 3.8f);
        vertical = controller.isGrounded ? -2 : vertical - 9.81f * dt;
        movement.y = vertical;
        controller.Move(movement * dt);
    }
    void DemoSequence(float dt)
    {
        if (elapsed < 3)
        { caption = "01 / UNITY  •  полигон и готовые модели"; yaw = Mathf.Sin(elapsed * .8f) * 7; }
        else if (elapsed < 7)
        {
            caption = "02 / ХОДЬБА  •  готовая скелетная анимация";
            controller.Move(Vector3.forward * dt * .8f);
            yaw = Mathf.Sin(elapsed) * 4;
            pitch = Mathf.Sin((elapsed - 3) / 4 * Mathf.PI) * 55;
        }
        else if (elapsed < 10)
        {
            caption = "03 / ПРИЦЕЛИВАНИЕ  •  единый стиль оружия";
            yaw = Mathf.Lerp(yaw, 0, dt * 5); pitch = Mathf.Lerp(pitch, 2.2f, dt * 5); aiming = true;
        }
        else if (elapsed < 13)
        {
            caption = "04 / ОТДАЧА  •  реакция тренировочной мишени";
            if (elapsed > 10.4f + demoShots * .48f && demoShots < 5) { Shoot(); demoShots++; }
        }
        else if (elapsed < 17)
        {
            caption = "05 / ПЕРЕЗАРЯДКА  •  черновая анимация оружия"; aiming = false;
            if (demoShots == 5) { Reload(); demoShots++; }
        }
        else if (elapsed < 20) { caption = "06 / АРСЕНАЛ  •  оружие и готовые предметы"; arsenal = true; }
        else if (elapsed < 23) { arsenal = false; settings = true; caption = "07 / НАСТРОЙКИ  •  эффекты и движение камеры"; }
        else { settings = false; caption = "VEYRA RANGE  /  UNITY PROTOTYPE"; yaw = Mathf.Sin((elapsed - 23) * .6f) * 8; }
    }
    IEnumerator Capture()
    {
        while (captureFrame < 780)
        {
            yield return new WaitForEndOfFrame();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(captureFolder, captureFrame.ToString("D5") + ".png"), frame.EncodeToPNG());
            Destroy(frame);
            captureFrame++;
        }
        Debug.Log("VEYRA_CAPTURE_COMPLETE 780 frames");
        yield return null;
        Application.Quit();
    }

    void Styles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
        subtitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 13 };
        textStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
        captionStyle = new GUIStyle(textStyle); captionStyle.normal.textColor = new Color(.94f, .74f, .44f);
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 18, wordWrap = true };
        panelTexture = new Texture2D(1, 1); panelTexture.SetPixel(0, 0, new Color(.025f, .045f, .055f, .92f)); panelTexture.Apply();
    }
    bool Button(string text, float x, float y, float width, float height)
    { return GUI.Button(new Rect(x, y, width, height), text, buttonStyle); }
    void OnGUI()
    {
        Styles();
        Matrix4x4 original = GUI.matrix;
        Rect safe = Screen.safeArea;
        // Canvas coordinates include safe-area insets, including iPhone notches.
        GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0), Quaternion.identity, new Vector3(safe.width / 1280, safe.height / 720, 1));
        GUI.DrawTexture(new Rect(0, 0, 1280, 88), panelTexture);
        GUI.DrawTexture(new Rect(0, 594, 1280, 126), panelTexture);
        GUI.Label(new Rect(32, 13, 240, 40), "V E Y R A", titleStyle);
        GUI.Label(new Rect(35, 54, 300, 22), "R A N G E   /   0 7", captionStyle);
        GUI.Label(new Rect(300, 24, 400, 26), "UNITY / LIVE SIMULATION", textStyle);
        GUI.Label(new Rect(300, 51, 450, 24), "CESIUM MAN + KENNEY BLASTER KIT", subtitleStyle);
        if (Button("АРСЕНАЛ  [TAB]", 855, 22, 185, 42)) { arsenal = !arsenal; settings = false; SetCursor(arsenal); }
        if (Button("НАСТРОЙКИ", 1055, 22, 190, 42)) { settings = !settings; arsenal = false; SetCursor(settings); }
        GUI.Label(new Rect(630, 345, 24, 32), "+", textStyle);
        GUI.Label(new Rect(38, 612, 850, 32), (selected == 0 ? "VR-24 / CARBINE" : "VP-12 / SIDEARM") + "    •    HITS " + Hits.ToString("D2"), textStyle);
        GUI.Label(new Rect(1050, 607, 210, 45), Ammo.ToString("D2") + " / " + (selected == 0 ? "24" : "12"), titleStyle);
        GUI.Label(new Rect(38, 656, 1200, 35), caption, captionStyle);
        if (!Demo && !arsenal && !settings)
        {
            if (Application.isMobilePlatform)
            {
                GUI.Box(new Rect(55, 410, 150, 150), "ДВИЖЕНИЕ");
                if (Button("ОГОНЬ", 1090, 435, 145, 75)) Shoot();
                if (Button("ПРИЦЕЛ", 920, 527, 135, 55)) aiming = !aiming;
                if (Button("ЗАРЯД", 1085, 527, 150, 55)) Reload();
            }
            else GUI.Label(new Rect(32, 98, 900, 28), "WASD: движение  /  ЛКМ: огонь  /  ПКМ: прицел  /  R: заряд  /  Esc: курсор", subtitleStyle);
        }
        if (arsenal || settings)
        {
            GUI.DrawTexture(new Rect(330, 130, 620, 420), panelTexture);
            GUI.Label(new Rect(355, 150, 540, 45), settings ? "НАСТРОЙКИ" : "АРСЕНАЛ / ПРЕДМЕТЫ", titleStyle);
            if (Button("×", 887, 146, 40, 40)) { arsenal = settings = false; SetCursor(false); }
        }
        if (arsenal)
        {
            string[] items = { "VR-24 / Kenney blaster-e", "VP-12 / Kenney blaster-a", "Поставить ящик", "Поставить манекен", "Вернуть мишени" };
            for (int i = 0; i < items.Length; i++) if (Button(items[i], 355, 205 + i * 59, 570, 48))
            {
                if (i < 2) Equip(i);
                else if (i == 2) { var p = controller.transform.position + controller.transform.forward * 3; p.y = .1f; AddCrate(p); }
                else if (i == 3) { var p = controller.transform.position + controller.transform.forward * 5; p.y = .1f; AddTarget(p); }
                else foreach (var target in targets) target.ResetTarget();
                arsenal = false; SetCursor(false);
            }
        }
        if (settings)
        {
            bool effects = GUI.Toggle(new Rect(355, 217, 550, 40), Sparks, " Искры попаданий", textStyle);
            bool motion = GUI.Toggle(new Rect(355, 270, 550, 40), CameraMotion, " Движение камеры", textStyle);
            if (effects != Sparks || motion != CameraMotion)
            {
                Sparks = effects; CameraMotion = motion;
                PlayerPrefs.SetInt("sparks", Sparks ? 1 : 0);
                PlayerPrefs.SetInt("cameraMotion", CameraMotion ? 1 : 0); PlayerPrefs.Save();
            }
            GUI.Label(new Rect(355, 337, 550, 150), "Крови и расчленения в проекте нет.\nМишени — тренировочные манекены.\nМодель и ходьба: Cesium, CC BY 4.0.\nОружие и ящики: Kenney, CC0.", textStyle);
        }
        GUI.matrix = original;
    }
    void OnDestroy() { if (Demo) Time.captureFramerate = 0; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
}
