# QUADRA — guia de montagem no Unity

Este guia transforma os scripts do repositório em uma primeira cena jogável. **Ele não substitui a validação no Editor:** os arquivos C# ainda precisam ser importados, ligados no Inspector e testados em uma cena real.

## 1. Ambiente

- Unity 2022.3 LTS ou uma versão LTS posterior compatível.
- Template **3D (URP)**.
- Instalar o pacote **TextMeshPro** pelo Package Manager (Window > Package Manager).
- Para gerar um aplicativo iOS, é necessário o módulo **iOS Build Support** e um Mac com Xcode. O Unity Editor pode ser usado em outros sistemas para desenvolver e testar no computador.

Crie um projeto chamado `QUADRA`. Copie a pasta `Assets/Scripts` deste repositório para a pasta `Assets/Scripts` do projeto Unity.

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
4. Arraste o GameManager para a referência de MatchManager, se o script expuser esse campo.

**Importante:** valide a orientação dos gols em jogo. O lado que marca é determinado pela configuração do componente, não pelo nome do objeto.

## 7. Controles por toque

O Canvas deve usar Canvas Scaler em `Scale With Screen Size`.

### Joystick
1. Crie uma imagem-base e uma imagem-knob como elementos UI.
2. Adicione `TouchStick` à base.
3. Arraste os RectTransforms da base e do knob para os campos correspondentes do componente.
4. Arraste o componente TouchStick para `Movement Stick` de PlayerMotor do atleta controlado.

### Botões
1. Crie dois botões UI: passe e chute.
2. Adicione `TouchActionButton` a cada botão.
3. Arraste o PlayerActions do atleta controlado para a referência correspondente.
4. Configure a ação de um botão como passe e a do outro como chute, conforme as opções exibidas pelo componente.

O Input Manager legado é usado apenas como fallback no Editor/Standalone quando não há joystick atribuído. O controle por toque deve ser validado em um aparelho real.

## 8. HUD e resultado

1. Crie textos TextMeshPro para placar da casa, placar visitante e cronômetro.
2. Arraste cada texto para os campos do MatchManager.
3. Crie um painel de resultado inicialmente desativado e um texto TextMeshPro dentro dele.
4. Arraste o painel e o texto para `Result Panel` e `Result Text`.
5. Configure o botão de revanche para chamar `MatchManager.RestartMatch()`.

## 9. Câmera

Adicione `FollowCamera` à câmera principal e configure o alvo para o atleta controlado. Ajuste distância, altura e suavização no Inspector. Confira a câmera em orientação paisagem e retrato antes de definir a orientação final do jogo.

## 10. Teste obrigatório antes de chamar de jogável

Faça os testes nesta ordem:

- [ ] A cena abre sem erros vermelhos no Console.
- [ ] Os seis atletas aparecem nos pontos corretos.
- [ ] O atleta controlado responde ao joystick.
- [ ] A bola pode ser dominada e acompanha o atleta sem atravessar o chão.
- [ ] Passe e chute soltam a bola com força e direção previsíveis.
- [ ] A bola atravessa a área de gol e registra apenas um gol.
- [ ] Após o gol, atletas e bola voltam aos pontos corretos.
- [ ] O cronômetro termina a partida e mostra o resultado.
- [ ] Reiniciar a partida zera placar e tempo.
- [ ] HUD e controles não ficam cortados em telas de iPhone.
- [ ] Teste de desempenho e estabilidade no iPhone real.

## Estado técnico conhecido

O repositório contém scripts C# e documentação, não uma cena Unity pronta. Ainda faltam prefabs, modelos 3D finais, animações, áudio, materiais finais, telas de menu, seleção funcional de equipes/formações, validação de gols e testes de compilação/dispositivo. A IA atual é uma base simples, não uma inteligência tática avançada.

Não publique nem distribua uma build antes de cumprir a lista de testes.