# QUADRA

Projeto de um jogo original de futebol de rua 3D, pensado primeiro para iPhone.

## Visão
QUADRA busca entregar partidas rápidas e competitivas de futebol de rua, com identidade própria, equipes fictícias, arenas compactas, controles adaptados ao toque e apresentação esportiva.

É inspirado no gênero e na estrutura de jogos de futebol arcade/rua. Não utiliza código, marcas, atletas, uniformes, arenas, áudio ou outros ativos proprietários de EA/FIFA.

## Plataforma e tecnologia
- Plataforma prioritária: iOS.
- Engine planejada: Unity, com projeto nativo e pipeline 3D otimizado para dispositivos móveis.
- Linguagem: C#.
- Renderização: URP, com qualidade escalável.
- Controle: joystick virtual e botões contextuais.

## Primeiro marco: vertical slice 3v3
1. Menu inicial.
2. Seleção entre duas equipes fictícias.
3. Escolha de formação predefinida.
4. Arena 3D compacta.
5. Partida 3 contra 3 com movimento, passe, chute, posse e IA básica.
6. Placar, cronômetro, gols e tela de resultado.
7. Opção de revanche.

## Sistemas posteriores
- Criação e personalização do atleta.
- Uniformes e cosméticos originais.
- Mais arenas e equipes.
- Dribles, fintas, habilidades e animações.
- Progressão, desafios e desbloqueios.
- Modos adicionais e multiplayer, após estabilizar o jogo principal.

## Estrutura planejada
- Assets/Game/Core: regras, estados e configuração da partida.
- Assets/Game/Player: controle, atributos e animação.
- Assets/Game/Ball: física, posse e interação.
- Assets/Game/AI: tomada de decisão dos jogadores controlados pelo jogo.
- Assets/Game/Match: times, formações, placar e cronômetro.
- Assets/Game/UI: menus e HUD.
- Assets/Game/Customization: atleta e uniformes.
- Assets/Art: modelos, materiais, arenas e efeitos.
- Assets/Audio: música e efeitos sonoros.

## Critério de qualidade
Cada marco precisa ser testável no aparelho-alvo. Não considerar uma tela bonita como jogo pronto: a jogabilidade, os controles por toque, o desempenho e a estabilidade precisam funcionar juntos.

## Estado
Planejamento inicial. Este repositório ainda não contém um projeto Unity compilável nem um build instalável para iPhone.