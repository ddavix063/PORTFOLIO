# QUADRA — Documento de design inicial

## Fantasia central
Entrar numa quadra de rua, montar um time, escolher como jogar e disputar partidas curtas em ambientes urbanos com personalidade.

## Pilares
1. **Controle responsivo:** o jogador deve responder imediatamente ao toque, sem sensação de atraso.
2. **Futebol legível:** bola, companheiros, adversários e espaços precisam ser fáceis de acompanhar na tela pequena.
3. **Partidas com ritmo:** transições rápidas entre menu, escalação, jogo e resultado.
4. **Identidade original:** equipes, atletas, uniformes, arenas, interface e trilha próprios.
5. **Escopo honesto:** priorizar uma partida completa e estável antes de adicionar dezenas de telas e modos vazios.

## Formato inicial da partida
- Modalidade: 3 contra 3 na linha + goleiro para cada equipe (4 atletas por lado).
- Câmera: terceira pessoa elevada, acompanhando a ação e ajustando o enquadramento.
- Controles: joystick virtual; passe; chute; botão contextual de pressão/roubo.
- Equipes: duas equipes fictícias no primeiro protótipo.
- Formações iniciais: 1-1-1 e 1-2.
- Arena: uma quadra urbana original, com limites claros e elementos visuais leves.
- Partida: duração configurável para testes; placar e cronômetro sempre visíveis.

## Fluxo de telas
Inicial → Jogar → Selecionar equipe → Formação → Arena → Partida → Resultado → Revanche.

## Requisitos da primeira versão jogável
- Movimento analógico em oito direções.
- Troca de jogador controlado.
- Bola com colisão e resposta previsível, incluindo breve bloqueio de retomada pelo próprio chutador após passe/finalização para permitir que a bola se afaste.
- Passe direcionado a um companheiro.
- Chute com direção e força.
- Posse e disputa de bola.
- Proteção de bola com botão pressionado: reduz a velocidade do portador, limita os toques de condução e ajuda a manter o corpo entre o adversário e a bola.
- Disputa física contextual: o botão CORPO tenta ganhar posição e deslocar o portador adversário em curta distância; o sprint aumenta moderadamente o impacto e a proteção reduz a eficácia do contato.
- Sprint com botão pressionado: acelera o atleta enquanto há movimento, consome uma reserva de energia e exige recuperação após o esgotamento; a barra de energia deve permanecer legível no HUD.
- Finta contextual: com a posse, o botão FINTA executa um corte lateral breve, alternando o lado a cada uso; a ação desloca o atleta sem soltar a bola, possui recarga e provoca uma pequena hesitação em um marcador de IA próximo.
- Goleiros que acompanham a largura da bola, antecipam chutes e tentam defesas físicas dentro do alcance; bolas defendidas devem voltar à quadra com rebote controlado, sem conceder posse automática ao goleiro.
- Adversários de linha que pressionam e tentam recuperar a bola; quando a bola está solta, a IA antecipa uma posição provável de interceptação; defensores sem a função de pressionar acompanham adversários distintos e protegem o lado do próprio gol.
- Companheiros que abrem linha de passe, escolhendo entre corredores laterais e centrais conforme a pressão dos defensores e o posicionamento dos próprios colegas.
- Movimentação de apoio com separação local entre companheiros, reduzindo sobreposição e aglomeração em corridas para receber o passe.
- Atletas controlados pela IA devem usar sprint em deslocamentos longos e respeitar a mesma reserva de energia e recuperação do jogador humano.
- O portador controlado pela IA deve proteger a bola quando um defensor se aproxima, abandonando a proteção para passar ou finalizar.
- Finalização inicial da IA direcionada ao gol adversário quando o atleta está em alcance de chute.
- Passe da IA direcionado a um companheiro elegível em posição avançada, avaliando defensores na linha do passe e a pressão sobre o receptor; avanço do portador em direção ao gol.
- Detecção de gol e reinício após gol.
- Pausa, fim de partida e revanche.

## Fora do primeiro marco
- Multiplayer online.
- Carreira longa.
- Loja com microtransações.
- Editor avançado de personagem.
- Centenas de itens cosméticos.
- Narração licenciada ou conteúdo de FIFA/EA.

Esses itens só entram quando a partida-base estiver divertida, estável e otimizada.

## Testes de aceitação
- Iniciar e concluir uma partida sem travamentos.
- Todos os botões respondem corretamente em tela sensível ao toque.
- O jogador consegue passar, chutar, marcar e sofrer gols.
- Chutes centrais, cruzados e rasteiros podem ser defendidos; o rebote permanece disputável e não fica preso ao goleiro.
- A IA não fica parada nem persegue a bola sem lógica.
- O enquadramento mantém a ação visível.
- O jogo mantém desempenho aceitável em iPhone real.