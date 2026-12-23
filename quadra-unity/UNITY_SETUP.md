# QUADRA — guia de montagem no Unity

Este guia transforma os scripts do repositório em uma primeira cena jogável. **Ele não substitui a validação no Editor:** os arquivos C# ainda precisam ser importados, ligados no Inspector e testados em uma cena real.

## 1. Ambiente

- Unity Editor **2022.3.74f1**, fixado em `ProjectSettings/ProjectVersion.txt`.
- Template **3D (URP)**.
- O `Packages/manifest.json` inclui URP, TextMeshPro, UGUI e Input System 1.7.0. Depois da primeira importação, abra **Window > TextMeshPro > Import TMP Essential Resources** e importe os recursos essenciais.
- Em **Edit > Project Settings > Player > Other Settings**, defina **Active Input Handling** como **Both** e reinicie o Editor. Na seção iOS, mantenha **Minimum iOS Version** em **13.0 ou superior**; o gerador e o validador verificam esse limite. Isso mantém o fallback do Input Manager e ativa a leitura moderna de gamepads pelo Input System. Em macOS, use **Unity > Settings** para abrir as preferências do projeto.
- Para gerar um aplicativo iOS, é necessário o módulo **iOS Build Support** e um Mac com Xcode. O Unity Editor pode ser usado em outros sistemas para desenvolver e testar no computador.

No Unity Hub, escolha **Add > Add project from disk** e selecione diretamente a pasta `quadra-unity` deste repositório. O projeto já inclui `Assets`, `Packages/manifest.json` e `ProjectSettings/ProjectVersion.txt`, portanto não crie outro projeto nem copie as pastas manualmente. Abra com Unity Editor 2022.3.74f1, aguarde o Unity Package Manager resolver as dependências e a importação terminar. O `.gitignore` evita versionar pastas geradas pelo Editor.

### Gerar a primeira versão automaticamente

Depois que os scripts compilarem, abra **Tools > QUADRA > Generate Prototype** e confirme. A ferramenta cria materiais provisórios, duas equipes fictícias, três assets de formação (1-1-1, 2-1 e 1-2), a cena `MainMenu`, a arena `Arena_01`, seis jogadores de linha e dois goleiros provisórios, bola, gols, câmera, HUD, joystick, botões de passe/chute/desarme/proteção de bola/corrida/finta/disputa física, barra de energia no HUD, troca de jogador, tela pré-partida com seleção independente de equipe e formação para cada lado, controladores de formação, aparência dos atletas baseada nas cores das equipes, atributos de equipe (velocidade/controle/chute) e coordenadores de IA para as duas equipes e referências básicas. O HUD é criado dentro de uma raiz que acompanha a safe area do aparelho, e a orientação padrão é configurada para paisagem. Os botões de ação são organizados em uma grade compacta na lateral direita e o placar/cronômetro recebem áreas separadas. As duas cenas são adicionadas a Build Settings. Em seguida, abra **Tools > QUADRA > Validate Prototype** para verificar objetos e referências estruturais, incluindo safe area no menu e na arena, orientação paisagem nas Player Settings, possíveis sobreposições entre áreas de toque, limites da interface, botões de passe e chute e a escalação de três jogadores de linha. O validador também confere as referências dos demais controles, listas de atletas da IA (sem referências vazias ou duplicadas), três pontos de formação e pelo menos três posições em cada asset, CharacterControllers dos jogadores, colisores/Rigidbodies cinemáticos dos goleiros, configuração dinâmica/interpolada da bola e alvo/parâmetros/campo de visão da câmera, CanvasScaler, GraphicRaycaster e SafeAreaFitter do HUD, os limites e a ausência de sobreposição das áreas de toque, os sete botões de ação (com tipo, rótulo e área de toque), os botões de troca/pausa e a área do joystick. A câmera de acompanhamento mantém orientação estável em relação à quadra; o deslocamento não gira com a direção do atleta, evitando inversões bruscas de perspectiva. Ele não compila os scripts nem substitui testes no Play Mode. Abra `Assets/Scenes/MainMenu.unity` e pressione Play.

Essa ferramenta gera uma *graybox* para acelerar a montagem, com goleiros provisórios que se deslocam lateralmente e usam colisão física para bloquear a bola — não modelos finais, animações, arte profissional ou uma build validada. Se houver erro no Console, corrija-o antes de avançar. Os passos abaixo explicam a estrutura e permitem revisar/ajustar a cena gerada; não é necessário recriar manualmente os objetos que o gerador já criou.

## 2. Cena inicial

Crie e salve uma cena em `Assets/Scenes/Arena_01.unity`.

Monte esta hierarquia básica:

```text
Arena_01
├── GameManager
├── Environment
│   ├── Court (Plane)
│   ├── Wall_Home
│   ├── Wall_Away
│   ├── Wall_Left
│   └── Wall_Right
├── Match
│   ├── Ball
│   ├── KickoffPoint
│   ├── Goal_Home
│   └── Goal_Away
├── Teams
│   ├── Home
│   │   ├── Spawn_01
│   │   ├── Spawn_02
│   │   └── Spawn_03
│   └── Away
│       ├── Spawn_01
│       ├── Spawn_02
│       └── Spawn_03
├── Main Camera
└── Canvas
    ├── Scoreboard
    ├── Clock
    ├── MovementStick
    ├── PassButton
    ├── ShootButton
    └── ResultPanel
```

Use um Plane como piso provisório. Ajuste escala e paredes para formar uma quadra fechada. Os objetos geométricos são apenas blocagem: substitua-os por modelos, materiais e iluminação próprios na etapa artística.

## 3. Bola

1. Crie uma Sphere chamada `Ball`, com escala aproximada `0.22, 0.22, 0.22`.
2. Adicione `Rigidbody` e mantenha `Use Gravity` ativado.
3. Adicione um `Sphere Collider`; ajuste o material físico para ter quique moderado.
4. Adicione `BallController`.
5. Crie um Empty chamado `KickoffPoint` na posição central da quadra e arraste-o para o campo `Kickoff Point` do BallController.
6. Ajuste massa, atrito e amortecimento no Rigidbody durante os testes. Não use escala negativa.

## 4. Atletas

Para cada atleta provisório:

1. Crie um Capsule e nomeie-o (por exemplo, `Home_01`).
2. Adicione `CharacterController` (altura aproximada 1.8 e raio 0.35).
3. Adicione `PlayerMotor`.
4. Adicione `PlayerActions`.
5. No PlayerActions, arraste o próprio PlayerMotor para `Motor` e a bola para `Ball`.
6. Repita para os seis atletas.

O CharacterController e o Rigidbody da bola são sistemas físicos diferentes. Não adicione Rigidbody aos atletas que usam CharacterController nesta configuração inicial.

## 5. Formação e pontos de reposição

Crie três Empty objects para cada equipe. Eles são os pontos de formação e também os pontos usados na reposição após gol.

- Equipe da casa: coloque os três pontos no próprio lado da quadra.
- Visitante: coloque os três pontos no lado oposto.
- Coloque cada atleta como filho do respectivo ponto de spawn para que o MatchManager encontre o PlayerMotor na reposição.

No GameManager:
1. Adicione `MatchManager`.
2. Arraste os três pontos de spawn da casa para `Home Spawn Points`.
3. Arraste os três pontos visitantes para `Away Spawn Points`.
4. Arraste a bola para `Ball`.
5. Configure duração e referências de texto no Inspector.

## 6. Gols

1. Crie um objeto com Box Collider em cada linha de gol e marque `Is Trigger`.
2. Adicione `GoalTrigger`.
3. Defina `Scoring Side` no Inspector: o gol que a equipe visitante ataca deve creditar a equipe visitante; o outro deve creditar a equipe da casa.
4. Arraste o GameManager (que contém MatchManager) para o campo `Match Manager` do GoalTrigger.

**Importante:** valide a orientação dos gols em jogo. O lado que marca é determinado pela configuração do componente, não pelo nome do objeto.

## 7. Controles por toque

O Canvas deve usar Canvas Scaler em `Scale With Screen Size`. No gerador, todos os elementos ficam dentro de `SafeAreaRoot`, cujo `SafeAreaFitter` ajusta os anchors à área segura informada pelo sistema operacional. Isso protege os controles de notch, cantos arredondados e indicador de início do iPhone. O projeto é configurado para iniciar em paisagem; confirme essa orientação também nas configurações de Player e no dispositivo.

### Joystick
1. Crie uma imagem-base e uma imagem-knob como elementos UI.
2. Adicione `TouchStick` à base.
3. Arraste os RectTransforms da base e do knob para os campos correspondentes do componente.
4. Arraste o componente TouchStick para o campo `Movement Stick` do `PlayerTeamController` (não precisa atribuí-lo manualmente a cada atleta).

### Botões
1. Crie sete botões UI: passe, chute, desarme, proteção de bola, corrida, finta e disputa física (CORPO).
2. Adicione `TouchActionButton` a cada botão.
3. Arraste o PlayerActions do atleta controlado para a referência correspondente.
4. No Inspector, defina `Action Type` como `Pass`, `Shoot`, `Tackle`, `Shield`, `Sprint` e `Feint` e `BodyCheck`, respectivamente.
5. Os botões `Shield` e `Sprint` usam pressão contínua. Mantenha `PROTEGER` pressionado para proteger a posse; mantenha `CORRER` pressionado para acelerar. O sprint consome energia enquanto o atleta se move, e a barra do HUD mostra a reserva. A energia recupera automaticamente fora do sprint; ao esgotar, a corrida fica bloqueada até recuperar o mínimo necessário.

O Input System é a leitura principal de gamepads compatíveis; o Input Manager legado permanece como fallback quando o backend moderno não encontra um controle. Para proteger a posse, mantenha pressionado `PROTEGER`; para acelerar, mantenha pressionado `CORRER`. O sprint consome energia somente enquanto o atleta se move e a energia se recupera quando o sprint não está ativo. O botão CORPO tenta disputar o portador adversário somente quando a bola está próxima; a proteção reduz o deslocamento sofrido e a tentativa respeita a distância de roubo. O botão FINTA só funciona com a posse da bola: ele aplica um corte lateral curto, alterna o lado a cada acionamento e respeita um tempo de recarga. Um defensor de IA próximo pode hesitar brevemente diante da finta. Se o dedo sair da área do botão, o toque for cancelado, o aplicativo perder foco/for pausado ou o botão for desativado, proteção e corrida são encerradas automaticamente. Cada botão acompanha o ID do toque que o acionou para que a soltura de outro dedo não encerre acidentalmente a ação. O controle por toque deve ser validado em um aparelho real.

## 8. Controle da equipe e troca de jogador

1. Crie um objeto `HomeController` dentro de `Teams/Home` e adicione `PlayerTeamController`.
2. No array `Players`, arraste os três componentes `PlayerMotor` da equipe que será controlada pelo usuário.
3. Arraste o `TouchStick`, o `TouchActionButton` do passe, o botão do chute, a `FollowCamera` e a `BallController` para os campos correspondentes.
4. Adicione `SimpleFootballAI` aos jogadores que não começam controlados e atribua a bola e seus pontos de posição (`HomePosition`).
5. No botão de troca, atribua o `PlayerTeamController`. Ative `Select Nearest To Ball` para selecionar o atleta mais próximo da bola; desative para alternar em sequência.
6. Repita a configuração de IA para os três jogadores visitantes. A IA ainda é básica: quando a equipe tem a posse, escolhe entre três corredores de apoio (esquerdo, central e direito), procurando espaços menos pressionados, evitando ficar agrupada com os companheiros e aplicando separação local na movimentação; o portador controlado pela IA avança para o gol e tenta encontrar um companheiro em posição avançada, evitando linhas de passe ocupadas e receptores muito pressionados; perto do gol, pode finalizar. Sem a posse, o atleta elegível mais próximo pressiona a bola e os demais acompanham adversários distintos, tentando permanecer entre eles e o próprio gol; os defensores ajustam a distância de marcação, evitam se amontoar no companheiro que pressiona e, quando o adversário tem a posse, recuam para proteger o corredor central; quando a bola está solta, o perseguidor antecipa sua trajetória com base na velocidade. Em deslocamentos longos, os atletas da IA também ativam o sprint e consomem sua própria energia. Quando o portador sofre pressão próxima, a IA também ativa a proteção de bola e a libera para executar passe ou chute. Isso serve para validar o fluxo, não para simular tática avançada.

## 9. HUD e resultado

1. Crie textos TextMeshPro para placar da casa, placar visitante e cronômetro.
2. Arraste cada texto para os campos do MatchManager.
3. Crie um painel de resultado inicialmente desativado e um texto TextMeshPro dentro dele.
4. Arraste o painel e o texto para `Result Panel` e `Result Text`.
5. Configure o botão de revanche para chamar `MatchManager.RestartMatch()`. O MatchManager também precisa ter a referência `Player Team Controller`; a revanche retorna ao atleta inicial configurado, reassocia botões de toque e câmera e limpa as entradas de movimento anteriores.

## 10. Câmera

Adicione `FollowCamera` à câmera principal e arraste o Transform do atleta controlado para o campo `Target`. Ajuste distância, altura e suavização no Inspector. O offset é relativo à quadra (espaço global), não à rotação do atleta: assim, mudar a direção do jogador não provoca uma volta de 180° na câmera. Confira o enquadramento após trocar de atleta e em orientação paisagem/retrato. O jogo é configurado para orientação paisagem (com rotação entre paisagem esquerda/direita permitida e retrato desativado). Confira enquadramento, safe area e legibilidade em diferentes modelos de iPhone.

## 11. Menu e pausa

A ferramenta gera `MainMenu` com botões de jogar, configurações e sair. Ao tocar em `JOGAR`, a tela `PREPARAR PARTIDA` permite alternar a equipe da casa, a equipe visitante e a formação de cada lado pelos botões de seta. `COMEÇAR` grava as quatro escolhas e carrega `Arena_01`; `VOLTAR` retorna ao menu. A seleção inicial oferece `STREET CREW` e `RED DISTRICT`, além das formações `1-1-1`, `2-1` e `1-2`. Os atletas são montados com formas 3D provisórias separadas (camisa, cabeça, braços, shorts, pernas e chuteiras). Braços e pernas usam objetos-pivô nos ombros e quadris, com as malhas como filhos, permitindo que a animação gire pelas articulações. A condução da bola usa toques laterais alternados e amplia um pouco a distância à frente conforme o atleta corre; o atributo de controle também ajusta o raio efetivo de domínio. `TeamAppearanceController` aplica a cor primária à camisa e a secundária ao shorts/pernas, preservando os materiais de pele e calçado. São modelos de protótipo, não personagens finais com rig ou animações. Também gera a pausa dentro de `Arena_01`, com opções de continuar e voltar ao menu. O `GameFlowController` do menu e o controlador da arena são objetos separados. Se montar manualmente, adicione um `GameFlowController` na cena do menu e outro na arena; no controlador da arena, desative `Show Main Menu On Start` e atribua apenas o painel de pausa. Inclua `MainMenu` e `Arena_01` em **File > Build Settings > Scenes In Build**.

## 12. Teste obrigatório antes de chamar de jogável

Faça os testes nesta ordem:

- [ ] A cena abre sem erros vermelhos no Console.
- [ ] Os seis atletas de linha e os dois goleiros aparecem nos pontos corretos.
- [ ] Os goleiros acompanham a bola e bloqueiam chutes que cruzam sua área.
- [ ] O atleta controlado responde ao joystick.
- [ ] A bola pode ser dominada e acompanha o atleta sem atravessar o chão. Depois de passe/chute, confirme que o próprio chutador não recupera a posse instantaneamente e que um companheiro/adversário pode disputar a bola.
- [ ] Passe e chute soltam a bola com força e direção previsíveis.
- [ ] A bola atravessa a área de gol e registra apenas um gol.
- [ ] Após gol, bola fora ou revanche, atletas, ações temporárias, recargas individuais e ordens/transições da IA são reiniciadas; a bola e os goleiros voltam aos pontos corretos; o reset da bola usa a posição do Rigidbody para preservar a sincronização da física/interpolação.
- [ ] O cronômetro termina a partida e mostra o resultado.
- [ ] Reiniciar a partida zera placar e tempo.
- [ ] A seleção de equipes e formações é aplicada sem referências nulas; atributos e paleta visual alcançam os três atletas de linha e o goleiro.
- [ ] HUD e controles respeitam a safe area em iPhones com notch, Dynamic Island e indicador inferior.
- [ ] As áreas de toque dos botões não se sobrepõem e permanecem dentro dos limites da interface.
- [ ] A partida abre em orientação paisagem e mantém placar/cronômetro legíveis.
- [ ] Todos os sete botões de ação respondem ao toque correto; joystick, troca de atleta e pausa também funcionam.
- [ ] No gamepad, testar LB/Y ou os comandos equivalentes de troca junto com botões de ação; nenhum comando deve atingir o atleta que acabou de deixar de ser controlado.
- [ ] Iniciar um chute carregado, trocar de atleta antes de soltar o botão e confirmar que a preparação visual do atleta anterior é cancelada sem disparar chute.
- [ ] Teste multitoque: movimentar pelo joystick enquanto aciona passe/chute/corrida; soltar um dedo não deve cancelar outra ação.
- [ ] Teste de desempenho e estabilidade no iPhone real.

## Estado técnico conhecido

O repositório contém scripts C#, manifesto de pacotes, uma ferramenta Editor que gera duas cenas de protótipo e documentação. As cenas geradas ainda precisam ser criadas dentro do Unity Editor e validadas; o repositório não contém cenas `.unity` pré-geradas, prefabs finais, modelos 3D profissionais, animações ou áudio. A seleção inicial de equipes/formações e a aplicação das escolhas estão implementadas no código-fonte e no gerador, mas ainda precisam ser validadas no Unity Editor. Personalização de avatar, progressão, tática avançada, multiplayer e testes de compilação/dispositivo continuam pendentes. A IA atual é uma base simples.

Não publique nem distribua uma build antes de cumprir a lista de testes.

## Controles: toque e gamepad

A arena gerada inclui `GamepadInputController` junto ao `PlayerTeamController`. Os controles de toque permanecem ativos e não dependem da presença de um gamepad. O analógico físico é usado quando o joystick virtual está em repouso; quando o jogador toca o joystick virtual, o toque tem prioridade. Assim, os dois métodos podem coexistir.

Mapeamento contextual de gamepad inspirado no esquema clássico de futebol/EA SPORTS FC (layout Xbox; equivalentes PlayStation entre parênteses):
- Analógico esquerdo: movimentação.
- A (Cross): passe curto com a posse; contenção/jockey enquanto pressionado sem a posse.
- B (Circle): carregar a força do chute enquanto pressionado e finalizar ao soltar; desarme em pé sem a posse.
- X (Square): passe alto/cruzamento com a posse; carrinho sem a posse.
- Y (Triangle): passe em profundidade com a posse; alternar atleta controlado sem a posse.
- LB (L1): mandar um companheiro fazer uma corrida de ataque com a posse; selecionar o defensor mais próximo da bola sem a posse.
- LT (L2): proteger a bola com a posse; postura compacta de contenção sem a posse.
- RT (R2): correr enquanto pressionado; consome stamina.
- RB (R1): modificador de chute colocado quando pressionado junto com B; ao defender, inicia a pressão de segundo jogador enquanto mantido (com tentativa inicial de disputa corporal).
- Analógico direito: gesto/flick para finta direcional no ataque; troca de jogador na direção inclinada na defesa.
- Back/Select: finta alternativa.
- Start/Options: pausar.

Os comandos são contextuais: o mesmo botão executa ações diferentes conforme a equipe controlada tenha ou não a posse. O chute carrega progressivamente enquanto B fica pressionado e é executado ao soltar; RB pode ser mantido junto para aplicar o perfil de chute colocado. Desarmes e disputas vencidas aplicam desequilíbrio com impulso e perda temporária de controle; proteger a bola reduz o efeito. A recuperação é amortecida pelo PlayerMotor e não teleporta o atleta. O carrinho usa uma arrancada curta, resposta visual procedural e janela de roubo maior que o desarme em pé, com recarga própria; o passe alto recebe perfil de lançamento distinto; o chute colocado aplica curva lateral física temporária. São aproximações originais, não reprodução exata dos sistemas proprietários do EA SPORTS FC.

O componente prioriza `Gamepad.current` pelo Input System quando um controle compatível está conectado; se nenhum estiver disponível, usa o Input Manager legado. A leitura moderna usa os controles padronizados do dispositivo (sticks, botões, gatilhos e Start/Select), reduzindo a dependência de números de eixos específicos. O fallback legado mantém eixos configuráveis porque drivers e controles podem variar. Em iPhone, a compatibilidade depende do suporte do iOS ao controle Bluetooth e do modelo específico; valide pareamento, mapeamento e latência em aparelho real. A interface por toque continua independente.


## Animação procedural dos atletas

Os seis jogadores de linha recebem `PlayerVisualAnimator` com referências explícitas ao próprio `PlayerMotor` e ao objeto visual `Visual`. O animador resolve dependências em tempo de execução como proteção contra ordem de inicialização diferente. A locomoção usa blend suavizado entre repouso e movimento, fase de passada acumulada pelo tempo, cadência maior no sprint, balanço oposto de braços e pernas e inclinação leve conforme a direção lateral. As poses de chute, desarme, finta, carrinho e desequilíbrio são combinadas com a locomoção e suavizadas na aplicação aos membros e ao tronco, evitando mudanças instantâneas de rotação. O contato também aciona poses distintas: a recepção abre os braços e absorve o primeiro toque; o passe tem preparação compacta e acompanhamento curto; o chute tem preparação mais intensa e finalização do tronco. Quando o desequilíbrio termina, o animador executa uma recuperação de equilíbrio. A recepção é disparada pelo próprio `BallController.TryClaim`, no momento em que a posse é concedida, e não por proximidade visual isolada. O validador confere a presença dessas ações e a chamada entre física da bola e animador. São animações procedurais provisórias: não substituem rigging, animações de corpo inteiro ou captura de movimento; a leitura visual e a sincronização com o contato precisam ser avaliadas no Play Mode.


## Física e saída da bola

O gerador configura a bola com `SphereCollider` e um `PhysicMaterial` de atrito moderado e quique baixo. O Rigidbody permanece dinâmico, interpolado e com detecção Continuous Dynamic. Em `BallController`, passes recebem viés horizontal e elevação pequena; chutes usam um perfil de elevação separado e ajustável. O validador verifica o collider, os limites do material físico e se a elevação de chute é maior que a de passe. Os valores são ponto de partida: a sensação final de peso, quique, alcance e precisão precisa ser ajustada no Play Mode e em aparelho real.


A recepção também tem um primeiro toque orientado: o amortecimento considera o alinhamento entre a trajetória da bola e a direção pretendida pelo atleta, além do atributo de controle da equipe. Jogadores com maior controle amortecem melhor; recepções alinhadas preservam um pouco mais de velocidade para seguir em movimento. A bola só pode ser dominada até o limite de velocidade configurado. Na condução, o alvo acompanha a direção de movimento e se afasta um pouco mais durante sprint; a proteção reduz a distância. O validador confere a presença dessas regras, mas o ajuste final depende de testar passes curtos, longos e fortes no Play Mode.


A disputa corporal usa a distância-base de roubo uma única vez. A resistência extra de quem protege a bola é aplicada centralmente por `BallController.TrySteal`, evitando penalidade duplicada. O validador também procura a antiga chamada com penalidade empilhada.


A IA defensiva pode iniciar a tentativa de disputa corporal antes de entrar no raio de domínio da bola. `challengeDecisionDistance` controla a distância de decisão; a própria ação `BodyChallenge` continua exigindo proximidade válida entre os atletas e em relação à bola. Ajustar no Play Mode para evitar tentativas visivelmente fora de alcance.


## Recuperação de bolas soltas e rebotes

Quando a bola fica sem dono — inclusive após uma defesa do goleiro — a IA da equipe amostra pontos futuros ao longo de um horizonte curto e escolhe o atleta com menor tempo estimado de chegada. O cálculo usa a velocidade horizontal atual da bola, limita o ponto previsto aos limites da quadra e estima o tempo de deslocamento do jogador. Os companheiros recebem posições de apoio distribuídas ao redor do ponto de interceptação, reduzindo a tendência de todos correrem diretamente para a bola.

Os parâmetros `interceptHorizon`, `interceptSampleStep`, `interceptSpeedEstimate` e `looseBallSupportSpread` são verificados pelo validador. A velocidade do atleta é uma estimativa, não uma simulação de pathfinding; quique, colisões e mudanças bruscas de direção podem alterar o ponto real. Ajustar no Play Mode com rebotes laterais, bolas lentas e bolas rápidas.

## Disputas defensivas e retomada de pressão

A IA defensiva agora diferencia o intervalo após uma disputa corporal vencida e uma tentativa frustrada. Ao vencer, respeita uma recuperação maior antes de iniciar outra ação; se falhar, pode tentar novamente mais cedo, desde que os requisitos reais de distância e posse ainda sejam atendidos por `PlayerActions.BodyChallenge`. Isso evita que uma tentativa fora de tempo deixe o defensor passivo durante todo o intervalo padrão de ações.

Os campos `failedChallengeRetryDelay` e `successfulChallengeRecovery` são validados. O ajuste não garante roubo de bola: alcance, proteção do adversário e cooldown interno continuam limitando a ação. Avaliar no Play Mode para evitar disputas repetidas com aparência de spam.

A IA de equipe distribui os jogadores de apoio entre faixas preferenciais (esquerda, central e direita), ponderadas pela distância, pressão adversária e ocupação por companheiros. Quando o portador fica pressionado, o coordenador procura automaticamente uma opção de passe entre os companheiros, considerando espaço livre, progressão e risco de interceptação na linha; o atleta escolhido faz um desmarque curto para oferecer saída. A janela temporária evita trocar o corredor a cada atualização. Isso é uma heurística de apoio, não uma simulação completa de visão ou impedimento. O campo `supportLanePreferenceWeight` controla o quanto cada atleta tende a preservar sua faixa. Na recomposição defensiva, os marcadores são atribuídos dinamicamente: cada defensor de cobertura procura o adversário mais próximo ainda não marcado, considerando uma pequena prioridade para o portador da bola. Isso reduz trocas fixas por índice e evita que dois defensores persigam o mesmo atacante quando há opções suficientes; se houver mais defensores que adversários, a marcação pode ser compartilhada. A posição continua goal-side, com cobertura do corredor central e espaçamento em relação ao companheiro que pressiona. Os campos `markingDepth`, `centralCoverDepth` e `coverLaneSpacing` controlam essa estrutura e são conferidos pelo validador. Validar no Play Mode quando os atacantes cruzarem posições, ocuparem o mesmo corredor e inverterem rapidamente a direção.


## Decisão de finalização e corredor de chute

Antes de finalizar, a IA avalia três alvos na largura do gol (esquerdo, central e direito) e estima o risco de um defensor interceptar cada trajetória. Ela escolhe o corredor com menor risco. Se a linha de chute estiver muito congestionada e existir um companheiro elegível com uma linha de passe melhor, a IA prefere tocar; se não houver passe viável, tenta a finalização disponível em vez de ficar sem agir. Fora da zona de finalização, procura um passe válido e só usa o chute como alternativa final.

Os campos `shotLaneClearance`, `maxShotLaneRisk` e `shotTargetOffset` controlam a avaliação e são conferidos pelo validador. A análise usa distância geométrica entre defensores e segmento de trajetória: não prevê bloqueios por animação, velocidade do defensor, curva real da bola ou alcance do goleiro. Ajustar no Play Mode com defensores alinhados, chutes diagonais e situações sem companheiros livres.

## Transição ofensiva após recuperar a posse

Quando a equipe passa de sem posse para posse controlada, o coordenador abre uma janela curta de contra-ataque. Ele avalia os companheiros elegíveis e escolhe um corredorista com base em progressão à frente, distância, espaço em relação aos defensores e risco da linha de passe. Durante a janela, os atletas de apoio avançam em profundidade e o corredorista escolhido recebe um avanço adicional; a opção de saída sob pressão continua tendo prioridade quando aplicável. A lógica não altera a decisão do portador controlado pelo usuário nem força um passe automático.

Os parâmetros `counterAttackDuration`, `counterAttackSupportDepth` e `counterAttackRunnerDepth` regulam duração e profundidade dos movimentos e são verificados pelo validador. É uma heurística de transição, não uma jogada ensaiada nem pathfinding. Testar recuperações no centro e nas laterais, observando se o corredorista não cruza a trajetória do portador e se os apoios não avançam para fora da quadra.

## Transição defensiva após perda da posse

O coordenador detecta quando a equipe deixa de ter a posse e abre uma janela curta de recomposição. Durante essa janela, o atleta mais apto continua pressionando o portador ou atacando a bola solta; os demais aproximam suas posições de uma linha compacta, recuando em direção ao próprio gol e reduzindo o espaçamento lateral. Ao fim da janela, a equipe retorna à marcação individual dinâmica e à cobertura central já existentes.

Os parâmetros `transitionRecoveryDuration`, `transitionRetreatDepth` e `transitionCompactSpacing` controlam a duração e a forma do recuo e são verificados pelo validador. O comportamento é uma heurística de transição, não uma formação tática completa: testar no Play Mode perdas de posse no centro, nas laterais e perto da própria área, observando se o perseguidor não abandona a pressão e se os outros dois atletas não recuam para dentro do gol.

## Goleiros — previsão de trajetória

A previsão lateral do goleiro só é aplicada quando a bola está se deslocando em direção à linha protegida e o cruzamento previsto ocorre dentro de `predictionLimit`. Não se deve limitar artificialmente tempos de chegada longos ao horizonte máximo, pois isso faz o goleiro reagir a uma posição de interceptação prematura. O validador verifica o horizonte de previsão, a velocidade de deslocamento e o alcance lateral. Testar chutes cruzados e rasteiros no Play Mode; mergulhos e animações de defesa ainda não fazem parte deste protótipo.


## Goleiros — reação lateral procedural

Quando a bola viaja em direção ao gol, a previsão calcula o ponto de cruzamento. Se a bola estiver próxima da linha e o ponto previsto exigir deslocamento lateral significativo, o goleiro inicia uma reação curta: aumenta temporariamente a velocidade lateral e inclina o modelo visual na direção da defesa. A recarga impede que a animação seja reiniciada a cada passo de física. Os parâmetros de duração, recarga, distância de disparo, velocidade e inclinação são validados pelo menu **Tools > QUADRA > Validate Prototype**.

Esta é uma reação procedural simples; a defesa ativa e o rebote físico são tratados separadamente na seção de defesas. Ainda não há animação de corpo inteiro nem captura da bola. Ajustar e testar chutes centrais, cruzados, rasteiros e altos no Play Mode.


## Goleiros — defesas ativas e rebotes

Quando um chute cruza a linha protegida, o goleiro estima o ponto e a altura de chegada da bola, considera o deslocamento lateral que consegue fazer e só tenta a defesa dentro de uma janela curta junto à linha. A defesa aplica uma deflexão física controlada no Rigidbody: a bola perde parte da velocidade, recebe impulso para fora do gol e um componente lateral, e continua livre para qualquer atleta disputar. O goleiro não ganha posse. A recarga impede defesas repetidas no mesmo lance.

Os parâmetros de alcance, profundidade, altura, recarga e meia-largura útil do gol, além da retenção e dos limites de velocidade do rebote, são verificados pelo validador. O goleiro não mergulha nem registra defesa em chutes projetados para fora dos postes. O cálculo é uma aproximação balística simples; colisões, quique, ângulos e sensação final ainda precisam ser calibrados no Play Mode. Chutes muito altos, muito abertos ou fora do alcance não devem ser tratados como defesas.

## Goleiros — alcance físico durante a defesa

Além da inclinação visual e do deslocamento acelerado, o CapsuleCollider do goleiro aumenta temporariamente seu raio durante o mergulho e desloca levemente seu centro na direção da defesa. Isso amplia a área física de contato por um intervalo curto. A defesa ativa também calcula o cruzamento previsto e aplica um rebote controlado quando a bola está dentro do alcance configurado. Ao terminar o mergulho, raio e centro originais são restaurados.

O validador verifica o intervalo do multiplicador de raio, alcance lateral adicional e presença/tamanho do CapsuleCollider. Isso ainda não representa animação de queda, agarrão ou defesa garantida: a resposta do rebote depende da simulação física e precisa ser ajustada no Play Mode.


## Movimentação sem bola e pontos de recepção

Na fase ofensiva, cada atleta controlado pela IA avalia nove pontos possíveis (três profundidades e três corredores) para oferecer uma linha de passe. A escolha considera distância de deslocamento, espaço em relação aos defensores, congestionamento por companheiros, conexão com o portador e risco geométrico da linha de passe. O ponto recebe uma antecipação curta na direção do movimento do portador, para que o recebedor ataque o espaço à frente em vez de permanecer parado esperando a bola.

Os parâmetros `receivingLeadDistance`, `receiverMinimumSeparation`, `receivingSpaceWeight` e `receivingLaneRiskWeight` regulam a antecipação, o espaçamento e a avaliação do espaço livre; o validador confere seus limites e a presença da lógica no código. A escolha é atualizada no intervalo de decisão da equipe e continua subordinada às ordens existentes de pressão, contra-ataque e corrida ofensiva. É uma heurística de posicionamento, não previsão de trajetória ou pathfinding: testar no Play Mode passes em movimento, trocas rápidas de posse e situações em que dois recebedores disputem o mesmo corredor.


## Recepção ativa de passes em movimento

Quando a bola fica livre logo após um toque de um atleta da própria equipe, o coordenador identifica o último passador e avalia a trajetória horizontal da bola em pequenos intervalos. Entre os companheiros com IA ativa, escolhe um único recebedor que consiga alcançar um ponto futuro da trajetória antes ou pouco depois da chegada estimada da bola. Os demais mantêm suas funções de apoio; a equipe adversária continua disputando a bola normalmente. O sistema não força a posse nem teletransporta o atleta: apenas altera o ponto tático de corrida, e o domínio continua sujeito à física e ao raio normal de controle.

Os parâmetros `passReceptionHorizon`, `passReceptionSampleStep`, `passReceptionLaneRadius` e `passReceptionArrivalWeight` regulam a janela de previsão e a seleção do recebedor. A estimativa usa velocidade horizontal e tempo de deslocamento aproximado; não calcula quique, curva, bloqueio ou trajetória aérea completa. Testar no Play Mode passes rasteiros, passes fortes, passes altos, interceptações adversárias e rebotes de goleiro. A recepção ativa só deve assumir a corrida quando o último toque pertence à própria equipe e ainda está dentro da janela configurada.


## Passe direcionado ao movimento do recebedor

A seleção de passe da IA agora considera o deslocamento atual do companheiro. Em vez de mirar sempre na posição instantânea do atleta, calcula um ponto ligeiramente à frente da direção em que ele está correndo. A avaliação de progressão, distância, pressão sobre o recebedor e risco de interceptação é feita usando esse ponto antecipado, e o passe é direcionado para ele.

O parâmetro `passLeadDistance` limita a antecipação. Se o companheiro estiver parado, o alvo permanece praticamente na posição atual. Isso melhora a coerência de passes para atletas em corrida, mas ainda não simula a curva, a velocidade exata da bola, a aceleração do recebedor ou a reação do marcador. Calibrar no Play Mode passes para frente, laterais e em profundidade para evitar bolas lançadas longe demais.


## Detalhamento visual dos uniformes

O gerador procedural dos atletas acrescenta agora painéis nos ombros, faixa frontal, gola, detalhes laterais do short, meias, acabamento das chuteiras e cabelo. Os elementos de acabamento usam a cor secundária da equipe, enquanto a camisa e os painéis de ombro acompanham a cor primária. A aplicação de cores continua usando `MaterialPropertyBlock`, evitando criar uma cópia de material para cada atleta durante a troca de equipe.

Esses elementos continuam sendo geometria provisória low-poly gerada por primitivas Unity. Não substituem modelos 3D autorais, UVs, texturas, rigging ou animações profissionais. Depois de regenerar a arena, conferir no Inspector se todos os detalhes aparecem corretamente e se a paleta acompanha a seleção dos dois times.


Os goleiros também passaram a ficar vinculados ao controlador visual da própria equipe. Assim, a seleção de cores aplica os detalhes do uniforme tanto aos jogadores de linha quanto ao goleiro, sem incluir o goleiro nas listas de formação ou de IA dos atletas de linha.

## Sincronização da locomoção com o deslocamento real

O `PlayerMotor.ActualSpeedNormalized` expõe a velocidade horizontal medida pelo `CharacterController` depois do movimento, normalizada pela velocidade esperada do atleta e pelo estado de sprint. O `PlayerVisualAnimator` usa esse valor no blend da passada em vez de tratar a intensidade do comando como velocidade efetiva. Quando o atleta encontra uma parede, outro jogador ou outro bloqueio, a animação reduz a cadência conforme o deslocamento realmente permitido. O valor é consultado no `LateUpdate`, depois da movimentação do motor. Essa sincronização deve ser observada no Play Mode em arrancadas, mudanças de direção, contenção e colisões; não substitui uma animação de contato física nem um sistema de IK.

## Carregamento visual do chute

O botão de chute por toque e o botão B/Circle do controle iniciam uma fase de preparação visual enquanto permanecem pressionados. O progresso é enviado a `PlayerVisualAnimator` e altera gradualmente a postura do atleta; ao soltar, `PlayerActions.ShootCharged` aplica a potência correspondente e inicia a animação de finalização. Se o jogador perder a posse, trocar de atleta, sair do foco ou cancelar o toque, a preparação é cancelada sem disparar um chute involuntário. Tanto o toque quanto o controle calculam a carga pelo tempo real entre pressionar e soltar, usando uma janela configurável. A pose é procedural e não representa ainda contato preciso pé-bola; sincronização temporal e sensação de potência precisam ser avaliadas no Play Mode.


## Sincronização do contato e recuperação do chute

O carregamento por toque e controle prepara o atleta antes da finalização. Quando `BallController.Kick` aceita o chute, retorna confirmação; somente então `PlayerActions` inicia a fase visual de contato no mesmo frame lógico da aplicação do impulso à bola. A pose de preparação é fornecida pelo carregamento; a animação de saída começa no contato e combina impulso da perna, contrapeso dos braços e inclinação do tronco, seguindo para uma recuperação suavizada. A intensidade visual acompanha a carga aplicada. Se a física rejeitar a tentativa, a animação de chute não é iniciada.

O caminho do Input System moderno e o caminho legado chamam `BeginShotCharge`; o botão de toque mantém o mesmo ciclo de pressionar, atualizar, soltar ou cancelar. O validador verifica a presença dessa integração e das fases de contato/recuperação. Essa checagem é estrutural: ainda é necessário observar no Play Mode se o contato visual coincide com o deslocamento da bola em diferentes taxas de quadros e calibrar os ângulos no modelo final.


## Animação dos passes e confirmação física

Os passes rasteiros, em profundidade e altos iniciam a animação somente depois que `BallController.Kick` confirma a aplicação do impulso. O passe curto usa uma preparação compacta e acompanhamento baixo; o passe em profundidade recebe um balanço um pouco mais forte; o passe alto usa perfil separado, com abertura dos braços, inclinação e maior elevação da perna no acompanhamento. O alias `PlayKick` foi alinhado ao passe para impedir que uma chamada genérica de chute de bola reproduza a finalização de gol.

Os perfis são aproximações procedurais sobre a geometria low-poly atual. A direção da perna de contato ainda depende da orientação do modelo e não há IK para posicionar o pé exatamente na bola. O validador verifica a existência dos perfis e a confirmação do impulso, mas a leitura visual, a duração e a correspondência com a trajetória precisam ser avaliadas no Play Mode.


## Orientação do recebedor e primeiro domínio

Quando um atleta recebe um passe em movimento e está parado, o `PlayerMotor` recebe uma orientação temporária para virar o corpo na direção de onde a bola está chegando. Se o atleta já estiver se deslocando, a direção de corrida continua tendo prioridade. A rotação usa interpolação exponencial independente da taxa de quadros para evitar mudanças bruscas.

O primeiro toque também identifica de qual lado a bola chega em relação ao atleta. `PlayerVisualAnimator` usa esse lado para abrir a postura e ajustar a perna de recepção, enquanto a retenção de velocidade da bola continua sob responsabilidade da qualidade de controle e do alinhamento do toque. Não há IK nem contato pé-bola modelado: trata-se de preparação visual procedural.

## Postura de proteção da bola

Enquanto o atleta possui a bola e `PlayerActions.IsShielding` está ativo, o visual mistura gradualmente uma postura de proteção: braços mais fechados, base ligeiramente flexionada e tronco inclinado. Ao encerrar a proteção ou perder a posse, a postura retorna suavemente à locomoção normal. A movimentação continua ativa, com o redutor de velocidade e a resistência física existentes no motor e na disputa pela bola.

O validador verifica a presença da orientação temporária, do domínio lateral e da postura de proteção. A avaliação de leitura visual, colisões, lado correto do pé e transições de animação depende de execução no Play Mode e de um modelo com rig adequado.


## Primeiro toque conduzido e drible em curva

Ao dominar a bola já em movimento, o atleta que está dando direção recebe uma pequena extensão temporária do alcance de condução. O efeito é curto e proporcional ao alinhamento do primeiro toque, para favorecer a saída em velocidade sem transformar a bola em um objeto preso ao pé.

Durante a condução, o controlador compara a direção atual com a anterior. Mudanças mais bruscas aumentam o deslocamento lateral do toque, com o lado definido pelo sentido real da curva. A finta também informa seu lado ao controlador da bola, que aplica um toque lateral temporário coerente com o corte. A resposta final depende da calibração de física no Play Mode.

## Recuperação defensiva após fintas

Quando um defensor próximo identifica uma finta recente do portador, ele não congela mais completamente. A IA calcula uma direção de recuperação combinando o lado oposto ao corte e o afastamento do atacante, para tentar contornar a finta e voltar à disputa. É uma reação heurística local, não previsão avançada nem pathfinding.


## Proteção física, contato e transição para finalização

A resistência da proteção de bola agora considera o ângulo de aproximação do adversário em relação à frente do atleta. A disputa fica mais difícil quando o defensor precisa atravessar a postura protegida, sem tornar o portador invulnerável.

O deslocamento por contato e o stagger usam uma resistência angular compartilhada: a postura de proteção reduz mais o impacto recebido pela frente e menos o impacto lateral/traseiro. O CharacterController continua resolvendo colisões com a geometria da arena.

Na finalização após sprint, o estado de corrida é encerrado para a animação e para o consumo de stamina, mas o movimento conserva um pequeno impulso por uma janela curta. Isso suaviza a passagem entre condução acelerada e chute, sem manter o sprint ativo durante o gesto.


## Lote de refinamento — condução, recepção e disputas (5 etapas)

1. **Condução em velocidade:** o espaçamento da bola considera a velocidade real do atleta. Em curvas fechadas, o alvo se aproxima para reduzir a exposição; a velocidade de acompanhamento muda de forma adaptativa e é limitada por aceleração física.
2. **Recepção de passes fortes:** o limite de velocidade controlável varia com o atributo de controle. A absorção do primeiro toque também considera a velocidade recebida, o alinhamento corporal e a técnica.
3. **Bolas divididas:** a previsão de interceptação da equipe considera desaceleração horizontal aproximada, evitando projetar a bola como se mantivesse velocidade constante indefinidamente.
4. **Passes após sprint:** passe curto, passe em profundidade e passe alto encerram o sprint, mas conservam uma pequena transição de movimento, igual à finalização.
5. **Pressão defensiva:** o defensor que persegue um portador considera uma projeção curta da posição da bola baseada em sua velocidade atual, tentando interceptar a trajetória em vez de perseguir apenas o ponto presente.

Esses comportamentos são heurísticas de gameplay e física simplificada. Precisam ser calibrados em Play Mode, especialmente em passes fortes, curvas rápidas, disputas simultâneas e colisões entre atletas.


## Lote de inteligência e finalização — 5 etapas

1. **Interceptação de passes:** a trajetória horizontal prevista considera desaceleração aproximada; a seleção do recebedor também avalia se um adversário consegue chegar antes ao ponto de encontro.
2. **Apoio sem bola:** profundidade e largura dos corredores de apoio aumentam moderadamente conforme a velocidade real do portador, preservando a separação entre companheiros e a avaliação de espaço.
3. **Variedade de finalizações:** a IA compara os corredores de chute e penaliza alvos cobertos pela posição atual do goleiro, favorecendo a escolha do lado menos protegido quando existe espaço.
4. **Bolas aéreas e rebotes:** o contato com o piso aplica retenção horizontal leve e limita o excesso de velocidade vertical após o quique; a bola continua sob controle do Rigidbody.
5. **Goleiro no um contra um:** quando um atacante controlando a bola se aproxima da área defensiva, o goleiro avança gradualmente e ajusta a cobertura lateral. Ao identificar chute com trajetória prevista, volta a priorizar a linha de defesa.

As previsões de chegada e as respostas da IA são aproximações. A eficácia real, o equilíbrio entre goleiro e atacante e o comportamento dos quiques exigem compilação e testes no Unity Play Mode.


## Lote de estabilidade e recuperação — 5 etapas

1. **Desconexão de controle:** quando o gamepad deixa de ser detectado, o controlador libera sprint, proteção, contenção, pressão de segundo jogador, carga de chute e movimento analógico. A rotina também é reutilizada ao desativar o componente.
2. **Reset de atletas:** reposicionamento após gol ou reinício limpa orientação temporária, inércia de ação, finta, disputa, stamina e entradas residuais, evitando carregar estados da jogada anterior.
3. **Segurança de pausa e cena:** ao desativar o controlador de fluxo, a escala global de tempo volta a 1, evitando deixar a aplicação congelada durante troca/encerramento de cena.
4. **Goleiro no um contra um:** o ajuste lateral agora considera uma previsão curta da direção de movimento do atacante, em vez de olhar apenas sua posição atual.
5. **Validação de estabilidade:** o validador estrutural verifica a presença das rotinas de recuperação do gamepad, limpeza de estados, restauração do tempo e antecipação lateral do goleiro.

A validação é estática. Desconexão física de controles Bluetooth, pausa em segundo plano, reinícios consecutivos e situações reais de um contra um ainda precisam de testes no Unity e em dispositivo.


## Reinício de bola fora e segurança multitoque

O MatchManager agora interrompe a partida quando a bola ultrapassa os limites de segurança configurados da arena ou cai abaixo do piso. Após uma breve pausa, a bola retorna ao ponto central e os atletas voltam aos pontos de formação; o cronômetro continua preservado. O bloqueio de estado durante a reposição impede que várias verificações iniciem reinícios simultâneos. Como a arena atual possui paredes físicas, essa rotina funciona como proteção para bolas que escapem por cima ou por falhas de colisão; ainda não implementa regras completas de lateral, escanteio ou tiro de meta.

O joystick touchscreen mantém o identificador do dedo que iniciou o controle. Toques simultâneos nos botões de ação não deslocam nem soltam o analógico virtual, e a liberação de outro dedo não interrompe o movimento. O componente também ignora retângulos sem área útil e limpa o estado ao ser desativado, quando o aplicativo perde foco ou entra em suspensão.

O validador estrutural confere a detecção/reinício de bola fora, o isolamento do ponteiro do joystick e a recuperação do analógico após perda de foco/suspensão. No aparelho real, confirme que o movimento para imediatamente ao alternar de aplicativo, bloquear a tela e retornar; também teste multitoque e escapadas de bola no Play Mode.


## Recuperação segura do goleiro

Se o objeto do goleiro for desativado durante um mergulho, o componente agora restaura o raio e o centro originais do CapsuleCollider e retorna a pose visual à rotação neutra. Isso evita que a área de colisão ampliada ou a inclinação de defesa permaneçam aplicadas ao reativar o atleta. A detecção de bola fora também cobre a queda abaixo do piso, além de escapadas laterais, longitudinais ou acima da altura limite.


## Ajuste tático de apoio nas laterais

O apoio ofensivo agora reduz gradualmente a largura dos corredores quando o portador se aproxima da linha lateral. Isso evita que os companheiros mantenham uma distribuição excessivamente aberta e oferece opções de passe mais próximas por dentro. Em zonas centrais, a largura dinâmica anterior é preservada e ainda pode se expandir moderadamente conforme a velocidade do portador. O ajuste é posicional e heurístico; precisa ser observado em ataques pelas duas laterais para garantir que não concentre jogadores demais.


## Reposicionamento dos goleiros nos reinícios

O MatchManager agora também guarda a referência dos goleiros e solicita que cada um retorne à posição inicial após gol, bola fora ou reinício manual da partida. O método limpa temporizadores de mergulho/defesa, restaura o CapsuleCollider e neutraliza a inclinação visual. Isso impede que um goleiro permaneça adiantado após uma jogada interrompida. A rotina depende de os goleiros estarem ativos quando o MatchManager inicializa; confirmar essa integração na cena gerada.


## Recuperação de gol e interrupções do aplicativo

A rotina após gol agora chama explicitamente o reset dos goleiros, assim como a reposição por bola fora e o reinício manual. O controlador de gamepad também libera sprint, proteção, contenção, pressão de segundo jogador, movimento e carga de chute quando o aplicativo perde foco ou entra em pausa/suspensão. Isso cobre interrupções comuns ao alternar de aplicativo ou bloquear a tela; a retomada ainda precisa ser validada com controle Bluetooth real.


## Bloqueio de comandos durante pausa

O GamepadInputController agora interrompe a leitura de comandos quando Time.timeScale está zerado e libera estados contínuos que ainda estiverem ativos. Isso evita que sprint, proteção, contenção ou carga de chute permaneçam pressionados durante a pausa e sejam reaplicados pelo loop de entrada. O controle volta a ser lido normalmente após retomar a partida.


## Retomada da pausa pelo controle e bloqueio do toque

A pausa agora mantém o botão Start/Options funcional: enquanto o jogo está parado, o controlador aceita apenas esse comando e chama Resume, sem processar movimento, chute ou ações de jogo. O caminho Input System e o fallback legado foram contemplados. Os botões de toque também cancelam ações contínuas se a partida entrar em pausa e recusam novos toques de gameplay até a retomada. Isso evita que sprint, proteção ou carregamento de chute atravessem a pausa.


## Fluxo após o fim da partida

O painel de resultado agora oferece duas saídas claras: jogar novamente, que reinicia placar, cronômetro, bola, atletas e goleiros; ou retornar ao menu principal, carregando a cena MainMenu. O validador estrutural confere a existência do painel, que ele comece oculto, e os nomes dos métodos conectados aos dois botões. A navegação real entre cenas precisa ser testada no Editor/Play Mode.


## Configurações de áudio

A tela Configurações inclui um controle deslizante de volume geral (0–100%). A alteração é aplicada em tempo real por AudioListener.volume e o percentual aparece ao lado do controle. O valor inicial acompanha o volume atual do aplicativo durante a execução. O validador verifica o controlador, as referências e a estrutura do slider.


## Configurações de qualidade gráfica

A tela Configurações também permite alternar entre os perfis cadastrados em Project Settings > Quality. A seleção usa QualitySettings.SetQualityLevel, aplica as mudanças imediatamente e salva o índice escolhido em PlayerPrefs para as próximas execuções. Se o projeto tiver apenas um perfil, o botão fica desativado e o rótulo informa o perfil disponível. Os nomes e a quantidade de perfis dependem da configuração de cada plataforma no Unity; não são criados níveis gráficos fictícios pelo código.


## Otimização de inicialização da IA

Os seis atletas controlados pela IA agora compartilham uma única busca pelos goleiros da cena, em vez de cada instância executar sua própria busca no Awake. O cache é limpo no início de cada sessão do Unity e reconstruído se todos os objetos armazenados deixarem de existir, evitando reter referências destruídas ao trocar de cena. É uma redução de trabalho de inicialização; o impacto em FPS deve ser medido no Profiler em dispositivo real.


## Frame pacing em dispositivos móveis

O gerador adiciona MobilePerformanceSettings ao fluxo do menu e da arena. Em iOS e Android, o componente desativa VSync e solicita 60 FPS como limite-alvo, com clamp configurável entre 30 e 120. Em outras plataformas, não altera o frame pacing. Isso define uma meta, não garante 60 FPS: resolução, GPU, temperatura, física e carga real precisam ser medidos no Profiler e em aparelhos físicos.

## Otimização do controle de posse da bola

BallController agora guarda a referência de PlayerActions do atleta que está com a posse. A referência é atualizada somente quando a posse muda ou é liberada; o FixedUpdate deixa de executar GetComponent a cada passo de física. A lógica de proteção de bola e condução continua consultando o mesmo estado de shielding. O validador verifica que a busca não voltou para o loop de física.

### Cache de goleiros entre partidas

O cache compartilhado de goleiros só é aceito quando contém exatamente duas referências válidas. Se uma referência for destruída durante a troca de cena, o cache é reconstruído para a nova arena. O validador verifica essa condição estrutural; a troca de cenas ainda deve ser exercitada no Play Mode.

### Integridade da seleção pré-partida

Antes de carregar a arena, o menu valida se as equipes e formações existem, se os índices estão dentro dos arrays, se os assets não são nulos e se as equipes da casa e visitante são diferentes. Os índices também são limitados ao tamanho das listas na inicialização do menu.

## Verificação automatizada no GitHub Actions

O repositório inclui o workflow manual `.github/workflows/quadra-unity-ci.yml`. Ele usa o Unity Editor 2022.3.74f1 para gerar as cenas, executar o validador estrutural e compilar um player Linux de verificação. Esse player serve como smoke test de compilação; não é a build iOS final nem substitui o teste de gameplay em aparelho.

Antes de executar o workflow, configure estes três segredos em GitHub → Settings → Secrets and variables → Actions:
- `UNITY_LICENSE`: conteúdo do arquivo de licença Unity Personal `.ulf`.
- `UNITY_EMAIL`: e-mail da conta Unity associada à licença.
- `UNITY_PASSWORD`: senha da conta Unity.

Depois, abra Actions → QUADRA Unity CI → Run workflow. O artefato `QUADRA-Linux-Prototype` só será publicado se geração, validação e compilação terminarem com sucesso. Não coloque a licença, e-mail ou senha em arquivos do repositório.

A configuração dos segredos é uma ação da conta do proprietário; o assistente não tem acesso a esses valores e não deve recebê-los no chat.
