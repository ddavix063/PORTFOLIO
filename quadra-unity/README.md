# QUADRA

Jogo original de futebol de rua 3D, planejado primeiro para iPhone e desenvolvido em Unity/C#.

## Conceito

Partidas rápidas de futebol de rua com equipes fictícias, arenas compactas, controles por toque e identidade visual própria. A referência é o gênero de futebol arcade/rua — não uma cópia de FIFA/EA. O projeto não utiliza código, marcas, atletas, uniformes, arenas, áudio ou outros ativos proprietários de terceiros.

## Estado atual

**Base de protótipo Unity com gerador de cenas e workflow de compilação automatizada configurado — ainda não é uma build iOS testada ou instalável.**

O repositório já contém:
- movimentação do atleta, joystick virtual e troca do jogador controlado;
- disputa física contextual: botão CORPO para tentar deslocar o portador adversário e disputar a posse; atletas protegendo a bola resistem melhor ao contato;
- posse, domínio, passe, chute, desarme e proteção de bola enquanto o botão é mantido pressionado;
- bloqueio curto de retomada pelo próprio chutador após passe/chute, evitando que a bola volte imediatamente à posse de quem acabou de tocar;
- condução com pequenos toques laterais alternados, distância ajustada à velocidade do atleta e acompanhamento físico da bola;
- raio real de domínio ajustado pelo atributo de controle da equipe;
- IA coordenada inicial: um atleta pressiona a bola quando o adversário tem a posse ou a bola está solta; quando a bola está livre, o perseguidor antecipa sua posição usando a velocidade atual; os demais defensores acompanham adversários distintos e tentam permanecer entre eles e o próprio gol; atletas controlados pela IA usam sprint em deslocamentos longos e administram a própria energia; quando carregam a bola sob pressão próxima, também usam proteção de posse; com a posse da própria equipe, os demais avaliam três corredores de apoio, buscando espaço longe dos marcadores e evitando aglomeração entre companheiros e aplicando separação local durante a movimentação;
- decisão inicial de finalização da IA: cada atleta recebe a posição do gol adversário e, quando está em alcance de ação e próximo o suficiente do gol, tenta chutar na direção dele;
- passe direcionado da IA: procura um companheiro em posição avançada e em distância viável, penalizando linhas de passe ocupadas e receptores pressionados; quando carrega a bola, o atleta controlado pela IA avança em direção ao gol adversário;
- dois goleiros controlados por IA, que acompanham a bola, antecipam cruzamentos e executam defesas calculadas por alcance/altura, produzindo rebotes físicos controlados e mantendo a bola livre para disputa;
- placar, cronômetro, gols e reinício da partida;
- câmera de acompanhamento;
- dados de equipes e formações reutilizáveis, com atributos de velocidade, controle e chute aplicados aos atletas;
- tela pré-partida no gerador, com seleção independente das equipes da casa/visitante e das formações;
- modelos provisórios estilizados para os atletas, montados com peças 3D separadas (camisa, cabeça, braços, shorts, pernas e chuteiras);
- animação procedural inicial de corrida e respiração em repouso, sincronizada com a intensidade do movimento;
- braços e pernas montados em pivôs de ombro/quadril, para que a animação procedural gire pelas articulações em vez do centro das peças;
- poses procedurais de ação para chute/passe e desarme, acionadas pelos comandos do jogador;
- controlador visual que aplica a cor primária à camisa e a secundária ao shorts/pernas, preservando materiais de pele e calçado;
- três formações táticas iniciais (1-1-1, 2-1 e 1-2), com posicionamento ancorado no lado correto da quadra;
- controlador para aplicar as escolhas da pré-partida e as formações aos pontos de posicionamento;
- botões táteis de passe, chute, desarme, proteção de bola, sprint por pressão contínua, finta e disputa física (CORPO), troca de jogador com busca segura por atletas válidos, seleção direcional e pausa;
- HUD móvel reorganizado em grade compacta, com placar e cronômetro separados, ajuste automático à safe area do aparelho e orientação padrão em paisagem;
- validador estrutural que detecta áreas de toque sobrepostas ou fora dos limites seguros;
- sistema de fôlego: sprint aumenta a velocidade enquanto há movimento, consome energia gradualmente, recupera automaticamente quando não está em sprint e bloqueia temporariamente a corrida ao esgotar; barra de energia no HUD;
- botão de finta com corte lateral curto, alternância de lado, animação procedural e breve hesitação da IA defensora próxima; a finta exige posse da bola e tem tempo de recarga;
- menu inicial, configurações de áudio e alternância persistente entre perfis gráficos configurados no Unity;
- ferramenta do Editor que gera uma arena 3 contra 3 com goleiros (quatro atletas por lado), além das cenas de menu/partida;
- validador estrutural das cenas geradas, incluindo a presença dos botões essenciais de passe, chute, desarme, proteção, corrida, finta e disputa física e a escalação de três jogadores de linha;
- liberação explícita de proteção e sprint na IA quando um defensor reage a uma finta, evitando manter estados de ação ativos após a interrupção do movimento.

O gerador cria duas equipes fictícias e três formações iniciais. O botão CORPO executa uma disputa física de curta distância: o sprint aumenta ligeiramente o impulso, a proteção de bola reduz o deslocamento sofrido e a tentativa de roubo respeita a distância de contato. A IA também usa essa ação quando pressiona um portador adversário. O botão CORRER funciona enquanto pressionado; a energia só é consumida durante a corrida em movimento, recupera automaticamente fora do sprint e exige recuperação mínima após esgotar. O botão FINTA executa um corte lateral curto com a bola dominada, alterna automaticamente o lado da finta e tem recarga para impedir repetição contínua. A tela pré-partida permite alternar a equipe da casa, a visitante e a formação de cada lado. As escolhas são transportadas para a arena; velocidade altera a movimentação, controle altera a distância de domínio e chute altera a força de passe/finalização. A seleção e a aplicação da paleta visual já estão implementadas no código e no gerador, mas ainda precisam ser executadas e validadas dentro do Unity Editor.

O sistema de goleiros agora combina acompanhamento lateral, reação procedural de mergulho e defesa ativa: quando a trajetória prevista cruza a linha dentro do alcance e da faixa de altura, o Rigidbody da bola recebe uma deflexão controlada. O rebote sai para a quadra, com componente lateral e limite de velocidade; a defesa não concede posse ao goleiro. Esse comportamento ainda exige calibração no Play Mode.

O fluxo de partida também possui recuperação de bola fora dos limites de segurança: a jogada é interrompida e a bola e os atletas retornam às posições de reinício sem alterar o placar ou o tempo restante. Isso é uma reposição simplificada no centro, não uma implementação das regras de lateral, escanteio ou tiro de meta. O joystick virtual identifica o dedo responsável pelo movimento, permitindo usar botões de ação simultaneamente sem perder o controle do analógico. A IA de apoio também comprime os corredores ofensivos quando o portador se aproxima das laterais, e os goleiros restauram o collider e a pose visual ao serem desativados durante um mergulho, além de retornarem à posição inicial nos reinícios da partida. O gamepad também libera os comandos contínuos ao perder foco, entrar em suspensão ou quando o jogo é pausado. Durante a pausa, o botão Start/Options volta a funcionar para retomar a partida; os botões de toque cancelam ações contínuas e bloqueiam novos comandos até a retomada. Ao terminar uma partida, o painel de resultado oferece revanche ou retorno ao menu principal.

Documentação:
- [Documento de visão e design](GAME_DESIGN.md)
- [Guia de montagem da cena no Unity](UNITY_SETUP.md)

## Tecnologia

- Unity Editor **2022.3.74f1** (versão fixada em `ProjectSettings/ProjectVersion.txt`).
- C#.
- Universal Render Pipeline (URP).
- TextMeshPro para textos de interface.
- iOS como plataforma prioritária.

## Próximo marco: vertical slice 3v3

1. Gerar as cenas no Unity e corrigir eventuais erros de compilação.
2. Validar no Unity a seleção de equipes/formações, a aplicação dos atributos/paletas e a restauração do atleta controlado na revanche.
3. Validar movimentação, posse, passe, chute, gols e reinício em uma partida completa.
4. Gerar novamente as cenas e validar o HUD em diferentes telas de iPhone, incluindo safe area, áreas de toque e orientação paisagem.
5. Substituir os atletas provisórios por modelos, rig e animações próprios.
6. Calibrar e ajustar as heurísticas de IA, física da bola e resposta dos goleiros em partidas completas.
7. Validar controles multitoque e gamepads Bluetooth em iPhone real.
8. Compilar a versão iOS e corrigir problemas específicos do dispositivo.

## O que ainda não está pronto

O repositório contém scripts C#, manifesto de pacotes e uma ferramenta Editor que gera duas cenas de protótipo dentro do Unity. As cenas ainda precisam ser geradas e validadas no Editor; não há cenas .unity pré-geradas, prefabs finais, modelos 3D profissionais, animações ou áudio. A seleção inicial de equipes/formações está implementada no código-fonte e no gerador, mas ainda depende de validação no Unity. Progressão, personalização de avatar, tática avançada, multiplayer e testes de compilação/dispositivo continuam pendentes.

Para o passo a passo de montagem, leia [UNITY_SETUP.md](UNITY_SETUP.md). Para gerar uma build iOS é necessário o módulo iOS Build Support e um Mac com Xcode.

## Critério de qualidade

Uma tela bonita ou código enviado ao GitHub não significa que o jogo está pronto. O marco só será considerado funcional depois de compilar sem erros, jogar uma partida completa, validar os controles por toque e testar no aparelho-alvo.


## Controles

O protótipo oferece controles por toque e uma camada de gamepad. O joystick virtual e os botões da tela continuam sendo o caminho independente; com controle físico, use o analógico esquerdo e os botões padrão documentados em `UNITY_SETUP.md`. O analógico físico assume o movimento quando o joystick virtual está parado. A compatibilidade final depende do modelo de controle e deve ser confirmada em iPhone real.


## Desempenho mobile

O gerador configura um alvo inicial de 60 FPS para iOS/Android e desativa VSync nessas plataformas. O alvo é uma solicitação ao runtime, não uma garantia de desempenho; a taxa real precisa ser medida em dispositivo físico.

## Verificação automatizada

Foi adicionado o workflow manual `.github/workflows/quadra-unity-ci.yml` para gerar cenas, executar o validador estrutural e compilar um player Linux de verificação no Unity 2022.3.74f1. Para executá-lo, configure os segredos `UNITY_LICENSE`, `UNITY_EMAIL` e `UNITY_PASSWORD` em Settings → Secrets and variables → Actions e rode **Actions → QUADRA Unity CI → Run workflow**. A compilação Linux verifica a compilação dos scripts e a geração das cenas; não equivale a uma build iOS nem a um teste de partida em aparelho.
