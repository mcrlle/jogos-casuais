using System.Collections.Generic;
using UnityEngine;

/// OBSTACULOS (TESTE, 2026-12-04): hidrante parado e carro vindo na direcao do gato.
/// Criado pelo CatBootstrap. Bateu = mesma coisa do pouso ruim (game over), so pro teste;
/// pousar em cima do carro tambem conta como batida (DESIGN: TBD).
///
/// QUANDO vem o proximo (processo de Poisson com respiro garantido):
///     T = minGap - media * ln(1 - U)        U = sorteio 0..1
/// Sorteado em SEGUNDOS: o obstaculo nasce fora da tela, na direita, e chega no gato ~T s
/// depois do anterior, em qualquer velocidade (truque do Canabalt: espaco em tempo, nao distancia).
///
/// ONDAS (trechos calmos e apertados): a media respira com um ruido lento (Perlin):
///     media(t) = meanExtra * (1 + waveAmp * (2*ruido(t/wavePeriod) - 1))
///
/// QUAL vem (hidrante ou carro): comeca 50/50; a cada repeticao do mesmo tipo, a chance do
/// OUTRO sobe:  P(outro) = typeStart + typeStep * (seguidos - 1), ate 100%.
/// Com 50% e +15: sai 1 so 50%, 2 seguidos 33%, 3 seguidos 14%, 4+ 3%. Metade de cada no total.
public class CatObstacles : MonoBehaviour
{
    public CatRunner runner;
    public Sprite hydrant;
    public Sprite[] carFrames;

    [Header("Quando vem (segundos)")]
    [Tooltip("Respiro garantido entre dois obstaculos chegando no gato.")]
    public float minGap = 1.5f;
    [Tooltip("Espera extra media (sorteada) por cima do respiro. Media total = minGap + isso.")]
    public float meanExtra = 2.5f;
    [Tooltip("Segundos do comeco da corrida sem obstaculo.")]
    public float safeStart = 1.5f; // era 5, depois 3
    [Tooltip("Sorteio proprio do PRIMEIRO obstaculo, depois da largada: espera media (s). Curtinho, pra largada nao demorar.")]
    public float firstMean = 1f;
    [Tooltip("Teto do sorteio do primeiro obstaculo (s).")]
    public float firstMax = 2f;
    [Tooltip("Teto da espera extra: nunca mais que isso x a media (corta a cauda longa). 0 = sem teto.")]
    public float maxGapMult = 2f; // espera extra no maximo 5 s: intervalo sempre entre 1.5 e 6.5 s

    [Header("Ondas (calmo / apertado)")]
    [Tooltip("Quanto a media varia: 0.5 = de 50% a 150% da espera extra.")]
    [Range(0f, 1f)] public float waveAmp = 0.5f;
    [Tooltip("Duracao aproximada de uma onda, em segundos.")]
    public float wavePeriod = 30f;

    [Header("Qual vem (hidrante x carro)")]
    [Tooltip("Chance do OUTRO tipo depois de 1 do mesmo (0.5 = moeda justa).")]
    [Range(0f, 1f)] public float typeStart = 0.5f;
    [Tooltip("Quanto a chance do outro sobe a cada repeticao.")]
    [Range(0f, 1f)] public float typeStep = 0.15f;

    [Header("Tamanho e carro")]
    public float hydrantHeight = 2f;     // pulo do gato sobe ~4.4 (era 1.3, depois 3)
    public float carHeight = 3f;         // era 2
    public float carSpeed = 8f;          // anda pra esquerda, na direcao do gato
    public float carFps = 10f;
    [Tooltip("Hitbox menor que o desenho (perdoa raspadinha). 0.8 = 80% do desenho.")]
    [Range(0.3f, 1f)] public float hitShrink = 0.8f;
    public float catHitRadius = 0.6f;

    class Obs
    {
        public Transform t; public SpriteRenderer sr; public bool car;
        public float x, w, h; // h = altura no mundo, w = largura
    }
    readonly List<Obs> live = new List<Obs>();
    System.Random rng = new System.Random();
    float elapsed, timer, lastArrival = -99f, noiseSeed;
    int lastType = -1, streak; // 0 = hidrante, 1 = carro

    void Start() { runner.onReset += Clear; Clear(); }

    float Rand() => (float)rng.NextDouble();

    public void Clear()
    {
        foreach (var o in live) if (o.t != null) Destroy(o.t.gameObject);
        live.Clear();
        rng = new System.Random();
        elapsed = 0f; lastArrival = -99f; lastType = -1; streak = 0;
        noiseSeed = Rand() * 1000f;
        // primeiro obstaculo: mesma loteria (exponencial), mas curtinha e com teto
        timer = Mathf.Min(firstMax, -firstMean * Mathf.Log(1f - Rand() * 0.9999f));
    }

    float NextGap()
    {
        float wave = 1f + waveAmp * (2f * Mathf.PerlinNoise(elapsed / Mathf.Max(1f, wavePeriod), noiseSeed) - 1f);
        float mean = Mathf.Max(0f, meanExtra * wave);
        float extra = -mean * Mathf.Log(1f - Rand() * 0.9999f);
        if (maxGapMult > 0f) extra = Mathf.Min(extra, meanExtra * maxGapMult);
        return minGap + extra;
    }

    int PickType()
    {
        if (lastType < 0) return Rand() < 0.5f ? 0 : 1;
        float pOther = Mathf.Min(1f, typeStart + typeStep * (streak - 1));
        return Rand() < pOther ? 1 - lastType : lastType;
    }

    void Update()
    {
        if (runner == null || !runner.running) return; // menu / game over: tudo para
        float dt = Time.deltaTime;
        elapsed += dt;
        float catX = runner.transform.position.x;

        // carros andam e animam
        foreach (var o in live)
        {
            if (!o.car) continue;
            o.x -= carSpeed * dt;
            if (carFrames != null && carFrames.Length > 0)
                o.sr.sprite = carFrames[(int)(elapsed * carFps) % carFrames.Length];
            Place(o);
        }

        // sorteio do proximo
        if (elapsed >= safeStart)
        {
            timer -= dt;
            if (timer <= 0f) TrySpawn(catX);
        }

        // batida e limpeza
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var o = live[i];
            if (o.x < catX - 30f) { Destroy(o.t.gameObject); live.RemoveAt(i); continue; }
            if (Hits(o)) { runner.HitObstacle(); return; }
        }
    }

    void TrySpawn(float catX)
    {
        var cam = Camera.main;
        float spawnX = cam != null ? cam.transform.position.x + cam.orthographicSize * cam.aspect + 4f : catX + 50f;
        int type = PickType();
        if (type == 1 && (carFrames == null || carFrames.Length == 0)) type = 0;
        if (type == 0 && hydrant == null) return;

        // justica: o carro chega mais rapido (velocidades somam). Se ia chegar colado no
        // anterior (menos que minGap), espera um pouquinho e tenta de novo, sem mudar o tipo.
        float closing = Mathf.Max(1f, runner.Speed + (type == 1 ? carSpeed : 0f));
        float arrival = elapsed + (spawnX - catX) / closing;
        if (arrival < lastArrival + minGap) { timer = 0.1f; return; }

        if (type == lastType) streak++; else { lastType = type; streak = 1; }
        lastArrival = arrival;
        timer = NextGap();
        Spawn(type == 1, spawnX);
    }

    void Spawn(bool car, float x)
    {
        var go = new GameObject(car ? "Carro" : "Hidrante");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = car ? carFrames[0] : hydrant;
        sr.sortingOrder = -1; // na frente da rua (-3), atras do gato (0): ele passa por cima
        float s = (car ? carHeight : hydrantHeight) / Mathf.Max(0.01f, sr.sprite.bounds.size.y);
        go.transform.localScale = new Vector3(s, s, 1f);
        var o = new Obs { t = go.transform, sr = sr, car = car, x = x,
                          h = sr.sprite.bounds.size.y * s, w = sr.sprite.bounds.size.x * s };
        Place(o);
        live.Add(o);
    }

    void Place(Obs o)
    {
        // pivo no pe: hidrante fica em pe (vertical), carro inclina com a rua
        float y = CatTerrain.Height(o.x);
        float a = o.car ? CatTerrain.AngleDeg(o.x) : 0f;
        o.t.SetPositionAndRotation(new Vector3(o.x, y, -0.5f), Quaternion.Euler(0f, 0f, a));
    }

    bool Hits(Obs o)
    {
        // gato = dois circulos (corpo e perto dos patins), testados na caixa do obstaculo
        // (no espaco dele, ja que o carro inclina). Caixa encolhida por hitShrink.
        var cat = runner.transform;
        Vector3 c1 = cat.position;
        Vector3 c2 = cat.position + cat.rotation * new Vector3(0f, -0.8f, 0f);
        float hw = o.w * 0.5f * hitShrink, hh = o.h * hitShrink;
        return CircleBox(o.t.InverseTransformPoint(c1), hw, hh, o) ||
               CircleBox(o.t.InverseTransformPoint(c2), hw, hh, o);
    }

    bool CircleBox(Vector3 local, float hw, float hh, Obs o)
    {
        // InverseTransformPoint divide pela escala: volta pro tamanho do mundo
        float s = o.t.localScale.x;
        float lx = local.x * s, ly = local.y * s;
        float cx = Mathf.Clamp(lx, -hw, hw), cy = Mathf.Clamp(ly, 0f, hh);
        float dx = lx - cx, dy = ly - cy;
        return dx * dx + dy * dy < catHitRadius * catHitRadius;
    }
}
