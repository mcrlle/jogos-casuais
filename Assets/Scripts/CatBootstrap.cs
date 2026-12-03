using UnityEngine;

/// Monta a cena inteira em runtime. Nao precisa arrastar nada no editor:
/// abre qualquer cena e aperta Play.
public static class CatBootstrap
{
    // tamanho (em unidades do mundo) de UM pedaco da textura antes de ela se repetir
    // SO RUA (pedido do Olavo, 2026-12-03): sem calcada nem meio-fio; o gato anda no asfalto.
    const float StreetTile = 6f;       // um pedaco da rua = 3 faixas amarelas
    // a rua e a MESMA faixa de antes (3.5 de altura, linha tracejada no meio); o gato anda nela,
    // na pista da frente (abaixo da linha). A borda de baixo da faixa fica colada no pe da tela.
    const float StreetHeight = 3.5f;   // altura da faixa da rua
    const float StreetBottom = -1f;    // borda de baixo da rua, em relacao ao chao do gato (patins)

    /// Textura de teste da rua: asfalto com 3 retangulos amarelos no meio (linha
    /// tracejada). Emenda nela mesma na horizontal. Na vertical NAO repete: abaixo da
    /// faixa continua so asfalto ate embaixo da tela.
    static Texture2D LaneLines(int w = 192, int h = 64)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapModeU = TextureWrapMode.Repeat,
            wrapModeV = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        var asphalt = new Color(0.25f, 0.26f, 0.30f);
        var yellow = new Color(0.98f, 0.80f, 0.15f);
        int seg = w / 3;                 // cada traco + espaco
        int dash = seg * 5 / 8;          // comprimento do traco
        int y0 = h / 2 - 3, y1 = h / 2 + 3; // espessura do traco
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int xs = x % seg;
            bool line = y >= y0 && y < y1 && xs >= (seg - dash) / 2 && xs < (seg + dash) / 2;
            tex.SetPixel(x, y, line ? yellow : asphalt);
        }
        tex.Apply();
        return tex;
    }

    // ---------- GATO ----------
    // PNG em Assets/Sprites/Resources/ (precisa estar numa pasta "Resources" pra carregar no Play)
    const string CatSpriteName = "gatinho de lado";
    // onde ficam as rodinhas no PNG (0..1 da esquerda/de baixo): vira o "pe" do gato
    static readonly Vector2 CatFeet = new Vector2(0.62f, 0.06f);
    const float CatPixelsPerUnit = 600f; // maior = gato menor na tela (~2.9 unidades de altura)
    const float CatPivotHeight = 1.3f;   // altura acima dos patins onde o gato gira no mortal

    static Sprite LoadCatSprite()
    {
        var tex = Resources.Load<Texture2D>(CatSpriteName);
        if (tex == null)
        {
            Debug.LogError($"[Cat] Nao achei '{CatSpriteName}.png' numa pasta Resources.");
            return null;
        }
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), CatFeet, CatPixelsPerUnit);
    }

    // passada (feita no ChatGPT, placeholder): grade 4 colunas x 2 linhas, celulas 384x512
    const string StrideSheetName = "gato passada";
    const int StrideCols = 4, StrideRows = 2, StrideCellW = 384, StrideCellH = 512;
    static readonly Vector2 StrideFeet = new Vector2(0.55f, 0.088f); // rodinhas no fundo da celula
    const float StridePixelsPerUnit = 150f; // deixa o gato da mesma altura do sprite parado

    static Sprite[] LoadStrideFrames()
    {
        var tex = Resources.Load<Texture2D>(StrideSheetName);
        if (tex == null)
        {
            Debug.LogError($"[Cat] Nao achei '{StrideSheetName}.png' numa pasta Resources.");
            return null;
        }
        var frames = new Sprite[StrideCols * StrideRows];
        for (int r = 0; r < StrideRows; r++)
        for (int c = 0; c < StrideCols; c++)
        {
            // textura conta de baixo pra cima: linha de cima da imagem = y mais alto
            var rect = new Rect(c * StrideCellW, (StrideRows - 1 - r) * StrideCellH, StrideCellW, StrideCellH);
            frames[r * StrideCols + c] = Sprite.Create(tex, rect, StrideFeet, StridePixelsPerUnit);
        }
        return frames;
    }

    // pulo (ChatGPT): grade 2x2, celulas 627x627, na ordem agachado, esticado / encolhido, aterrissando.
    // Cabeca ~250px aqui contra ~210px na passada -> PPU 180 deixa o gato do mesmo tamanho.
    // Pivo = centro das rodinhas de cada quadro (medido no PNG), y contado de baixo.
    const string JumpSheetName = "gato pulo";
    const int JumpCell = 627;
    const float JumpPixelsPerUnit = 180f;
    static readonly Vector2[] JumpFeet = {
        new Vector2(0.514f, 0.078f), // agachado
        new Vector2(0.466f, 0.115f), // esticado
        new Vector2(0.520f, 0.249f), // encolhido
        new Vector2(0.510f, 0.110f), // aterrissando
    };

    static Sprite[] LoadJumpFrames()
    {
        var tex = Resources.Load<Texture2D>(JumpSheetName);
        if (tex == null)
        {
            Debug.LogError($"[Cat] Nao achei '{JumpSheetName}.png' numa pasta Resources.");
            return null;
        }
        var frames = new Sprite[4];
        for (int i = 0; i < 4; i++)
        {
            int r = i / 2, c = i % 2;
            var rect = new Rect(c * JumpCell, (1 - r) * JumpCell, JumpCell, JumpCell);
            frames[i] = Sprite.Create(tex, rect, JumpFeet[i], JumpPixelsPerUnit);
        }
        return frames;
    }

    // deslize (ChatGPT): 4 quadros lado a lado, celulas 543x724; usa SO o quadro 3 (o mais agachado).
    // Pivo = centro das rodinhas (medido no PNG). PPU pela largura da cabeca (~290px aqui).
    const string GlideSheetName = "gato glide";
    const int GlideCellW = 543, GlideCellH = 724, GlideFrame = 2; // 0-based: quadro 3
    static readonly Vector2 GlideFeet = new Vector2(0.508f, 0.116f);
    const float GlidePixelsPerUnit = 205f;

    static Sprite LoadGlideFrame()
    {
        var tex = Resources.Load<Texture2D>(GlideSheetName);
        if (tex == null)
        {
            Debug.LogError($"[Cat] Nao achei '{GlideSheetName}.png' numa pasta Resources.");
            return null;
        }
        // o Unity pode encolher a imagem no import (limite 2048): recorta proporcional ao tamanho real
        float k = tex.width / (4f * GlideCellW);
        float w = tex.width / 4f, h = tex.height;
        var rect = new Rect(Mathf.Floor(GlideFrame * w), 0, Mathf.Floor(w), h);
        return Sprite.Create(tex, rect, GlideFeet, GlidePixelsPerUnit * k);
    }

    // queda: mesmo formato do glide (2172 x 724, 4 quadros de 543). Pivo no chao de cada quadro:
    // em pe nas rodinhas (~84 px de baixo, igual ao glide); deitado, na barriga/costas (~110).
    const string CrashSheetName = "gato queda";
    static readonly float[] CrashFeetPx = { 84f, 84f, 112f, 110f };
    // O GPT nao respeitou as divisoes: o quadro 3 comeca antes da linha dele e a fatia pegava a
    // ponta do quadro 4 (mancha laranja na direita). Recorte pelo DESENHO de cada quadro
    // (colunas medidas no PNG, com folga), mantendo o pivo no centro da celula original.
    static readonly Vector2Int[] CrashCols = { new Vector2Int(64, 398), new Vector2Int(553, 981),
                                               new Vector2Int(1055, 1523), new Vector2Int(1603, 2116) };

    static Sprite[] LoadCrashFrames()
    {
        var tex = Resources.Load<Texture2D>(CrashSheetName);
        if (tex == null) { Debug.LogError($"[Cat] Nao achei '{CrashSheetName}.png' numa pasta Resources."); return null; }
        float k = tex.width / (4f * GlideCellW);
        float h = tex.height;
        var frames = new Sprite[4];
        for (int i = 0; i < 4; i++)
        {
            float x0 = Mathf.Floor(CrashCols[i].x * k), x1 = Mathf.Ceil(CrashCols[i].y * k);
            var rect = new Rect(x0, 0, x1 - x0, h);
            float cellCenter = (i + 0.5f) * GlideCellW * k;
            var pivot = new Vector2((cellCenter - x0) / rect.width, CrashFeetPx[i] / GlideCellH);
            frames[i] = Sprite.Create(tex, rect, pivot, GlidePixelsPerUnit * k);
        }
        return frames;
    }

    // ---------- OBSTACULOS (arte em Assets/Sprites/Resources/) ----------
    // Recortes medidos no PNG original; se o Unity encolher no import, escala proporcional (k).
    // Pivo no PE (base do hidrante / rodas do carro), pra apoiar no chao.
    const string HydrantName = "hidrante";               // 1086 x 1448
    const int HydrantW = 1086;
    static readonly RectInt HydrantRect = new RectInt(324, 214, 436, 490); // y a partir de baixo (hidrante chibi, 2026-12-04)
    const string CarName = "carro";                       // 2172 x 724, 4 quadros de 543
    const int CarW = 2172, CarCellW = 543;
    const int CarBottom = 165, CarTop = 530;              // rodas ~ y 166, teto ~ y 527 (a partir de baixo; carro novo 2026-12-04)

    static Sprite LoadHydrant()
    {
        var tex = Resources.Load<Texture2D>(HydrantName);
        if (tex == null) { Debug.LogError($"[Obst] Nao achei '{HydrantName}.png' numa pasta Resources."); return null; }
        float k = tex.width / (float)HydrantW;
        var r = new Rect(HydrantRect.x * k, HydrantRect.y * k, HydrantRect.width * k, HydrantRect.height * k);
        return Sprite.Create(tex, r, new Vector2(0.5f, 0f), 100f);
    }

    static Sprite[] LoadCarFrames()
    {
        var tex = Resources.Load<Texture2D>(CarName);
        if (tex == null) { Debug.LogError($"[Obst] Nao achei '{CarName}.png' numa pasta Resources."); return null; }
        float k = tex.width / (float)CarW;
        var frames = new Sprite[4];
        for (int i = 0; i < 4; i++)
        {
            var r = new Rect(Mathf.Floor(i * CarCellW * k), CarBottom * k, Mathf.Floor(CarCellW * k), (CarTop - CarBottom) * k);
            frames[i] = Sprite.Create(tex, r, new Vector2(0.5f, 0f), 100f);
        }
        return frames;
    }

    // ---------- CEU (arte em Assets/Parallax/Resources/) ----------
    static readonly Color SkyBlue = new Color(0.55f, 0.80f, 0.95f); // so aparece se faltar a imagem do ceu
    const string SkyName = "ceu";          // gradiente de fundo, cobre a tela toda
    const string CloudsName = "nuvens";    // faixa de nuvens que emenda nela mesma
    const float CloudsHeight = 6f;         // altura da faixa de nuvens (a tela tem 22 de altura)
    const float CloudsY = 6f;              // centro da faixa, a partir do meio da tela (topo = +11)

    static Texture2D LoadTex(string name)
    {
        var tex = Resources.Load<Texture2D>(name);
        if (tex == null) Debug.LogError($"[Sky] Nao achei '{name}.png' em Assets/Parallax/Resources.");
        return tex;
    }

    /// Ceu e nuvens presos na camera: o ceu fica parado, as nuvens andam devagar (parallax).
    static void BuildSky(Camera cam)
    {
        if (cam == null) return;
        var sky = new GameObject("Sky").transform;
        sky.SetParent(cam.transform, false);
        sky.localPosition = new Vector3(0f, 0f, 30f); // na frente do plano de corte da camera

        var skyTex = LoadTex(SkyName);
        if (skyTex != null)
        {
            var bg = new GameObject("SkyGradient");
            bg.transform.SetParent(sky, false);
            var r = bg.AddComponent<SpriteRenderer>();
            r.sprite = Sprite.Create(skyTex, new Rect(0, 0, skyTex.width, skyTex.height), new Vector2(0.5f, 0.5f), 100f);
            r.sortingOrder = -100;
            bg.AddComponent<FitToCamera>().cam = cam;
        }

        var cloudTex = LoadTex(CloudsName);
        if (cloudTex != null)
        {
            var clouds = new GameObject("Clouds");
            clouds.transform.SetParent(sky, false);
            clouds.transform.localPosition = new Vector3(0f, CloudsY, 0f);
            var sprite = Sprite.Create(cloudTex, new Rect(0, 0, cloudTex.width, cloudTex.height),
                                       new Vector2(0.5f, 0.5f), cloudTex.height / CloudsHeight);
            clouds.AddComponent<ParallaxLayer>().Init(cam.transform, sprite, -90);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        // celular: a Unity roda a 30 fps por padrao (o VSync das Quality Settings e ignorado no
        // Android/iOS). 60 deixa o toque e o movimento bem mais responsivos. No PC o VSync manda.
        Application.targetFrameRate = 60;

        var sh =Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");

        Material Mat(Color c, Texture2D tex = null)
        {
            var m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (tex != null)
            {
                m.mainTexture = tex;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            }
            return m;
        }

        // TESTE DE TEXTURA: faixas geradas por codigo, seguindo a ladeira (so desce ou reta).
        // SO RUA: o gato anda no asfalto (linha Height(x)), na pista da frente. A borda de baixo
        // da rua fica no pe da tela (a CatCamera cuida disso, ver streetBottom).
        // Quando a artista entregar a tira de verdade, troca LaneLines() pela dela.
        // SEM FIM: as faixas sao feitas em pedacos; o TerrainStreamer cria os da frente
        // e apaga os que ficaram pra tras (ver classe la embaixo).
        var streamer = new GameObject("Terrain").AddComponent<TerrainStreamer>();

        streamer.layers.Add(new TerrainStreamer.Layer {
            name = "Street", top = StreetBottom + StreetHeight, bottom = StreetBottom, tile = StreetTile,
            tileV = StreetHeight, vOrigin = StreetBottom,
            z = 1f, order = -3, material = Mat(Color.white, LaneLines()) });

        // player: o gato e um objeto vazio (centro de giro do mortal) com o desenho como filho.
        // O desenho tem o pivo nas RODINHAS dos patins, entao "pe no chao" = patins no chao.
        // Pouso certo = cair com os patins virados pro chao (mesma regra de angulo de antes).
        var player = new GameObject("Cat");
        var runner = player.AddComponent<CatRunner>();
        runner.pivotHeight = CatPivotHeight;

        var art = new GameObject("CatSprite");
        art.transform.SetParent(player.transform, false);
        art.transform.localPosition = new Vector3(0f, -CatPivotHeight, 0f);
        var sr = art.AddComponent<SpriteRenderer>();
        sr.sprite = LoadCatSprite();
        sr.sortingOrder = 0;
        // chao = passada, ar/parado = sprite parado
        var skin = art.AddComponent<CatSkin>();
        skin.runner = runner;
        skin.idle = sr.sprite;
        skin.stride = LoadStrideFrames();
        var jump = LoadJumpFrames();
        if (jump != null) { skin.crouch = jump[0]; skin.stretch = jump[1]; skin.tuck = jump[2]; skin.land = jump[3]; }
        skin.glide = LoadGlideFrame();
        skin.crash = LoadCrashFrames();

        // camera
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = go.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 11f; // CatCamera.baseSize; o zoom dinamico mexe nisso
        cam.backgroundColor = SkyBlue;
        cam.clearFlags = CameraClearFlags.SolidColor;
        var follow = cam.gameObject.AddComponent<CatCamera>();
        follow.target = player.transform;
        // o pe da tela cai exatamente na borda de baixo da rua, embaixo do gato (em qualquer zoom)
        follow.streetBottom = StreetBottom;
        streamer.target = player.transform;
        streamer.Refresh(); // ja nasce com a rua pronta no primeiro frame

        BuildSky(cam);

        // obstaculos (TESTE): hidrante e carro, sorteados (ver CatObstacles)
        var obst = new GameObject("Obstacles").AddComponent<CatObstacles>();
        obst.runner = runner;
        obst.hydrant = LoadHydrant();
        obst.carFrames = LoadCarFrames();

        // menu de teste por cima do jogo (o gato so anda depois do PLAY)
        new GameObject("GameMenu").AddComponent<GameMenu>().Init(runner);
    }
}

/// Rua sem fim: divide as faixas (calcada, meio-fio, rua) em pedacos de `chunk` unidades.
/// Mantem prontos so os pedacos perto do gato: cria os da frente, apaga os de tras.
/// Se o gato volta pro comeco (Play Again), recria os pedacos de la.
public class TerrainStreamer : MonoBehaviour
{
    [System.Serializable]
    public class Layer
    {
        public string name;
        public float top, bottom, tile, tileV = -1f, vOrigin, z;
        public int order;
        public Material material;
    }

    public Transform target;
    public System.Collections.Generic.List<Layer> layers = new System.Collections.Generic.List<Layer>();
    [Tooltip("Tamanho de cada pedaco de rua.")]
    public float chunk = 50f;
    [Tooltip("Quanto de rua fica pronta ATRAS do gato.")]
    public float behind = 50f;
    [Tooltip("Quanto de rua fica pronta NA FRENTE do gato (tem que passar da borda direita da tela).")]
    public float ahead = 100f;
    const float Step = 0.3f; // distancia entre os vertices (menor = curva mais lisa)
    readonly System.Collections.Generic.Dictionary<int, GameObject> live =
        new System.Collections.Generic.Dictionary<int, GameObject>();
    readonly System.Collections.Generic.List<int> drop = new System.Collections.Generic.List<int>();

    void Update() => Refresh();

    public void Refresh()
    {
        if (target == null) return;
        float x = target.position.x;
        int first = Mathf.FloorToInt((x - behind) / chunk);
        int last = Mathf.FloorToInt((x + ahead) / chunk);

        // apaga o que saiu da janela
        drop.Clear();
        foreach (var k in live.Keys) if (k < first || k > last) drop.Add(k);
        foreach (var k in drop)
        {
            foreach (var mf in live[k].GetComponentsInChildren<MeshFilter>()) Destroy(mf.sharedMesh);
            Destroy(live[k]);
            live.Remove(k);
        }

        // cria o que falta
        for (int k = first; k <= last; k++)
            if (!live.ContainsKey(k)) live[k] = Build(k);
    }

    GameObject Build(int k)
    {
        float from = k * chunk, to = from + chunk;        var root = new GameObject("Chunk " + k);
        root.transform.SetParent(transform, false);
        foreach (var l in layers)
        {
            var go = new GameObject(l.name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, l.z);
            go.AddComponent<MeshFilter>().sharedMesh =
                CatTerrain.BuildBand(from, to, Step, l.top, l.bottom, l.tile, l.tileV, l.vOrigin);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = l.material;
            r.sortingOrder = l.order;
        }
        return root;
    }
}

/// Estica o sprite pra cobrir a tela inteira, em qualquer formato de celular (sem deformar).
public class FitToCamera : MonoBehaviour
{
    public Camera cam;
    SpriteRenderer sr;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void LateUpdate()
    {
        if (cam == null || sr == null || sr.sprite == null) return;
        float h = cam.orthographicSize * 2f, w = h * cam.aspect;
        var size = sr.sprite.bounds.size;
        float s = Mathf.Max(w / size.x, h / size.y);
        transform.localScale = new Vector3(s, s, 1f);
    }
}

/// Camada de parallax: uma faixa que emenda nela mesma, repetida 3 vezes lado a lado.
/// Anda pra esquerda com o vento e um pouco com a corrida (bem mais devagar que a rua).
public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("Quanto a camada acompanha a corrida. 0 = parada no ceu, 1 = anda junto com a rua.")]
    public float follow = 0.05f;
    [Tooltip("Vento: unidades por segundo que a camada anda sozinha (anda ate no menu).")]
    public float drift = 0.4f;

    Transform cam;
    Camera camComp;
    float width, wind, baseY;
    const float RefSize = 11f; // tamanho de tela em que a camada foi ajustada

    public void Init(Transform camera, Sprite sprite, int order)
    {
        cam = camera;
        camComp = camera.GetComponent<Camera>();
        baseY = transform.localPosition.y;
        width = sprite.bounds.size.x;
        for (int i = -1; i <= 1; i++)
        {
            var go = new GameObject("Tile " + i);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(i * width, 0f, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
        }
    }

    void LateUpdate()
    {
        if (cam == null || width <= 0f) return;
        wind += drift * Time.deltaTime;
        float offset = cam.position.x * follow + wind;
        // zoom: escala junto com a tela, pra ficar no mesmo lugar e tamanho NA TELA
        float k = camComp != null ? camComp.orthographicSize / RefSize : 1f;
        transform.localScale = new Vector3(k, k, 1f);
        transform.localPosition = new Vector3(-Mathf.Repeat(offset, width) * k, baseY * k, transform.localPosition.z);
    }
}

public class CatCamera : MonoBehaviour
{
    public Transform target;
    [Tooltip("Onde o gato fica na largura da tela: 0 = borda esquerda, 0.5 = meio. " +
             "0.15 = 15% da largura (vale pra qualquer formato de celular).")]
    [Range(0.05f, 0.5f)] public float catScreenX = 0.15f; // 15% (antes 1/6, 0.2, 0.25 e ~30% da tela)
    [Tooltip("Zoom no gato. 1 = tela de 22 de altura (como era). 1.3 = 30% mais perto. " +
             "Da pra mexer durante o Play: a rua continua colada no pe da tela e as nuvens se ajustam.")]
    [Range(1f, 2f)] public float zoom = 1.1f; // escolhido pelo Olavo no teste (1.3 sugerido, 2 revertido)
    const float RefSize = 11f; // meia altura da tela com zoom 1
    [Tooltip("Borda de baixo da rua em relacao ao chao do gato (definido pelo CatBootstrap). " +
             "A camera deixa essa borda no pe da tela.")]
    public float streetBottom = -1f;
    [HideInInspector] public float height = 10f; // calculado a cada frame pelo zoom e streetBottom
    [Tooltip("Espaco que o gato precisa acima do chao dele pra nao sair por cima da tela (corpo + folga). " +
             "Se a rua a frente nao couber junto, o gato tem prioridade (o gerador do terreno evita isso).")]
    public float catTopRoom = 4.5f;
    [Tooltip("Rapidez com que a camera SOBE quando precisa (so acontece mexendo no zoom).")]
    public float followY = 5f;
    [Tooltip("Suavizacao da altura da camera, em segundos (aprox.). Maior = mais suave, sem tranco.")]
    public float smoothY = 0.35f;
    [Tooltip("Antecipacao em segundos: a camera mira o chao que vai estar na borda direita daqui a esse " +
             "tempo, pra comecar a descer antes da ladeira chegar (compensa o atraso da suavizacao).")]
    public float leadY = 0.4f;
    float velY; // usado pelo SmoothDamp

    [Header("Zoom")]
    [Tooltip("Liga o zoom/subida da camera pra caber o gato. Desligado = camera como antes (so segue o chao).")]
    public bool dynamicZoom = false; // desligado (Olavo: nao ajudou)
    [Tooltip("Camera sobe pra caber o gato (perde o chao). Desligado: quem segura o gato e o teto da tela no CatRunner.")]
    public bool keepCatInView = false;
    [HideInInspector] public float baseSize = 11f; // = 11 / zoom (calculado a cada frame)
    [Tooltip("Zoom maximo: 1.6 = no maximo 60% mais afastada que o normal.")]
    public float maxZoom = 1.6f;
    [Tooltip("Folga acima do gato quando a camera afasta pra caber ele.")]
    public float topMargin = 2.5f;
    [Tooltip("Quanto a velocidade afasta a camera: 0.15 = 15% mais afastada no teto de velocidade.")]
    public float speedZoom = 0f; // desligado: so afasta se o gato fosse sair da tela (pedido do Olavo)
    [Tooltip("Rapidez pra AFASTAR (alto = nunca perde o gato).")]
    public float zoomOutSpeed = 6f;
    [Tooltip("Rapidez pra VOLTAR ao normal (baixo = nao fica pulsando).")]
    public float zoomInSpeed = 1.2f;

    Camera cam;
    CatRunner runner;
    bool snapNext = true; // primeiro frame ja nasce no lugar certo (nao desliza de baixo)
    /// Pula direto pra posicao certa no proximo frame (usado quando o gato volta pro inicio).
    public void Snap() => snapNext = true;

    void LateUpdate()
    {
        if (target == null) return;
        if (cam == null) cam = GetComponent<Camera>();
        if (runner == null) runner = target.GetComponent<CatRunner>();

        // zoom: tamanho da tela e mira (pe da tela = borda de baixo da rua) seguem o campo zoom
        baseSize = RefSize / zoom;
        height = baseSize + streetBottom;

        // gato em catScreenX da largura: a camera fica (0.5 - catScreenX) da largura a frente dele
        float halfWidth = cam.orthographicSize * cam.aspect;
        float tx = target.position.x + (1f - 2f * catScreenX) * halfWidth;
        // REGRA (DESIGN): o jogador sempre ve a rua inteira na frente do gato. O terreno so desce,
        // entao o ponto mais baixo da rua visivel e o da BORDA DIREITA da tela: a camera mira o
        // chao ali, e a borda de baixo da rua fica no pe da tela nesse ponto (na reta = embaixo
        // do gato, como antes). Chegando uma descida, a camera ja baixa; voltando a reta, volta.
        float catGround = CatTerrain.Height(target.position.x);
        // SUAVE: mira o chao que vai estar na borda direita daqui a leadY segundos, e anda ate la
        // com SmoothDamp (acelera e freia, sem tranco). Antes descia na hora = tranco nas ladeiras.
        float lead = (runner != null && runner.running ? runner.Speed : 0f) * leadY;
        float ground = CatTerrain.Height(tx + halfWidth + lead);

        // 1) zoom pela velocidade (um pouco): mais rapido = ve mais da ladeira chegando
        float speed01 = runner != null && runner.running
            ? Mathf.InverseLerp(runner.cruiseSpeed, runner.maxSpeed, runner.Speed) : 0f;
        float want = baseSize * (1f + speedZoom * speed01);

        // 2) zoom pra caber o gato: com a camera mirando height*k acima do chao, o topo da tela
        //    fica em ground + size*(1 + height/baseSize). Se o gato passar disso, afasta.
        float catTop = target.position.y + 1.5f + topMargin;
        float k = 1f + height / baseSize;
        want = Mathf.Max(want, (catTop - ground) / k);
        want = Mathf.Clamp(want, baseSize, baseSize * maxZoom);
        if (!dynamicZoom) want = baseSize;
        if (!dynamicZoom && !keepCatInView) catTop = float.NegativeInfinity;

        if (snapNext) cam.orthographicSize = want;
        else
        {
            float rate = want > cam.orthographicSize ? zoomOutSpeed : zoomInSpeed;
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, want, Time.deltaTime * rate);
        }
        float size = cam.orthographicSize;

        // segue o CHAO (no pulo normal a camera nao sobe junto); a mira acima do
        // chao cresce com o zoom pra o chao ficar no mesmo lugar da tela
        float ty = ground + height * (size / baseSize);
        // se o zoom chegou no maximo e o gato ainda nao cabe, sobe a camera (perde chao, nunca o gato)
        ty = Mathf.Max(ty, catTop - size);
        // seguranca: o gato (no chao) nunca sai por cima. O gerador do terreno garante que a rua
        // a frente cabe junto, entao isso normalmente nao age.
        ty = Mathf.Max(ty, catGround + catTopRoom - size);

        if (snapNext) { snapNext = false; velY = 0f; transform.position = new Vector3(tx, ty, -20f); return; }
        var p = transform.position;
        float ny = Mathf.SmoothDamp(p.y, ty, ref velY, smoothY);
        ny = Mathf.Max(ny, catTop - size);
        transform.position = new Vector3(
            tx, // horizontal travado: o gato fica sempre no mesmo lugar da tela, em qualquer velocidade
            ny,
            -20f);
    }
}