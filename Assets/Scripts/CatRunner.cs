using UnityEngine;
using UnityEngine.InputSystem;

/// Prototipo do movimento: pular, (girar), aterrissar pelo angulo, terreno so desce ou reto.
///
/// VELOCIDADE (DESIGN.md, reformulacao 2026-12-03): velocidade = PATINADA + EXTRA DA DESCIDA + BOOST
/// - Patinada: o gato empurra com as pernas (no chao) ate o CRUZEIRO. Sai do 0 no comeco da
///   corrida; acelera forte no inicio e suaviza perto do cruzeiro. No ar nao empurra.
/// - Extra da descida: cresce na ladeira e, na reta, volta pro cruzeiro DEVAGAR (queda percentual).
/// - Extra do boost: aterrissar com rotacao completa da um boost BEM TEMPORARIO.
public class CatRunner : MonoBehaviour
{
    [Header("Patinada (o gato empurra ate o cruzeiro)")]
    public float cruiseSpeed = 25f;  // velocidade que o gato sustenta patinando na reta (era base 15)
    public float pushAccel = 30f;    // aceleracao parado; diminui conforme chega perto do cruzeiro
    public float pushMin = 6f;       // aceleracao minima perto do cruzeiro (pra nao demorar a chegar)
    public bool limitSpeed = true;   // desligado = sem teto de velocidade
    public float maxSpeed = 50f;     // teto (so vale se limitSpeed estiver ligado)

    [Header("Extra da descida (volta aos poucos)")]
    public float slopeGain = 48f;          // quanto a descida soma por segundo (x inclinacao) (era 12, depois 36; 48 em 2026-12-04)
    public float gainKneeDeg = 10f;        // ate esse angulo a ladeira acelera pelo angulo real
    public float gainAngleScale = 0.567f;  // acima dele, cada grau na tela vale isso (40 na tela -> 27)
    [Range(0.01f, 3f)]
    public float slopeReturn = 0.07f; // fracao do extra que some por segundo na reta (era 0.2, antes 0.4)

    [Header("Extra do boost (bem temporario)")]
    public float landBoost = 6f;     // quanto o boost soma ao aterrissar com rotacao completa
    public float boostHold = 1.0f;   // segundos com o boost cheio (era 0.8)
    public float boostFall = 3.0f;   // segundos pra cair de cheio ate zero: 6 em 3 s = 2/s (era 1.0 = 6/s)

    [Header("Pulo (DESIGN: tocou, pulou; altura sempre a mesma, nao carrega)")]
    public float jumpForce = 14.52f; // era 12, depois 13.2; +10% de novo (2026-12-04, obstaculos)    // velocidade vertical do pulo (sempre igual)
    public float gravity = 24f;      // menor = mais tempo no ar
    [Range(0f, 1f)]
    public float jumpSlopeCarry = 0.25f; // ja testados: 0.85, 0.6, 0.5, 0.2
    public bool screenCeiling = true;    // PROVISORIO: teto invisivel no topo da tela (o gato nunca sai por cima)
    public float ceilingMargin = 0.8f;   // folga entre o topo do gato e o topo da tela
    public float catHalfHeight = 1.6f;   // do centro do gato ate o topo da cabeca
    public float jumpGapMax = 10f;
    public float followLookAhead = 10f;  // distancia a frente que o acompanhamento olha (comeca a soltar antes da ladeira acabar)
    public float followSmooth = 6f;      // rapidez com que o acompanhamento se ajusta quando a ladeira muda embaixo (no ar)       // teto do afastamento do chao no pulo de descida (a queda do chao que o gato nao acompanha) // quanto da descida o gato guarda ao pular (1 = pulo igual a reta, 0 = sai reto e fica no alto)

    [Header("Manobra e aterrissagem")]
    public bool enableFlip = true;      // segurar no ar = backflip (liberado de novo pelo Olavo)
    public float flipSpeed = 251f;      // era 450 -> 405 -> 385 -> 346 -> 311 (dificultando o mortal na reta) -> 279 (2026-12-04: compensa o pulo +10%) -> 251 (-10%, giro maximo na reta ~266 graus)      // graus/s do backflip (era 200: nao dava volta completa numa reta) (positivo = anti-horario = backflip indo pra direita)
    public float flipHoldDelay = 0.15f; // segundos segurando antes do flip comecar: toque rapido = so pula
    public float landTolerance = 45f;   // leniency: erro de angulo perdoado na aterrissagem, em graus (na reta)
    public float slopeToleranceBonus = 15f; // graus a mais de perdao numa descida de 40 (proporcional a ladeira)
    [Tooltip("Altura acima dos patins onde fica o centro de giro do mortal (definido pelo CatBootstrap).")]
    public float pivotHeight = 1f;

    // DESIGN.md TBD "consequencia da aterrissagem ruim": fica trocavel aqui ate o Olavo decidir.
    public enum BadLanding { Restart, LoseExtra }
    [Tooltip("Restart = aterrissou torto, fim da corrida (tela Play Again / Menu). LoseExtra = perde todo o extra e segue correndo.")]
    public BadLanding badLanding = BadLanding.Restart;

    float x, y, vy, followVy, angle, angVel, heldTime, airRotation;
    float skate, slopeExtra, boostExtra, boostTimer;
    float flatTimer, flatSum; int flatCount; bool inDescent; // TESTE: tempo de reta entre descidas
    /// Media de segundos de reta antes de cada descida nesta corrida (0 se nenhuma descida ainda).
    public float AvgFlatTime => flatCount > 0 ? flatSum / flatCount : 0f;
    public int FlatCount => flatCount;
    bool grounded = true, wasHeld;
    int falls;

    [Tooltip("Falso = gato parado (menu ou game over). O GameMenu liga quando aperta Play.")]
    public bool running = false;
    /// Chamado quando o gato aterrissa torto no modo Restart (o GameMenu mostra o game over).
    public System.Action onCrash;

    public float Speed
    {
        get
        {
            float s = skate + slopeExtra + boostExtra;
            return limitSpeed ? Mathf.Min(s, maxSpeed) : s;
        }
    }
    public bool Grounded => grounded;
    /// Desenho de deslize: SO descendo (pedido do Olavo).
    public bool Gliding => CatTerrain.Slope(x) < -0.01f;
    public bool Spinning => angVel != 0f; // girando agora (segurando no ar)
    public bool Held => wasHeld;          // botao apertado neste frame
    public float LastLandDiff { get; private set; }
    public int Score { get; private set; }   // pontos da corrida (zera no ResetToStart)
    public int flipPoints = 100;             // pontos por mortal (por volta completa)
    public float LastLandTolerance { get; private set; } = 45f;

    static bool Pressed()
    {
        if (Mouse.current != null && Mouse.current.leftButton.isPressed) return true;
        if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) return true;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed) return true;
        return false;
    }

    void Start() { y = CatTerrain.Height(x); angle = CatTerrain.AngleDeg(x); }

    void Update()
    {
        float dt = Time.deltaTime;
        bool held = Pressed();

        // parado (menu / game over): so acompanha o toque, pra o clique do botao nao virar pulo
        if (!running)
        {
            wasHeld = held; heldTime = 0f;
            // caiu (animacao de queda): se bateu no ar, termina de cair ate o chao, deitado na ladeira
            if (crashed)
            {
                float g = CatTerrain.Height(x);
                if (y > g) { vy -= gravity * dt; y = Mathf.Max(g, y + vy * dt); }
                else { y = g; vy = 0f; }
                angle = CatTerrain.AngleDeg(x);
            }
            Place(); return;
        }

        heldTime = held ? heldTime + dt : 0f;

        UpdateBoost(dt);

        // extra da descida: vale no chao E no ar (no ar segue a ladeira que esta embaixo do gato,
        // pra pular nao custar velocidade - pedido do Olavo)
        UpdateSlopeExtra(dt);

        // TESTE do Olavo: tempo de reta ate a proxima descida. Conta na reta; na descida fica
        // congelado mostrando o tempo da reta anterior; zera quando chega na reta nova.
        bool onFlat = CatTerrain.Slope(x) > -0.01f;
        if (onFlat)
        {
            if (inDescent) { flatTimer = 0f; inDescent = false; }
            flatTimer += dt;
        }
        else if (!inDescent) { flatSum += flatTimer; flatCount++; inDescent = true; }

        if (grounded)
        {
            // patinada: empurra ate o cruzeiro (forte parado, suave perto dele). So no chao.
            if (skate < cruiseSpeed)
                skate = Mathf.Min(cruiseSpeed, skate + Mathf.Max(pushMin, pushAccel * (1f - skate / cruiseSpeed)) * dt);
            x += Speed * dt;
            y = CatTerrain.Height(x);
            angle = CatTerrain.AngleDeg(x);

            if (held && !wasHeld) Jump();               // tocou (borda do toque) = pula na hora
        }
        else
        {
            // no ar a velocidade horizontal segue a ladeira embaixo (UpdateSlopeExtra)
            vy -= gravity * dt;
            x += Speed * dt;
            // acompanhamento da ladeira segue o chao ATUAL embaixo do gato (suave): quando a
            // descida vira reta, ele para de descer junto em vez de continuar caindo como na ladeira
            followVy = Mathf.Lerp(followVy, FollowTarget(), Time.deltaTime * followSmooth);
            y += (vy + followVy) * dt;

            // PROVISORIO: teto invisivel no topo da tela, que acompanha a camera. O gato bate nele
            // e nao sai por cima; se o teto desce (camera seguindo a ladeira), empurra o gato junto.
            if (screenCeiling)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    float ceiling = cam.transform.position.y + cam.orthographicSize - catHalfHeight - ceilingMargin;
                    if (y > ceiling) { y = ceiling; if (vy + followVy > 0f) vy = -followVy; }
                }
            }

            // DESIGN: soltar = para de girar NA HORA (sem inercia), pra o jogador controlar o angulo
            angVel = (enableFlip && held && heldTime >= flipHoldDelay) ? flipSpeed : 0f;
            angle += angVel * dt;
            airRotation += Mathf.Abs(angVel) * dt;

            // no ar (x, y) e o CENTRO do corpo. Onde os PATINS estariam se o gato pousasse agora, em pe na ladeira: o centro fica
            // pivotHeight acima deles, na direcao perpendicular ao chao. Pousa quando o centro
            // chega nessa altura, e passa a usar os patins como referencia SEM pular de lugar
            // (antes o centro virava patins direto e o gato/camera davam um tranco).
            float a = CatTerrain.AngleDeg(x) * Mathf.Deg2Rad;
            float feetX = x + Mathf.Sin(a) * pivotHeight;
            float ground = CatTerrain.Height(feetX);
            if (y <= ground + Mathf.Cos(a) * pivotHeight && vy + followVy < 0f) Land(ground, feetX);
        }

        wasHeld = held;
        Place();
    }

    /// Extra da descida: ganha proporcional a inclinacao embaixo do gato, perde uma porcentagem
    /// so fora da descida. Roda no chao e no ar.
    void UpdateSlopeExtra(float dt)
    {
        float downhill = Mathf.Max(0f, -CatTerrain.Slope(x));
        // a ladeira e desenhada mais ingreme do que acelera (pedido do Olavo: so visual).
        // Ate gainKneeDeg acelera pelo angulo real; acima disso, cada grau vale gainAngleScale.
        // Padrao: 10 graus = 10, 40 graus na tela = 10 + 30*0.567 = 27 (mesma faixa 10-27 de antes).
        float realAngle = Mathf.Atan(downhill) * Mathf.Rad2Deg;
        float gainAngle = realAngle <= gainKneeDeg ? realAngle
                        : gainKneeDeg + (realAngle - gainKneeDeg) * gainAngleScale;
        slopeExtra += Mathf.Tan(gainAngle * Mathf.Deg2Rad) * slopeGain * dt;
        // so perde fora da descida: descendo, qualquer inclinacao soma (DESIGN: desce acelera,
        // depois volta a base aos poucos)
        if (downhill <= 0.001f) slopeExtra -= slopeExtra * slopeReturn * dt;
        slopeExtra = Mathf.Max(0f, slopeExtra);
    }

    /// Posiciona o desenho a partir da fisica (x, y, angle).
    void Place()
    {
        var rot = Quaternion.Euler(0f, 0f, angle);
        if (grounded)
        {
            // no chao (x, y) = ponto dos PATINS; o centro fica pivotHeight acima, na direcao
            // da cabeca, entao os patins ficam colados na ladeira
            transform.position = new Vector3(x, y, 0f) + rot * new Vector3(0f, pivotHeight, 0f);
        }
        else
        {
            // no ar o corpo gira em volta do proprio centro (mortal de verdade)
            transform.position = new Vector3(x, y, 0f);
        }
        transform.rotation = rot;
    }

    /// Boost: fica cheio por boostHold segundos, depois cai em linha reta ate zero em boostFall.
    void UpdateBoost(float dt)
    {
        if (boostExtra <= 0f) return;
        boostTimer += dt;
        if (boostTimer > boostHold)
        {
            float rate = landBoost / Mathf.Max(0.01f, boostFall);
            boostExtra = Mathf.Max(0f, boostExtra - rate * dt);
        }
    }

    /// Pulo uniforme: sempre a mesma forca, sem carga e sem bonus de ladeira.
    void Jump()
    {
        // troca o ponto de referencia: dos patins pro centro do corpo (no ar gira em volta dele)
        Vector3 center = new Vector3(x, y, 0f) + Quaternion.Euler(0f, 0f, angle) * new Vector3(0f, pivotHeight, 0f);
        x = center.x; y = center.y;
        // guarda parte da descida que ja tinha: sem isso, pulando numa ladeira ingreme e rapida
        // o chao cai embaixo do gato e ele fica la no alto (saia da tela)
        // o pulo em si (vy) e sempre igual; o acompanhamento da ladeira (followVy) e separado
        // e recalculado a cada frame no ar, olhando o chao que esta embaixo naquele momento
        vy = jumpForce; followVy = FollowTarget(); grounded = false; airRotation = 0f;    }

    /// Quanto o gato desce junto com a ladeira por segundo, no ar. O chao cai embaixo dele
    /// velocidade x inclinacao por segundo; a parte que ele NAO acompanha vira distancia do chao
    /// (com teto jumpGapMax). Na reta da zero: so sobra o arco normal do pulo.
    float FollowTarget()
    {
        // olha um trecho A FRENTE (media da inclinacao de x ate x + followLookAhead): perto do
        // fim da ladeira a reta ja entra na media e o acompanhamento comeca a soltar antes de chegar
        const int Samples = 6;
        float slope = 0f;
        for (int i = 0; i < Samples; i++)
            slope += Mathf.Max(0f, -CatTerrain.Slope(x + followLookAhead * i / (Samples - 1)));
        slope /= Samples;
        float groundFall = Speed * slope;
        float gap = Mathf.Min((1f - jumpSlopeCarry) * groundFall, jumpGapMax);
        return -(groundFall - gap);
    }

    void Land(float ground, float feetX)
    {
        float terrainAngle = CatTerrain.AngleDeg(feetX);
        float diff = Mathf.Abs(Mathf.DeltaAngle(angle, terrainAngle));
        LastLandDiff = diff;
        // tolerancia cresce com a ladeira: 45 na reta, ~60 numa descida de 40 graus
        float tol = landTolerance + slopeToleranceBonus * Mathf.Clamp01(Mathf.Abs(terrainAngle) / 40f);
        LastLandTolerance = tol;

        // modo Restart: congela o gato torto onde caiu e avisa o menu (Play Again / Menu)
        if (diff >= tol && badLanding == BadLanding.Restart) { Crash(); return; }

        x = feetX; y = ground; grounded = true; vy = 0f; // centro -> patins sem mudar de lugar
        if (diff >= tol)
        {
            slopeExtra = 0f; boostExtra = 0f;        // LoseExtra: volta pro cruzeiro
        }
        else if (airRotation >= 360f - landTolerance)
        {
            // pontos: 100 por volta completa, multiplicado pelo numero de voltas
            // (simples 100, duplo 2x2 = 400, triplo 3x3 = 900)
            int flips = Mathf.FloorToInt((airRotation + landTolerance) / 360f);
            Score += flipPoints * flips * flips;
            // DESIGN: aterrissar com rotacao completa da boost (so acontece com o flip ligado)
            boostExtra = landBoost; boostTimer = 0f;
        }

        angle = terrainAngle; angVel = 0f;
    }

    void Crash()
    {
        falls++;
        running = false; angVel = 0f; vy = 0f;
        // animacao de queda (CatSkin): passa pro ponto dos patins e cai ate o chao se estava no ar
        crashed = true;
        if (!grounded) { y -= pivotHeight; grounded = true; }
        angle = CatTerrain.AngleDeg(x);
        onCrash?.Invoke();
    }

    bool crashed;
    /// Caiu (pouso torto ou obstaculo) e ainda nao recomecou: o CatSkin toca a animacao de queda.
    public bool Crashed => crashed;

    /// Bateu num obstaculo (CatObstacles). TESTE: igual ao pouso ruim, fim da corrida.
    public void HitObstacle() { if (running) { HitByObstacle = true; Crash(); } }
    /// A ultima queda foi batida em obstaculo (true) ou pouso torto (false). O GameMenu muda a frase.
    public bool HitByObstacle { get; private set; }

    /// Chamado quando o gato volta pro comeco (os obstaculos se limpam).
    public System.Action onReset;

    /// Comeca a correr (botao Play / Play Again).
    public void StartRun() { running = true; HitByObstacle = false; crashed = false; }

    /// Volta pro comeco da rua, parado.
    public void ResetToStart()
    {
        running = false;
        x = 0f; y = CatTerrain.Height(x); vy = 0f;
        skate = 0f; slopeExtra = 0f; boostExtra = 0f; grounded = true; Score = 0; crashed = false;
        flatTimer = 0f; flatSum = 0f; flatCount = 0; inDescent = false;
        angle = CatTerrain.AngleDeg(x); angVel = 0f;
        var cam = Camera.main != null ? Camera.main.GetComponent<CatCamera>() : null;
        if (cam != null) cam.Snap();
        onReset?.Invoke();
    }

    [Tooltip("Mostra os textos de debug no canto da tela (velocidade, angulo, quedas...).")]
    public bool showDebug = false; // escondido por enquanto (pedido do Olavo)

    public bool showSpeed = true; // velocidade sempre no canto superior esquerdo (teste do Olavo)

    void OnGUI()
    {
        if (showSpeed)
        {
            var sp = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Bold };
            var r = new Rect(16, 12, 300, 32);
            sp.normal.textColor = Color.black; GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), $"speed {Speed:0.0}", sp);
            sp.normal.textColor = Color.white; GUI.Label(r, $"speed {Speed:0.0}", sp);
            // TESTE: timer da reta ate a proxima descida
            var rt = new Rect(16, 40, 300, 32);
            sp.normal.textColor = Color.black; GUI.Label(new Rect(rt.x + 2, rt.y + 2, rt.width, rt.height), $"reta {flatTimer:0.0}s", sp);
            sp.normal.textColor = Color.white; GUI.Label(rt, $"reta {flatTimer:0.0}s", sp);
            // pontos no canto superior direito, mesmo tamanho
            sp.alignment = TextAnchor.UpperRight;
            var rs = new Rect(Screen.width - 316, 12, 300, 32);
            sp.normal.textColor = Color.black; GUI.Label(new Rect(rs.x + 2, rs.y + 2, rs.width, rs.height), $"score {Score}", sp);
            sp.normal.textColor = Color.white; GUI.Label(rs, $"score {Score}", sp);
        }
        // TESTE do Olavo (CatTerrain.ShowDescentAngles): grau de cada descida escrito em cima dela
        if (CatTerrain.ShowDescentAngles && Camera.main != null)
        {
            var cam = Camera.main;
            var tst = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            foreach (var d in CatTerrain.Descents)
            {
                float mid = (d.x + d.y) * 0.5f;
                Vector3 sp3 = cam.WorldToScreenPoint(new Vector3(mid, CatTerrain.Height(d.x) + 2.5f, 0f));
                if (sp3.x < -100 || sp3.x > Screen.width + 100) continue;
                var r = new Rect(sp3.x - 60, Screen.height - sp3.y - 20, 120, 40);
                tst.normal.textColor = Color.black; GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), $"{d.z:0.0}°", tst);
                tst.normal.textColor = Color.yellow; GUI.Label(r, $"{d.z:0.0}°", tst);
            }
        }
        if (!showDebug) return;
        var st = new GUIStyle(GUI.skin.label) { fontSize = 20 };
        GUI.Label(new Rect(16, 12, 900, 30),
            $"velocidade  {Speed:0.0}   =  patinada {skate:0.0}  +  descida {slopeExtra:0.0}  +  boost {boostExtra:0.0}", st);
        GUI.Label(new Rect(16, 40, 600, 30), $"inclinacao  {CatTerrain.AngleDeg(x):0.0}deg", st);
        GUI.Label(new Rect(16, 68, 600, 30), grounded ? "" : "NO AR", st);
        GUI.Label(new Rect(16, 96, 900, 30), $"ultimo pouso  {LastLandDiff:0}deg de erro  (limite {LastLandTolerance:0})   quedas {falls}", st);
        GUI.Label(new Rect(16, 132, 700, 30), "tocar = pular  ·  segurar no ar = backflip  ·  pousou torto = volta pro inicio", st);
    }
}
