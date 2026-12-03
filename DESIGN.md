# Street Kitty: Roller Skating — Design

(Nome definido pelo Olavo em 2026-12-04. Nomes antigos: CatRun, Cat Runner.)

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
- **Só rua (2026-12-03):** o gato anda **no asfalto**, na pista da frente (abaixo da linha
  tracejada). A rua é a mesma faixa de antes (3,5 de altura), e a **borda de baixo dela fica
  colada no pé da tela**, embaixo do gato. Sem calçada nem meio-fio (antes: calçada na
  frente, onde o gato andava, e rua atrás).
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
- **Chance de descida crescente (2026-12-04):** depois de cada reta sorteia descida; a chance
  começa em **0%** e sobe um passo a cada reta sem descida. Veio descida, volta a 0%.
  Continua loteria, mas sem descida colada nem buracos enormes.
  - **Current best guess pro jogo final: ~20 s entre descidas** (passo +10 com a velocidade
    atual: média 21 s, mediana 19 s, maior 61 s).
  - **Dois builds pro grupo testar (2026-12-04)**, trocados no menu da Unity
    **Street Kitty → v0.2 / v0.2-radical** (símbolo `BUILD_FUN`, `BuildProfile.cs`);
    o nome aparece no canto do menu do jogo:
    - **Principal** (antes "BuildFuture"; a versão principal do jogo): **~12 s** entre descidas
      (início 0, passo +30: média 11,9 s, mediana 11,4 s, maior 26 s). Antes ~15 s (passo +18).
    - **BuildNow** (antes chamado BuildFun) (protótipo louco e divertido, mais radical): **~5 s** (início **40%**, passo
      **+60**: média 5 s, mediana 5,3 s, maior 11 s).
  - **Largada (os dois builds):** 1,5 s sem obstáculo, depois um sorteio próprio curtinho pro
    primeiro (exponencial, média 1 s, teto 2 s): chega no gato entre ~3 e ~5 s, diferente a
    cada partida. O Olavo não quer número fixo pra nada: sempre tem sorteio.
    - Antes testado ~10 s (início 0, passo +40).
  - Primeira versão: passo +15 dava ~20 s com Slope Gain 36 / perda 20% (maior 44 s); com o
    gato mais rápido (48 / 7%) o mesmo passo caiu pra ~17 s. Antes: chance fixa de 40% (testado 35%), média 12,7 s mas mediana 9 s e buracos
  de até ~95 s (o jogador ficava 40 s sem descida). Antes disso sempre vinha descida.
- **Mundo mais reto (reformulação de 2026-12-03, discussão do grupo):** ruas retas longas,
  descidas mais curtas e raras.
- **Depois de uma descida, sempre reta** (2026-12-04). Antes sorteava mais descida (chance
  começando em 30%, caindo 5–15 pontos a cada descida seguida, mínimo 10%) e as descidas
  emendavam numa só com mudança de inclinação no meio; ficava estranho. Curva suave de 8
  unidades entre trechos.
- **Comprimento:** retas de **100 a 200** (2026-12-04; testados 60–180, 80–180, 80–200; antes
  30–120), cada descida de **30 a 70** (era 40–100). Cada descida dura ~1,2 s.
  A primeira reta tem 60, para o gato patinar até o cruzeiro.
- **A rua visível sempre cabe na tela (2026-12-04):** nenhum trecho de **42** (a rua visível
  à frente do gato) pode cair mais de **11,5**, somando descidas emendadas e a curva de
  transição. Descida íngreme sai **curta** (até 10 de comprimento), descida longa sai
  **suave**; se não cabe nem a mais suave, vira reta. Simulado: pior queda numa tela ~13,7
  (cabe até 14,5). Com 10–25°: ~32% entre 10–15° (média 48 de comprimento), ~33% entre
  15–20° (média 33), ~35% entre 20–25° (média 24).
  - Testado e revertido (2026-12-04): zoom-out da câmera (opção 2) com gerador liberando
    queda de 21 em 62 (íngremes com média 25). A câmera dava tranco nas íngremes.
- **Inclinação das descidas:** de **10° a 25°** (2026-12-04; antes 10–40°: com a regra de
  caber na tela, as de 30–40° ficavam com ~10–16 de comprimento e viravam degrau). A conta de
  aceleração não mudou: a de 25° acelera como uma de ~18,5° (antes a de 40° acelerava como 27°).
- **Sem descidas emendadas (2026-12-04):** depois de uma descida, sempre vem reta.

### Velocidade (`CatRunner.cs`)
- **Reformulação (2026-12-03):** o gato tem **aceleração própria de patins**. Velocidade =
  patinada + extra da descida + boost.
- **Patinada / cruzeiro: 25** (era "base 15"). No chão, o gato empurra com as pernas até o
  cruzeiro: forte parado (30/s), mais suave perto dos 25 (mínimo 6/s). Começa a corrida do
  **0** e chega a 25 em ~2 s. No ar não empurra.
- **Teto: 50.**
- **Descida:** soma velocidade a cada segundo = `ganho (48) × inclinação` (2026-12-04; era
  12, testado 36). O ganho é a velocidade por segundo numa descida de 45° (não existe no
  jogo); na de 25° dá ~+16/s. Cada descida soma ~+10 a +20.
  - A ladeira é **mais íngreme na tela do que acelera**: até 10° acelera pelo ângulo real;
    acima disso cada grau vale 0,567. A de 25° acelera como uma de ~18,5°.
  - Descendo, **o gato não perde nada**: qualquer descida, até a suave, aumenta a velocidade.
- **Fora da descida (reta):** perde **7% do extra por segundo** (2026-12-04; era 20%, antes
  40%): o embalo cai pela metade em ~10 s. Nunca cai abaixo do cruzeiro.
- **Meta de velocidade (Olavo, 2026-12-04):** a maior parte do tempo em 30–35, às vezes 40,
  um pouquinho no 50. Simulado (sem pulos nem boost), tempo em cada faixa: 25–30 **18%**,
  30–35 **38%**, 35–40 **31%**, 40–45 **11%**, 45–50 **1%**, teto ~0,1%; média ~34,4.
  (Com ganho 12 / perda 20%: média ~26,6, quase só no cruzeiro.)
- **No ar:** a velocidade segue a ladeira que está **embaixo do gato**, como se ele ainda
  estivesse no chão. Pular nunca custa velocidade.
- **Boost:** aterrissar com rotação completa soma **+6**, que fica cheio **1 s** e cai **2 por
  segundo** (zera em 3 s; total 4 s). Antes: 0,8 s cheio e 6 por segundo.
- A simulação antiga (base 15, mapa de descidas) não vale mais para o modelo novo.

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
- **Animação de queda (2026-12-04):** no pouso torto e na batida em obstáculo, o gato toca
  4 quadros (bate, tomba, chão, deitado tonto), uma vez, e fica deitado na ladeira. Se bateu
  no ar, cai até o chão antes. A tela de game over aparece 0,8 s depois. Arte: `gato queda.png`.
- O pouso converte o centro do corpo de volta para a posição dos patins **sem o gato mudar
  de lugar** (antes dava um tranco na câmera).

### Câmera (`CatBootstrap.cs` → `CatCamera`)
- Horizontal travada no gato: ele fica sempre a **15% da largura** da tela, a partir
  da esquerda (em qualquer formato de celular; `Cat Screen X`). Antes: ~17%, 20%, 25% e ~30%.
- Vertical segue **o chão**, não o gato: no pulo, a câmera não sobe junto.
  - **REGRA: o jogador sempre vê a rua inteira na frente do gato (2026-12-04).** A câmera
    mira o chão na **borda direita da tela** (o ponto mais baixo da rua visível, já que o
    terreno só desce) e deixa a borda de baixo da rua no pé da tela ali. Na reta fica igual a
    antes; chegando uma descida, a câmera já baixa; voltando à reta, volta. O gato sobe na
    tela durante a descida. **Suave (2026-12-04):** a altura acelera e freia (`Smooth Y`
    0,35 s) e mira o chão de 0,4 s à frente (`Lead Y`), pra começar a descer antes; antes
    descia na hora e dava tranco. Custo: a ponta da rua pode escapar um instante nas íngremes. Segurança: o gato no chão nunca sai por
    cima (`Cat Top Room` = 4,5).
  - Substituiu a "antecipação" de 2026-12-03 (mirava 12 à frente, baixava no máximo 10).
- **Zoom no gato:** campo `Zoom` na CatCamera, mexível no Play (1 = tela de 22 de altura).
  Em **1,1** (escolhido no teste). A rua continua colada no pé da tela, as nuvens e a antecipação da
  descida escalam junto. x2 foi testado e revertido (perto demais).
- **Zoom dinâmico** (afastar quando o gato fosse sair da tela) foi testado e **desligado**:
  não ajudou. Fica no código, desligado (`Dynamic Zoom`).
- **Zoom-out pra caber a rua** (opção 2, 2026-12-04): testado e **revertido**. A câmera
  descendo na hora pra seguir a borda direita dava tranco nas íngremes; suavizar exigiria a
  câmera descer antes (rua "flutuando", precisaria chão embaixo da rua) ou o zoom "respirar".
- **PROVISÓRIO — teto invisível no topo da tela:** acompanha a câmera; o gato bate nele e
  não sai por cima. Se a câmera desce seguindo a ladeira, o teto empurra o gato para baixo
  junto. A câmera nunca perde o chão. Chave `Screen Ceiling` no `CatRunner`.
  - Testado e descartado: a câmera subir junto com o gato (o chão sumia da tela). O teto do
    afastamento no pulo (`Jump Gap Max` = 10) sozinho também não bastou.

### Animação do gato (`CatSkin.cs`, placeholder)
- **No chão:** **passada** (8 quadros a 10 fps) na reta; **deslize** (quadro 3 da folha de
  glide, `gato glide.png`) **só na descida**.
- **No ar:**
  - toque rápido (apertou e soltou) → **esticado**;
  - segurando → **encolhido** depois de 0,1 s (antes disso fica esticado, porque no
    instante do pulo o jogo não sabe se o jogador vai segurar);
  - soltou → esticado; apertou de novo e o giro começou → encolhido.
- Quadros de **agachado** (saída do pulo) e **aterrissando** existem, mas estão
  **desligados** (`Crouch Time` e `Land Time` = 0).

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

## TODO — próxima sessão (2026-12-04)
1. **Testar no celular a posição do gato a 15% da largura** (polegar esquerdo tapando o
   gato? notch dos dois lados?). Pela conta de reação está ok (ver Câmera).
2. **Câmera que mostra a ladeira inteira / tudo que vem pela frente.** Ver a descida toda
   rolando, não só o começo dela.
3. **Teto do pulo bonito:** com a câmera mostrando a ladeira inteira, o gato pulando na
   ladeira bateria no teto da tela. Bater no limite fica feio: colocar um **cap suave logo
   antes do teto** (o pulo desacelera e "encosta" antes, em vez de bater e parar seco).
4. **Transição da ladeira pra reta durante o pulo:** trabalhar como o pulo se comporta
   quando a descida acaba no meio do ar.

## TODO — sessão de 2026-12-02 (ainda em aberto)
1. **Rever o pulo e o sentido dele:** como o pulo se comporta com a velocidade (na reta fica
   longo e achatado em alta velocidade; na descida varia com velocidade e inclinação). O que
   o pulo deve comunicar e como deve sentir.
2. **Rever o boost** junto com o pulo.
3. **Começar a idear a mecânica de manobra**, aproveitando a base do boost (manobra bem
   feita → boost).

### Obstáculos — TESTE (2026-12-04, `CatObstacles.cs`)
- **Hidrante** parado (em pé, vertical) e **carro** vindo na direção do gato (4 quadros,
  inclina com a rua, velocidade 8). Liberados em qualquer lugar, reta ou descida; nada nos
  primeiros 1,5 s (era 5, depois 3), e o primeiro vem num sorteio curtinho. Arte provisória (geradas pelo Olavo): `hidrante.png`, `carro.png`.
- **Quando vem:** processo de Poisson com respiro garantido, `T = minGap − média · ln(1 − U)`,
  em **segundos** (o obstáculo nasce fora da tela e chega ~T s depois do anterior, em qualquer
  velocidade; ideia do Canabalt). Início: respiro **1,5 s**, média extra **2,5 s** (~4 s no total).
  Carro chega mais rápido (velocidades somam): se ia chegar colado, espera.
  **Teto (2026-12-04):** a espera extra nunca passa de 2× a média (5 s), então o intervalo
  entre obstáculos fica sempre entre 1,5 e 6,5 s (média ~3,7 s).
- **Ondas:** a média respira com ruído lento (Perlin), ±50% a cada ~30 s: trechos calmos e
  apertados.
- **Qual vem:** começa 50/50; a cada repetição do mesmo tipo, a chance do outro sobe +15
  (50 → 65 → 80 → 95 → 100). Resultado: 1 só 50%, 2 seguidos 33%, 3 seguidos 14%, 4+ 3%.
  Rejeitado: "saquinho" (shuffle bag), previsível com só 2 tipos.
- **Batida (só pro teste, não fecha o TBD):** igual ao pouso ruim, fim da corrida. Pousar em
  cima do carro também conta como batida.
- Tudo ajustável no Inspector do objeto `Obstacles` no Play.

## Em aberto (TBD — não decidir ainda)
- **TBD — Consequência da aterrissagem ruim:** o gato cai (fim da corrida ou queda
  com recuperação) **ou** só quebra a combo ("gato cai de pé")?
- **TBD — Grind:** vai existir grind em superfícies da cidade (corrimão, meio-fio,
  fio de poste)?

- **TBD — Pontos e combo:** estão no núcleo, mas ainda não implementados. Precisam ser bem
  mais limpos que a primeira proposta.
- **TBD — Mortal na reta:** ainda fácil demais? Depende do teste com 405°/s.
- **Troca passada ↔ deslize:** reta = passada, descida = deslize. Em teste.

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
