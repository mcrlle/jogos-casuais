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
    const float FlatMin = 80f, FlatMax = 200f;       // comprimento das retas (antes 30-120)
    // chance de MAIS UMA DESCIDA depois de uma descida: comeca em DownChanceStart e, a cada
    // descida seguida, cai um valor sorteado (StepMin..StepMax), nunca abaixo de DownChanceMin.
    // Depois de uma reta volta pro comeco.
    const float AfterFlatDownChance = 0.40f; // era 0.35 // chance de descida depois de uma reta (antes sempre vinha)
    const float DownChanceStart = 0.3f, DownChanceStepMin = 0.05f, DownChanceStepMax = 0.15f, DownChanceMin = 0.10f; // antes comecava em 0.5
    const float DownMin = 30f, DownMax = 70f;        // comprimento de cada descida (antes 40-100)
    const float FirstFlat = 60f;                     // reta do comeco: espaco pro gato patinar ate o cruzeiro
    const float SlopeMin = 0.1763f, SlopeMax = 0.8391f; // inclinacao da descida (10 a 40 graus, visual)
    const float Blend = 8f;                          // comprimento da curva de transicao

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
            // depois de reta: descida so com AfterFlatDownChance (senao emenda outra reta = rua mais longa);
            // depois de descida, sorteia mais descida com downChance
            bool flat = lastWasFlat ? rng.NextDouble() >= AfterFlatDownChance
                                    : rng.NextDouble() >= downChance;
            if (flat) downChance = DownChanceStart;
            else if (!lastWasFlat) downChance = Mathf.Max(DownChanceMin, downChance - Rand(DownChanceStepMin, DownChanceStepMax));
            segStart = segEnd;
            segEnd = segStart + (flat ? Rand(FlatMin, FlatMax) : Rand(DownMin, DownMax));
            segSlope = flat ? 0f : -Rand(SlopeMin, SlopeMax);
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
