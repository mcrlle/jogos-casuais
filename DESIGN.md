# CatRun — Design

(Nome antigo: Cat Runner.)

## Pitch
Um gato de patins atravessando um subúrbio. Você só pula, e no ar gira. Aterrissou
bem, a combo cresce. Errou, paga o preço.

## Formato
- **Gênero:** auto-runner casual para mobile.
- **Orientação:** horizontal (landscape).
- **Câmera:** visão lateral 2D.
- **Personagem:** um gato de patins.
- **Cenário:** subúrbio de cidade (ruas em ladeira, calçadas, rampas, telhados baixos,
  cercas, carros parados: o equivalente urbano das encostas do Alto).

## Vibe
Meio-termo entre runner frenético e relaxado. O mesmo jogo serve para dois modos de
jogar, sem mudar as regras:
- **Para relaxar:** pular, deslizar, curtir o ritmo. Sem girar, o risco é baixo.
- **Para bater recorde:** girar mais, encadear combos, arriscar aterrissagens apertadas.

O jogador escolhe a intensidade **pela quantidade de risco que assume**, não por um
menu de dificuldade.

## Emoção-alvo
**Satisfação.** O momento-chave é a aterrissagem limpa depois de um giro arriscado:
o "encaixe" do patins no chão, a combo fechando, a velocidade subindo.
Tudo que reforça esse encaixe (timing, som, câmera, feedback de velocidade) é
prioridade. Tudo que dilui esse momento é corte.

## Verbo central: pular
É **um núcleo de mecânica só**, sem sistemas secundários.

- **Toque:** pula.
- **Segurar no ar:** gira.
- **Soltar:** para de girar.
- **Aterrissagem:** checada pelo **ângulo do gato em relação ao chão** naquele ponto.
  O terreno é inclinado, então o ângulo certo muda conforme a ladeira.
- **Pontos:** cada rotação completa vale pontos.
- **Combo:** manobras encadeadas sem erro acumulam multiplicador.
- **O pulo não carrega:** tocou, pulou. A altura do pulo é sempre a mesma.

### Velocidade
Existe uma **velocidade base de equilíbrio**. Duas coisas somam velocidade a ela, e as
duas são **temporárias**, voltando ao equilíbrio com o tempo:
- **Descida:** descer ladeira acelera o gato. Depois a velocidade volta à base **aos
  poucos**.
- **Aterrissar manobras:** aterrissar com rotação completa dá boost. O boost é **bem
  temporário** e volta mais rápido.

Os valores (aceleração na descida, tamanho do boost, velocidade de retorno de cada um,
mínimo e máximo) são tuning. O terreno nunca sobe, então não existe efeito de subida.

### Terreno
O terreno é parte da mecânica, não cenário. A inclinação define **o ângulo certo de
aterrissagem** naquele ponto e mexe na velocidade (descida acelera). Terreno com encostas
existe desde o primeiro protótipo.

**Como o terreno é feito (decidido):**
- **Malha gerada por código** (não Sprite Shape).
- **Calçada na frente:** é onde o gato anda e vai da superfície até embaixo da tela.
  **Rua atrás**, seguindo a mesma ladeira. Sem "corte de terra" embaixo.
- A arte do chão são **texturas tileable** (um pedaço que emenda nele mesmo),
  repetidas ao longo da ladeira pela distância percorrida, sem esticar.
- Detalhes (bueiro, rachadura etc.) e objetos (casas, postes) são peças avulsas
  espalhadas por código; objetos ficam sempre em pé.

## Regras atuais do protótipo
O que está implementado e testado até agora (2026-12-01). Os números são tuning e ficam no
código (`CatRunner.cs`, `CatTerrain.cs`, `CatBootstrap.cs`); a maioria também aparece no
Inspector durante o Play, mas lá a mudança some quando o Play termina.

### Terreno (`CatTerrain.cs`)
- **Infinito**, gerado por sorteio com semente fixa (o mapa é igual em toda partida).
- Só **reta** e **descida**, nunca subida.
- **Depois de uma reta, sempre vem uma descida.**
- **Depois de uma descida**, sorteia se vem outra descida ou uma reta:
  - a chance de mais uma descida começa em **50%**;
  - a cada descida seguida, cai um valor **sorteado entre 5 e 15 pontos**;
  - nunca fica abaixo de **10%**;
  - depois de uma reta, volta para 50%.
- Descidas seguidas emendam numa descida só, que muda de inclinação no meio (curva suave
  de 8 unidades entre trechos).
- **Comprimento:** retas de **30 a 120**, cada descida de **40 a 100**.
- **Inclinação das descidas:** de **10° a 40°** (sorteio contínuo pela inclinação, por isso as
  íngremes saem um pouco mais: ~28% entre 10–20°, ~32% entre 20–30°, ~40% entre 30–40°).

### Velocidade (`CatRunner.cs`)
- **Base: 15.** O gato começa nela e nunca fica abaixo. Sem arrancada (testada e removida).
- **Teto: 50.**
- **Descida:** soma velocidade a cada segundo = `ganho (12) × inclinação`.
  - A ladeira é **mais íngreme na tela do que acelera**: até 10° acelera pelo ângulo real;
    acima disso cada grau vale 0,567. Uma descida de 40° acelera como uma de 27°.
  - Descendo, **o gato não perde nada**: qualquer descida, até a suave, aumenta a velocidade.
- **Fora da descida (reta):** perde **40% do extra por segundo**, voltando à base aos poucos.
- **No ar:** a velocidade segue a ladeira que está **embaixo do gato**, como se ele ainda
  estivesse no chão. Pular nunca custa velocidade.
- **Boost:** aterrissar com rotação completa soma **+6**, que fica cheio 0,8 s e cai até zero
  em 1 s.
- Simulação (sem pulos nem boost): o gato passa ~45–50% do tempo acima de 34, às vezes no
  teto, e quase nunca perto da base. É de propósito: **o jogo é sobre velocidade**.

### Pulo e giro (`CatRunner.cs`)
- **Tocou, pulou:** impulso sempre igual (13,2; era 12), gravidade 24. Na reta: ~1,1 s no
  ar, ~3,6 de altura.
- **Pulo na descida:** o gato guarda **25%** da velocidade de descida que tinha. Quanto mais
  rápido e íngreme, mais alto ele fica em relação ao chão (a ladeira cai embaixo dele).
  0% faz ele sair da tela; valores altos (50–85%) tiram a graça. Já testados: 85, 60, 50, 20, 25.
  - **Teto do afastamento:** o chão cai embaixo do gato `velocidade × inclinação` por
    segundo; a parte que ele não acompanha (75%) vira distância do chão, limitada a **10**.
    Devagar ou em ladeira suave não muda nada; rápido e íngreme, o gato acompanha o resto.
  - **O acompanhamento olha o chão a cada frame no ar**, não só no momento do pulo. Se a
    descida vira reta durante o pulo, o gato para de descer junto (transição suave,
    `Follow Smooth`) e só sobra o arco normal. Ele **antecipa**: olha a média da inclinação nas
    próximas 10 unidades (`Follow Look Ahead`), então começa a soltar antes de a ladeira acabar
    (~10–25% finais de uma descida de 40–100). Antes ele continuava caindo como na ladeira e
    batia na reta cedo, sem terminar o mortal.
- **Segurar no ar = mortal para trás**, a **311°/s** (450 → 405 → 385 → 346 → 311; reduzido
  para dificultar o mortal na reta). O giro só começa depois de **0,15 s** segurando (toque rápido = só pula).
  Soltar para de girar na hora, sem inércia.
- **Na reta não dá mais para completar o mortal:** segurando o pulo inteiro, o gato gira
  ~295° (1,1 s no ar menos 0,15 s de espera, × 311°/s) e pousa ~65° torto = queda. Na reta,
  segurar é arriscado: tem que soltar cedo (giro pequeno) ou não segurar.
- O mortal completo só sai nas **descidas**, onde o pulo é mais longo.

### Aterrissagem (`CatRunner.cs`)
- Checada pelo **ângulo do gato em relação ao chão** no ponto do pouso.
- **Tolerância cresce com a ladeira:** 45° na reta, até **60°** numa descida de 40°
  (proporcional). Assim o gato "em pé" numa descida íngreme não conta como queda, e o
  mortal na reta não fica mais fácil.
- **Rotação completa** (pelo menos 360° − tolerância da reta) com pouso bom = boost.
- **Pouso ruim:** hoje está no modo `Restart` (game over). Continua TBD (ver abaixo); o
  modo `LoseExtra` (só perde a velocidade extra) existe e dá para trocar.
- O pouso converte o centro do corpo de volta para a posição dos patins **sem o gato mudar
  de lugar** (antes dava um tranco na câmera).

### Câmera (`CatBootstrap.cs` → `CatCamera`)
- Horizontal travada no gato (ele fica sempre no mesmo lugar da tela).
- Vertical segue **o chão embaixo do gato**, não o gato: no pulo, a câmera não sobe junto.
- **Zoom dinâmico** (afastar quando o gato fosse sair da tela) foi testado e **desligado**:
  não ajudou. Fica no código, desligado (`Dynamic Zoom`).
- **PROVISÓRIO — teto invisível no topo da tela:** acompanha a câmera; o gato bate nele e
  não sai por cima. Se a câmera desce seguindo a ladeira, o teto empurra o gato para baixo
  junto. A câmera nunca perde o chão. Chave `Screen Ceiling` no `CatRunner`.
  - Testado e descartado: a câmera subir junto com o gato (o chão sumia da tela). O teto do
    afastamento no pulo (`Jump Gap Max` = 10) sozinho também não bastou.

### Animação do gato (`CatSkin.cs`, placeholder)
- **No chão:** passada, 8 quadros em loop a 10 fps.
- **No ar:**
  - toque rápido (apertou e soltou) → **esticado**;
  - segurando → **encolhido** depois de 0,1 s (antes disso fica esticado, porque no
    instante do pulo o jogo não sabe se o jogador vai segurar);
  - soltou → esticado; apertou de novo e o giro começou → encolhido.
- Quadros de **agachado** (saída do pulo) e **aterrissando** existem, mas estão
  **desligados** (`Crouch Time` e `Land Time` = 0).
- **Deslize (glide):** sprite pronto (usar só o quadro 3, o mais baixo). Ainda não integrado.
  A ideia é trocar entre passada e deslize pela velocidade, com folga entre entrar e sair
  para não ficar piscando. Limites a definir.

### Interface
- Menu com PLAY / SHOP / OPTIONS (SHOP e OPTIONS ainda não fazem nada); game over com
  PLAY AGAIN e MENU.
- `speed` sempre visível no canto superior esquerdo (para teste).
- **Pontos (provisório):** `score` no canto superior direito. Cada mortal pousado bem vale
  **100 por volta completa, multiplicado pelo número de voltas** (simples = 100,
  duplo = 2 × 2 × 100 = 400, triplo = 3 × 3 × 100 = 900). Mortal que termina em queda não
  conta. No game over aparece `SCORE` com o total da corrida. Sem combo por enquanto.
- `Show Debug` no `CatRunner` mostra velocidade detalhada, inclinação, erro e limite do
  último pouso.

## TODO — próxima sessão (2026-12-02)
1. **Rever o pulo e o sentido dele:** como o pulo se comporta com a velocidade (na reta fica
   longo e achatado em alta velocidade; na descida varia com velocidade e inclinação). O que
   o pulo deve comunicar e como deve sentir.
2. **Rever o boost** junto com o pulo.
3. **Começar a idear a mecânica de manobra**, aproveitando a base do boost (manobra bem
   feita → boost).

## Em aberto (TBD — não decidir ainda)
- **TBD — Consequência da aterrissagem ruim:** o gato cai (fim da corrida ou queda
  com recuperação) **ou** só quebra a combo ("gato cai de pé")?
- **TBD — Grind:** vai existir grind em superfícies da cidade (corrimão, meio-fio,
  fio de poste)?

- **TBD — Pontos e combo:** estão no núcleo, mas ainda não implementados. Precisam ser bem
  mais limpos que a primeira proposta.
- **TBD — Mortal na reta:** ainda fácil demais? Depende do teste com 405°/s.
- **TBD — Troca passada ↔ deslize:** em que velocidade.

Enquanto estiverem em aberto, o código deve permitir trocar entre as opções sem
reescrever o controller.

## O que deve ser diferente do Alto
| Alto | CatRun |
|---|---|
| Montanha, natureza, snowboard | Subúrbio urbano, patins |
| Ritmo assumidamente calmo, "zen" | Meio-termo: relaxado **ou** competitivo, conforme o risco que o jogador assume |
| Emoção central: calma, flow | Emoção central: **satisfação** do encaixe |
| Vários sistemas em volta do núcleo: moedas, workshop, power-ups (ímã, wingsuit), perseguição dos elders, objetivos por nível, personagens desbloqueáveis | **Um núcleo só**: pular, girar, aterrissar, pontuar. Sem sistemas secundários |
| Objetos de combo variados (pedras, balões, bandeirolas, paredes, tornados) | Combo baseada no pulo/giro; grind urbano está em aberto (TBD) |
| Aterrissagem errada sempre derruba | Em aberto (TBD): pode só quebrar a combo |
| Identidade visual e nomes do Alto | Nada de arte, personagens, música ou nomes do Alto. A referência é de **sensação e regra**, não de aparência |

## Fora de escopo (por enquanto)
Arte final, progressão, loja, monetização, moedas, power-ups, missões. (Já existe um menu
simples e arte placeholder do gato, do céu e das nuvens.)
