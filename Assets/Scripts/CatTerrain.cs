using System.Collections.Generic;
using UnityEngine;

/// Terreno de rua: so DESCIDA e RETA, nunca sobe. NAO TEM FIM.
/// Trechos sorteados (reta ou descida com inclinacao variada), emendados com curva suave.
/// A altura e a inclinacao ficam numa tabela que vai CRESCENDO conforme alguem pergunta
/// por um x mais a frente (o gato andando), entao consultar e barato e nunca acaba.
public static class CatTerrain
{
    // comeco da tabela (o gato comeca em x = 0) e resolucao
    const float Start = -60f, Res = 0.1f;

    // tuning do terreno (teste)
    const int Seed = 7;
    // reformulacao 2026-12-03: mundo mais reto (ruas retas longas, descidas curtas e raras)
    const float FlatMin = 100f, FlatMax = 200f;      // comprimento das retas (antes 60-180, 80-200, 30-120)
    // CHANCE CRESCENTE (2026-12-04): depois de cada reta sorteia descida. A chance comeca em
    // DownChanceStart e sobe DownChanceStep a cada reta sem descida (0, 15, 30, 45... 100%);
    // veio descida, volta pro comeco. Loteria, mas sem buracos enormes nem descida colada.
    // Depende do BUILD (BuildProfile): Principal ~12 s entre descidas (antes ~15), BuildNow ~5 s.
    // CURRENT BEST GUESS do jogo final: ~20 s (inicio 0, passo 0.10).
    // Simulado (retas 100-200, Slope Gain 48, perda 7%):
    //   inicio 0.40, passo 0.60 -> media 5.0 s, mediana 5.3, 80% entre ~2.5 e ~7 s, maior 11 s  (BuildNow)
    //   passo 0.30 -> media 11.9 s, mediana 11.4, 80% entre ~7 e ~18 s, maior 26 s  (Principal)
    //   passo 0.40 -> media 10.3 s, mediana 10.0, 80% entre ~6 e ~15 s, maior 21 s
    //   passo 0.18 -> media 15.6 s, mediana 15.0, 80% entre ~8 e ~25 s, maior 33 s
    //   passo 0.10 -> media 21.3 s, mediana 19.3, 80% entre ~10 e ~34 s, maior 61 s (best guess)
    // (Com Slope Gain 36 / perda 20%, o passo 0.15 dava ~20 s; o gato mais rapido encurta o tempo.)
    static readonly float DownChanceStart = BuildProfile.Now ? 0.40f : 0f;
    static readonly float DownChanceStep  = BuildProfile.Now ? 0.60f : 0.30f; // principal: era 0.18 (~15 s)
    const float DownMin = 30f, DownMax = 70f;        // comprimento de cada descida (antes 40-100)
    const float FirstFlat = 60f;                     // reta do comeco: espaco pro gato patinar ate o cruzeiro
    const float SlopeMin = 0.1763f, SlopeMax = 0.4663f; // inclinacao da descida (10 a 25 graus; era ate 40, as ingremes viravam degrau)
    const float Blend = 8f;                          // comprimento da curva de transicao

    // ===== TESTE do Olavo (2026-12-04): desligar depois (TestMode = false) =====
    // So descidas de 10-25 graus, uma a cada ~5 s (reta calculada pra velocidade ~30),
    // e o grau de cada descida aparece escrito na tela (CatRunner.OnGUI).
    public static readonly bool TestMode = false; // readonly (nao const): sem aviso de "codigo inalcancavel"
    /// Mostra o grau de cada descida escrito em cima dela (independente do TestMode).
    public static readonly bool ShowDescentAngles = true;
    const float TestSlopeMin = 0.1763f, TestSlopeMax = 0.4663f; // 10 a 25 graus (antes testados 20-25, 10-15 e 10-20)
    const float TestFlat = 125f;                                // ~5 s de ciclo a ~30 de velocidade
    /// Descidas geradas (TESTE): x do comeco, x do fim, grau.
    public static readonly List<Vector3> Descents = new List<Vector3>();

    // REGRA (DESIGN): o jogador sempre ve a rua inteira na frente do gato. Pra caber na tela,
    // nenhum trecho de ViewAhead unidades pode cair mais que MaxDropInView.
    // ViewAhead = rua visivel a frente do gato (gato a 15%, zoom 1.1, celular ate 21:9 ~ 40).
    // MaxDropInView = altura da tela (20) - rua embaixo (1) - espaco do gato (4.5) - folga.
    // Descida ingreme sai CURTA; descida longa sai SUAVE. Se nao cabe nem a mais suave, vira reta.
    const float ViewAhead = 42f, MaxDropInView = 11.5f; // simulado: pior queda numa tela ~13.7 (cabe ate 14.5)
    const float DownMinShort = 10f;                  // descida ingreme pode encurtar ate isso

    // tabelas: altura, inclinacao e distancia percorrida AO LONGO da ladeira (pra textura)
    static List<float> hTab, sTab, aTab;

    // estado do sorteio dos trechos (continua de onde parou quando a tabela cresce)
    static System.Random rng;
    static float segStart, segEnd, prevSlope, segSlope;
    static bool lastWasFlat;
    static float downChance;

    static float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    /// Garante que a tabela cobre ate x (e um pouco alem).
    static void Ensure(float x)
    {
        if (hTab == null)
        {
            hTab = new List<float>(1 << 16);
            sTab = new List<float>(1 << 16);
            aTab = new List<float>(1 << 16);
            rng = new System.Random(Seed);
            // comeca com uma reta; depois o sorteio decide (ver DownChance*)
            segStart = Start; segEnd = FirstFlat; prevSlope = 0f; segSlope = 0f; lastWasFlat = true;
            downChance = DownChanceStart;
        }
        int need = Mathf.Max(2, Mathf.CeilToInt((x - Start) / Res) + 2);
        while (hTab.Count < need) Grow();
    }

    /// Calcula a proxima casa da tabela.
    static void Grow()
    {
        int i = hTab.Count;
        float x = Start + i * Res;
        while (x >= segEnd)
        {
            prevSlope = segSlope;
            // depois de reta: sorteia descida com downChance (crescente, ver DownChance*).
            // SEM DESCIDAS EMENDADAS (pedido do Olavo, 2026-12-04): depois de descida, sempre reta.
            bool flat = true;
            if (lastWasFlat)
            {
                flat = rng.NextDouble() >= downChance;
                downChance = flat ? Mathf.Min(1f, downChance + DownChanceStep) : DownChanceStart;
            }
            if (TestMode) flat = !lastWasFlat; // TESTE: reta, descida, reta, descida...
            segStart = segEnd;
            float len = flat ? Rand(FlatMin, FlatMax) : Rand(DownMin, DownMax);
            float steep = flat ? 0f : Rand(SlopeMin, SlopeMax);
            if (TestMode) { steep = flat ? 0f : Rand(TestSlopeMin, TestSlopeMax); if (flat) len = TestFlat; }
            if (!flat)
            {
                FitInView(ref len, ref steep);
                if (steep <= 0f) { flat = true; len = Rand(FlatMin, FlatMax); }
            }
            segEnd = segStart + len;
            segSlope = -steep;
            if (!flat) Descents.Add(new Vector3(segStart, segEnd, Mathf.Atan(steep) * Mathf.Rad2Deg));
            lastWasFlat = flat;
        }
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - segStart) / Blend));
        float s = Mathf.Lerp(prevSlope, segSlope, t);
        if (i == 0) { sTab.Add(s); hTab.Add(0f); aTab.Add(0f); return; }
        float dh = (sTab[i - 1] + s) * 0.5f * Res;
        sTab.Add(s);
        hTab.Add(hTab[i - 1] + dh);
        aTab.Add(aTab[i - 1] + Mathf.Sqrt(Res * Res + dh * dh));
    }

    /// Ajusta a descida nova pra caber na tela: soma o que ja caiu nos ultimos ViewAhead (descidas
    /// emendadas contam junto) com o que a nova cai dentro de ViewAhead. Passou de MaxDropInView:
    /// encurta; curta demais, suaviza; suave demais (abaixo de SlopeMin), s = 0 (vira reta).
    /// (Conta conservadora: qualquer janela que pegue o fim da anterior + o comeco desta cabe.)
    static void FitInView(ref float len, ref float s)
    {
        int n = hTab.Count - 1;
        float prevDrop = n <= 0 ? 0f : hTab[Mathf.Max(0, n - Mathf.RoundToInt(ViewAhead / Res))] - hTab[n];
        float room = Mathf.Max(0f, MaxDropInView - prevDrop);
        // + Blend/2: a curva de transicao faz a descida continuar caindo ~meio Blend depois do fim
        if (s * (Mathf.Min(len, ViewAhead) + Blend * 0.5f) <= room) return;
        len = room / s - Blend * 0.5f;
        if (len < DownMinShort) { len = DownMinShort; s = room / (DownMinShort + Blend * 0.5f); }
        if (s < SlopeMin) s = 0f;
    }

    // Ensure ANTES de pegar a tabela: na primeira consulta ela ainda e null
    static float Sample(int which, float x)
    {
        Ensure(x);
        var tab = which == 0 ? hTab : which == 1 ? sTab : aTab;
        float f = Mathf.Max(0f, (x - Start) / Res);
        int i = (int)f;
        return Mathf.Lerp(tab[i], tab[i + 1], f - i);
    }

    public static float Height(float x) => Sample(0, x);

    /// dy/dx: negativo = descendo (indo pra +x); nunca positivo
    public static float Slope(float x) => Sample(1, x);

    /// Distancia andada AO LONGO da ladeira desde o comeco (usada pra repetir a textura sem esticar).
    public static float Arc(float x) => Sample(2, x);

    public static float AngleDeg(float x) => Mathf.Atan(Slope(x)) * Mathf.Rad2Deg;

    /// Faixa que acompanha a ladeira: em cada x vai de Height(x)+bottom ate Height(x)+top.
    /// A textura se repete a cada `tile` unidades MEDIDAS AO LONGO DA LADEIRA (comprimento
    /// de arco), entao numa descida ela nao estica: so se repete mais vezes.
    /// Pedacos vizinhos emendam a textura sem costura (o u vem da distancia total, Arc).
    /// Na vertical, repete a cada `tileV` unidades (se nao passar, usa `tile`), contando a
    /// partir de `vOrigin` (passe o `bottom` pra textura comecar na base da faixa).
    public static Mesh BuildBand(float from, float to, float step, float top, float bottom, float tile,
                                 float tileV = -1f, float vOrigin = 0f)
    {
        if (tileV <= 0f) tileV = tile;
        int n = Mathf.CeilToInt((to - from) / step) + 1;
        var v = new Vector3[n * 2];
        var uv = new Vector2[n * 2];
        var t = new int[(n - 1) * 6];
        // tira voltas inteiras da textura do u (nao muda o desenho, so evita numeros enormes)
        float uBase = Mathf.Floor(Arc(from) / tile) * tile;
        for (int i = 0; i < n; i++)
        {
            float x = Mathf.Min(from + i * step, to);
            float h = Height(x);
            float u = (Arc(x) - uBase) / tile;
            v[i * 2]      = new Vector3(x, h + top, 0f);
            v[i * 2 + 1]  = new Vector3(x, h + bottom, 0f);
            uv[i * 2]     = new Vector2(u, (top - vOrigin) / tileV);
            uv[i * 2 + 1] = new Vector2(u, (bottom - vOrigin) / tileV);
        }
        for (int i = 0; i < n - 1; i++)
        {
            int o = i * 6, b = i * 2;
            t[o]=b; t[o+1]=b+2; t[o+2]=b+1;
            t[o+3]=b+1; t[o+4]=b+2; t[o+5]=b+3;
        }
        var m = new Mesh { name = "CatTerrainBand" };
        m.vertices = v; m.uv = uv; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }
}
