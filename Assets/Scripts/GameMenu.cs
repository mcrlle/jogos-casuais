using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// Menu de TESTE (pedido do Olavo, "so pra ver como fica"): fica por cima do proprio jogo.
/// O gato fica parado no comeco da rua, as nuvens continuam andando, e os botoes aparecem.
/// - PLAY: some o menu e o gato comeca a descer.
/// - SHOP / OPTIONS: so placeholder ("Coming soon"). NAO existe sistema de loja.
/// - Caiu torto: tela "YOU FELL!" com PLAY AGAIN e MENU.
/// Textos da tela em ingles. Tudo criado por codigo, como o resto do prototipo.
public class GameMenu : MonoBehaviour
{
    CatRunner runner;
    GameObject mainPanel, soonPanel, overPanel;
    Text soonTitle, overTitle, overScore, overBest;
    const string BestKey = "CatRun.BestScore";
    const float GameOverDelay = 0.8f; // segundos de animacao de queda antes da tela
    Font font;
    Sprite rounded;

    static readonly Color ButtonColor = new Color(1f, 0.97f, 0.90f);    // miolo creme (opaco, da pra ler)
    static readonly Color ButtonBorder = new Color(0.20f, 0.33f, 0.62f); // azul em volta do botao
    static readonly Color ButtonText = new Color(0.16f, 0.22f, 0.38f);   // azul-marinho
    static readonly Color TitleColor = new Color(0.98f, 0.64f, 0.25f);   // laranja do gato
    static readonly Color TitleOutline = new Color(0.45f, 0.22f, 0.08f); // contorno marrom pra destacar

    // ancoras na tela (0..1): botoes no terco direito, titulo no alto
    static readonly Vector2 RightThird = new Vector2(5f / 6f, 0.5f);
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    static readonly Vector2 Top = new Vector2(0.5f, 1f);

    public void Init(CatRunner r)
    {
        runner = r;
        // espera a animacao de queda do gato (4 quadros a 8 fps) antes de mostrar o game over
        // (timer proprio no Update em vez de Invoke: mais facil de cancelar e de garantir)
        runner.onCrash += () => gameOverAt = Time.unscaledTime + GameOverDelay;
        Build();
        ShowMain();
    }

    // ---------- telas ----------
    void ShowMain()  { mainPanel.SetActive(true);  soonPanel.SetActive(false); overPanel.SetActive(false); }
    void HideAll()   { mainPanel.SetActive(false); soonPanel.SetActive(false); overPanel.SetActive(false); }
    void ShowSoon(string title) { soonTitle.text = title; mainPanel.SetActive(false); soonPanel.SetActive(true); }
    void ShowGameOver()
    {
        // abre a tela PRIMEIRO: se algo abaixo der erro, os botoes aparecem mesmo assim
        overPanel.SetActive(true);
        mainPanel.SetActive(false); soonPanel.SetActive(false);
        // bateu em hidrante/carro: frase em destaque no lugar do "YOU FELL!"
        if (runner.HitByObstacle)
        {
            overTitle.text = "That's why you shouldn't\nroller-skate in the street...";
            overTitle.fontSize = 84;
            overTitle.rectTransform.anchoredPosition = new Vector2(0f, 300f);
        }
        else
        {
            overTitle.text = "YOU FELL!";
            overTitle.fontSize = 120;
            overTitle.rectTransform.anchoredPosition = new Vector2(0f, 280f);
        }
        overScore.text = $"SCORE {runner.Score}";
        // recorde pessoal: fica salvo no aparelho (PlayerPrefs), sobrevive a fechar o jogo
        int best = PlayerPrefs.GetInt(BestKey, 0);
        bool newBest = runner.Score > best;
        if (newBest) { best = runner.Score; PlayerPrefs.SetInt(BestKey, best); PlayerPrefs.Save(); }
        overBest.text = newBest && best > 0 ? $"NEW BEST!  {best}" : $"BEST {best}";
        // nenhum botao selecionado: senao o espaco "aperta" o botao E reinicia pelo Update (2x)
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // ESPACO tambem comeca (menu) e reinicia (game over). Vale ao SOLTAR a tecla: apertando,
    // o gato ja leria o espaco como pulo no primeiro frame da corrida.
    // So conta se a tecla foi APERTADA com a tela ja aberta: quem morre segurando o espaco
    // (no meio do mortal) e solta depois nao pula a tela de game over sem querer.
    bool spaceArmed;
    float gameOverAt = -1f; // hora de abrir o game over (depois da animacao de queda); -1 = nada agendado
    void Update()
    {
        if (gameOverAt >= 0f && Time.unscaledTime >= gameOverAt)
        {
            gameOverAt = -1f;
            if (runner.Crashed) ShowGameOver(); // so se ainda estiver caido (nao reiniciou nesse meio tempo)
        }

        var kb = Keyboard.current;
        bool menuOpen = mainPanel.activeSelf || overPanel.activeSelf;
        if (kb == null || !menuOpen) { spaceArmed = false; return; }
        if (kb.spaceKey.wasPressedThisFrame) spaceArmed = true;
        if (!spaceArmed || !kb.spaceKey.wasReleasedThisFrame) return;
        spaceArmed = false;
        if (mainPanel.activeSelf) OnPlay();
        else OnPlayAgain();
    }

    void OnPlay()      { gameOverAt = -1f; spaceArmed = false; HideAll(); runner.StartRun(); }
    void OnPlayAgain() { gameOverAt = -1f; spaceArmed = false; HideAll(); runner.ResetToStart(); runner.StartRun(); }
    void OnMenu()      { gameOverAt = -1f; spaceArmed = false; runner.ResetToStart(); ShowMain(); }

    // ---------- montagem ----------
    void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        rounded = RoundedSprite();

        // o projeto usa so o Input System novo: o EventSystem precisa do modulo dele
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        var canvasGo = new GameObject("MenuCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        var root = canvasGo.transform;

        // menu principal: sem fundo escuro, pra ver o ceu, a rua e o gato
        mainPanel = Panel(root, "Main", false);
        Label(mainPanel.transform, "Street Kitty: Roller Skating", 96, new Vector2(0f, -120f), new Vector2(1800f, 140f), Top);
        // versao no canto de baixo a esquerda (v0.2 / v0.2-radical), pro grupo saber o que ta testando
        Label(mainPanel.transform, BuildProfile.Name, 40, new Vector2(170f, 50f), new Vector2(400f, 60f), new Vector2(0f, 0f));
        Button(mainPanel.transform, "PLAY", new Vector2(0f, 110f), OnPlay, RightThird);
        Button(mainPanel.transform, "SHOP", new Vector2(0f, 0f), () => ShowSoon("SHOP"), RightThird);
        Button(mainPanel.transform, "OPTIONS", new Vector2(0f, -110f), () => ShowSoon("OPTIONS"), RightThird);

        // placeholder de loja / opcoes
        soonPanel = Panel(root, "ComingSoon", true);
        soonTitle = Label(soonPanel.transform, "", 100, new Vector2(0f, 170f), new Vector2(1200f, 140f));
        Label(soonPanel.transform, "Coming soon", 56, new Vector2(0f, 50f), new Vector2(1000f, 90f));
        Button(soonPanel.transform, "BACK", new Vector2(0f, -110f), ShowMain);

        // game over
        overPanel = Panel(root, "GameOver", true);
        overTitle = Label(overPanel.transform, "YOU FELL!", 120, new Vector2(0f, 280f), new Vector2(1800f, 160f));
        overTitle.verticalOverflow = VerticalWrapMode.Overflow; // a frase do obstaculo tem 2 linhas
        overScore = Label(overPanel.transform, "SCORE 0", 64, new Vector2(0f, 160f), new Vector2(1000f, 90f));
        overBest = Label(overPanel.transform, "BEST 0", 44, new Vector2(0f, -200f), new Vector2(1200f, 70f));
        Button(overPanel.transform, "PLAY AGAIN", new Vector2(0f, 40f), OnPlayAgain);
        Button(overPanel.transform, "MENU", new Vector2(0f, -90f), OnMenu);
    }

    static RectTransform MakeRect(GameObject go, Transform parent, Vector2 pos, Vector2 size, Vector2 anchor)
    {
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static GameObject Panel(Transform parent, string name, bool dim)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        if (dim) go.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.15f, 0.45f);
        return go;
    }

    Text Label(Transform parent, string text, int size, Vector2 pos, Vector2 box, Vector2? anchor = null)
    {
        var go = new GameObject("Label");
        MakeRect(go, parent, pos, box, anchor ?? Center);
        var t = go.AddComponent<Text>();
        t.font = font; t.text = text; t.fontSize = size; t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter; t.color = TitleColor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.raycastTarget = false;
        var ol = go.AddComponent<Outline>();
        ol.effectColor = TitleOutline;
        ol.effectDistance = new Vector2(3f, -3f);
        return t;
    }

    void Button(Transform parent, string text, Vector2 pos, UnityEngine.Events.UnityAction onClick,
                Vector2? anchor = null)
    {
        var go = new GameObject(text + "Button");
        MakeRect(go, parent, pos, new Vector2(400f, 88f), anchor ?? Center);
        // borda azul: o proprio botao; o miolo creme fica por cima, um pouco menor
        var border = go.AddComponent<Image>();
        border.sprite = rounded; border.type = Image.Type.Sliced; border.color = ButtonBorder;

        var fillGo = new GameObject("Fill");
        var frt = fillGo.AddComponent<RectTransform>();
        frt.SetParent(go.transform, false);
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(5f, 5f); frt.offsetMax = new Vector2(-5f, -5f);
        var fill = fillGo.AddComponent<Image>();
        fill.sprite = rounded; fill.type = Image.Type.Sliced; fill.color = ButtonColor;
        fill.raycastTarget = false;

        var b = go.AddComponent<UnityEngine.UI.Button>();
        b.targetGraphic = fill; // escurece o miolo ao passar o mouse / apertar
        b.onClick.AddListener(onClick);

        var label = new GameObject("Text");
        var rt = label.AddComponent<RectTransform>();
        rt.SetParent(go.transform, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = label.AddComponent<Text>();
        t.font = font; t.text = text; t.fontSize = 42; t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter; t.color = ButtonText;
        t.raycastTarget = false;
    }

    /// Retangulo branco de cantos arredondados, fatiado (9-slice) pra esticar sem deformar.
    static Sprite RoundedSprite(int px = 64, int radius = 24)
    {
        var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < px; y++)
        for (int x = 0; x < px; x++)
        {
            float cx = Mathf.Clamp(x + 0.5f, radius, px - radius);
            float cy = Mathf.Clamp(y + 0.5f, radius, px - radius);
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d + 0.5f)));
        }
        tex.Apply();
        float b = radius + 2;
        return Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(0.5f, 0.5f), 100f,
                             0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }
}
