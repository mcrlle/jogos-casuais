using UnityEngine;

/// Monta a cena inteira em runtime. Nao precisa arrastar nada no editor:
/// abre qualquer cena e aperta Play.
public static class CatBootstrap
{
    // tamanho (em unidades do mundo) de UM pedaco da textura antes de ela se repetir
    const float SidewalkTile = 2f;   // distancia entre as juntas das placas da calcada
    const float StreetTile = 6f;     // um pedaco da rua = 3 faixas amarelas
    const float StreetHeight = 3.5f; // altura da faixa da rua
    const float SidewalkFar = 1.6f;  // quanto da calcada aparece ATRAS do gato, ate o meio-fio
    const float CurbHeight = 0.3f;   // espessura do meio-fio

    /// Textura de teste da calcada: concreto claro com uma junta escura na borda
    /// (a divisa entre uma placa e outra). Repetida, vira uma fileira de placas.
    static Texture2D Slabs(int px = 64)
    {
        var tex = new Texture2D(px, px, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
        };
        var concrete = new Color(0.80f, 0.78f, 0.74f);
        var joint = new Color(0.58f, 0.56f, 0.53f);
        for (int y = 0; y < px; y++)
        for (int x = 0; x < px; x++)
            tex.SetPixel(x, y, x < 2 ? joint : concrete);
        tex.Apply();
        return tex;
    }

    /// Textura de teste da rua: asfalto com 3 retangulos amarelos no meio (linha
    /// tracejada). Emenda nela mesma, entao repetida vira uma faixa continua.
    /// Na vertical cobre a rua inteira uma vez so (sem repetir).
    static Texture2D LaneLines(int w = 192, int h = 64)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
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

    // ---------- CEU ----------
    static readonly Color SkyBlue = new Color(0.55f, 0.80f, 0.95f);

    /// Circulo branco com borda suave: base do sol e das nuvens.
    static Sprite SoftCircle(int px = 128)
    {
        var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float r = px * 0.5f;
        for (int y = 0; y < px; y++)
        for (int x = 0; x < px; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) / 0.06f)));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(0.5f, 0.5f), px); // 1 unidade
    }

    static SpriteRenderer Disc(Sprite s, Transform parent, Vector2 pos, float size, Color c, int order)
    {
        var go = new GameObject("Disc");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(size, size, 1f);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = s; r.color = c; r.sortingOrder = order;
        return r;
    }

    /// Sol e nuvens presos na camera (ficam sempre no ceu; as nuvens andam devagar).
    static void BuildSky(Camera cam)
    {
        if (cam == null) return;
        var circle = SoftCircle();
        var sky = new GameObject("Sky").transform;
        sky.SetParent(cam.transform, false);
        sky.localPosition = new Vector3(0f, 0f, 30f); // na frente do plano de corte da camera

        // sol: brilho grande e clarinho + disco amarelo
        var sun = new GameObject("Sun").transform;
        sun.SetParent(sky, false);
        sun.localPosition = new Vector3(13f, 7.5f, 0f);
        Disc(circle, sun, Vector2.zero, 6f, new Color(1f, 0.95f, 0.6f, 0.35f), -30);
        Disc(circle, sun, Vector2.zero, 3.2f, new Color(1f, 0.85f, 0.25f), -29);

        // nuvens: cada uma e um monte de bolinhas brancas sobrepostas
        var cloudShapes = new[]
        {
            new[] { new Vector3(0f, 0f, 2.6f), new Vector3(1.6f, 0.4f, 2.2f), new Vector3(-1.6f, -0.2f, 2f), new Vector3(0.6f, 0.9f, 1.8f) },
            new[] { new Vector3(0f, 0f, 2f), new Vector3(1.3f, 0.2f, 1.6f), new Vector3(-1.2f, 0f, 1.5f) },
            new[] { new Vector3(0f, 0f, 3f), new Vector3(2f, -0.2f, 2.4f), new Vector3(-2f, -0.3f, 2.2f), new Vector3(0.8f, 1.1f, 2f), new Vector3(-0.9f, 0.9f, 1.8f) },
        };
        var cloudPos = new[] { new Vector2(-12f, 6.5f), new Vector2(2f, 9f), new Vector2(18f, 5.5f), new Vector2(-24f, 8.5f) };
        for (int i = 0; i < cloudPos.Length; i++)
        {
            var cloud = new GameObject("Cloud").transform;
            cloud.SetParent(sky, false);
            cloud.localPosition = cloudPos[i];
            foreach (var puff in cloudShapes[i % cloudShapes.Length])
                Disc(circle, cloud, puff, puff.z, Color.white, -20);
            var drift = cloud.gameObject.AddComponent<SkyDrift>();
            drift.speed = 0.4f + 0.25f * i;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");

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
        // De tras pra frente: rua -> meio-fio -> calcada (onde o gato anda).
        // O gato anda na linha Height(x), que fica DENTRO da calcada, abaixo do meio-fio.
        // Quando a artista entregar as tiras de verdade, troca Slabs()/LaneLines() pelas dela.
        const float from = -40f, to = 4100f, step = 0.3f;

        // calcada: da beira do meio-fio ate bem embaixo da tela
        var sidewalk = new GameObject("Sidewalk");
        sidewalk.AddComponent<MeshFilter>().sharedMesh =
            CatTerrain.BuildBand(from, to, step, SidewalkFar, -60f, SidewalkTile);
        var swr = sidewalk.AddComponent<MeshRenderer>();
        swr.sharedMaterial = Mat(Color.white, Slabs());
        swr.sortingOrder = -1;

        // meio-fio: faixa fina entre a calcada e a rua
        var curb = new GameObject("Curb");
        curb.transform.position = new Vector3(0f, 0f, 0.5f);
        curb.AddComponent<MeshFilter>().sharedMesh =
            CatTerrain.BuildBand(from, to, step, SidewalkFar + CurbHeight, SidewalkFar, 1f);
        var cr = curb.AddComponent<MeshRenderer>();
        cr.sharedMaterial = Mat(new Color(0.90f, 0.89f, 0.86f));
        cr.sortingOrder = -2;

        // rua: atras do meio-fio, segue a mesma ladeira
        var street = new GameObject("Street");
        street.transform.position = new Vector3(0f, 0f, 1f);
        float streetBottom = SidewalkFar + CurbHeight;
        street.AddComponent<MeshFilter>().sharedMesh =
            CatTerrain.BuildBand(from, to, step, streetBottom + StreetHeight, streetBottom,
                                 StreetTile, StreetHeight, streetBottom);
        var str = street.AddComponent<MeshRenderer>();
        str.sharedMaterial = Mat(Color.white, LaneLines());
        str.sortingOrder = -3;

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

        // camera
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = go.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 11f;
        cam.backgroundColor = SkyBlue;
        cam.clearFlags = CameraClearFlags.SolidColor;
        var follow = cam.gameObject.AddComponent<CatCamera>();
        follow.target = player.transform;

        BuildSky(cam);

        // menu de teste por cima do jogo (o gato so anda depois do PLAY)
        new GameObject("GameMenu").AddComponent<GameMenu>().Init(runner);
    }
}

/// Nuvem andando devagar pra esquerda; quando sai da tela, volta pela direita.
public class SkyDrift : MonoBehaviour
{
    public float speed = 0.5f;
    public float wrap = 30f; // metade da largura do "loop" das nuvens

    void Update()
    {
        var p = transform.localPosition;
        p.x -= speed * Time.deltaTime;
        if (p.x < -wrap) p.x += wrap * 2f;
        transform.localPosition = p;
    }
}

public class CatCamera : MonoBehaviour
{
    public Transform target;
    [Tooltip("Quanto a camera olha a frente do gato. Maior = gato mais pra esquerda da tela.")]
    public float ahead = 10f;
    [Tooltip("Quanto a camera mira acima do CHAO. Maior = rua e calcada mais pra baixo na tela " +
             "(menos calcada aparecendo). Da pra ajustar no Inspector durante o Play.")]
    public float height = 3.5f;
    [Tooltip("Rapidez com que a camera acompanha a descida do chao. Maior = mais grudada.")]
    public float followY = 5f;

    bool snapNext;
    /// Pula direto pra posicao certa no proximo frame (usado quando o gato volta pro inicio).
    public void Snap() => snapNext = true;

    void LateUpdate()
    {
        if (target == null) return;
        var p = transform.position;
        float tx = target.position.x + ahead;
        // segue o CHAO embaixo do gato, nao o gato: no pulo a camera nao sobe junto
        float ty = CatTerrain.Height(target.position.x) + height;
        if (snapNext) { snapNext = false; transform.position = new Vector3(tx, ty, -20f); return; }
        transform.position = new Vector3(
            tx, // horizontal travado: o gato fica sempre no mesmo lugar da tela, em qualquer velocidade
            Mathf.Lerp(p.y, ty, Time.deltaTime * followY),
            -20f);
    }
}
