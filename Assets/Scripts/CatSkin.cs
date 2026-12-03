using UnityEngine;

/// Troca o desenho do gato conforme o estado (pedido do Olavo):
/// - no chao: passada (8 frames em loop) quando empurrando; DESLIZE descendo ou acima do cruzeiro
/// - tocou pra pular: AGACHADO por um instante (o pulo ja saiu, so o desenho)
/// - no ar sem girar: ESTICADO
/// - no ar girando (segurando): ENCOLHIDO
/// - tocou o chao: ATERRISSANDO por um instante, depois volta pra passada
/// - parado (menu / game over): sprite parado
public class CatSkin : MonoBehaviour
{
    public CatRunner runner;
    public Sprite idle;
    public Sprite[] stride;
    [Tooltip("Frames por segundo da passada.")]
    public float strideFps = 10f;

    [Header("Pulo")]
    public Sprite crouch;   // agachado (saida do pulo)
    public Sprite stretch;  // esticado (no ar sem girar)
    public Sprite tuck;     // encolhido (girando)
    public Sprite land;     // aterrissando
    public Sprite glide;    // deslizando (descida / acima do cruzeiro)
    [Tooltip("Segundos no agachado logo depois de tocar.")]
    public float crouchTime = 0f;   // TESTE do Olavo: desligado (antes 0.08)
    [Tooltip("Segurando o botao por esse tempo depois do pulo = encolhe. Toque mais curto que isso fica so esticado.")]
    public float tuckDelay = 0.1f;
    [Tooltip("Segundos no aterrissando antes de voltar pra passada.")]
    public float landTime = 0f;     // TESTE do Olavo: desligado (antes 0.12)

    [Header("Queda (pouso torto ou obstaculo)")]
    public Sprite[] crash;          // 4 quadros: bate, tomba, chao, deitado tonto
    public float crashFps = 8f;     // toca uma vez e fica no ultimo quadro

    SpriteRenderer sr;
    float t, airT, groundT, crashT;
    bool wasGrounded = true, releasedSinceJump;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void LateUpdate()
    {
        if (runner != null && runner.Crashed && crash != null && crash.Length > 0)
        {
            crashT += Time.deltaTime;
            sr.sprite = crash[Mathf.Min(crash.Length - 1, (int)(crashT * crashFps))];
            return;
        }
        crashT = 0f;

        if (runner == null || !runner.running)
        {
            t = 0f; wasGrounded = true; groundT = 99f;
            if (idle != null) sr.sprite = idle;
            return;
        }

        bool grounded = runner.Grounded;
        if (grounded != wasGrounded) { airT = 0f; groundT = 0f; releasedSinceJump = false; if (grounded) t = 0f; }
        wasGrounded = grounded;

        if (!grounded)
        {
            airT += Time.deltaTime;
            // segurando desde o toque do pulo = encolhido direto (sem passar pelo esticado);
            // soltou = esticado; apertou de novo e girou = encolhido
            if (!runner.Held) releasedSinceJump = true;
            // espera tuckDelay antes de encolher: um toque rapido (aperta e solta) nao pisca o encolhido
            bool tucked = (!releasedSinceJump && runner.Held && airT >= tuckDelay) || runner.Spinning;
            Sprite s = airT < crouchTime ? crouch : tucked ? tuck : stretch;
            sr.sprite = s != null ? s : idle;
            return;
        }

        groundT += Time.deltaTime;
        if (groundT < landTime && land != null) { sr.sprite = land; return; }

        // deslize: descendo ou embalado acima do cruzeiro (nao precisa empurrar)
        if (glide != null && runner.Gliding) { sr.sprite = glide; return; }

        if (stride == null || stride.Length == 0) { sr.sprite = idle; return; }
        t += Time.deltaTime * strideFps;
        sr.sprite = stride[(int)t % stride.Length];
    }
}
