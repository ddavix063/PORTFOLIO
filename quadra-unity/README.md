# QUADRA

Jogo original de futebol de rua 3D, planejado primeiro para iPhone e desenvolvido em Unity/C#.

## Conceito

Partidas rápidas de futebol de rua com equipes fictícias, arenas compactas, controles por toque e identidade visual própria. A referência é o gênero de futebol arcade/rua — não uma cópia de FIFA/EA. O projeto não utiliza código, marcas, atletas, uniformes, arenas, áudio ou outros ativos proprietários de terceiros.

## Estado atual

**Base de protótipo Unity com gerador de cenas — ainda não é uma build testada ou instalável.**

Já existem scripts-base para:
- movimentação do atleta, joystick virtual e troca do jogador controlado;
- posse, domínio, passe e chute da bola;
- IA simples de movimentação;
- placar, cronômetro, gols e reinício da partida;
- câmera de acompanhamento;
- dados de equipes e formações;
- botões de passe, chute e troca por toque;
- controlador inicial de menu e carregamento de cena;
- manifesto de pacotes Unity (URP, TextMeshPro e UGUI);
- ferramenta do Editor para gerar uma arena 3v3 provisória e as cenas de menu/partida;
- validador estrutural das cenas geradas.
- controlador inicial de menu, pausa e carregamento de cena;
- manifesto de pacotes Unity (URP, TextMeshPro e UGUI).

Documentação:
- [Documento de visão e design](GAME_DESIGN.md)
- [Guia de montagem da cena no Unity](UNITY_SETUP.md)

## Tecnologia

- Unity 2022.3 LTS ou LTS posterior compatível.
- C#.
- Universal Render Pipeline (URP).
- TextMeshPro para textos de interface.
- iOS como plataforma prioritária.

## Próximo marco: vertical slice 3v3

1. Cena de arena montada e validada.
2. Seis atletas com movimentação e colisões.
3. Domínio, passe, chute e gols confiáveis.
4. HUD, cronômetro e tela de resultado.
5. Controles táteis ajustados para iPhone.
6. Teste de desempenho e estabilidade em aparelho real.

## O que ainda não está pronto

O repositório contém scripts C#, manifesto de pacotes e uma ferramenta Editor que gera duas cenas de protótipo dentro do Unity. As cenas ainda precisam ser geradas e validadas no Editor; não há cenas `.unity` pré-geradas, prefabs finais, modelos 3D profissionais, animações ou áudio. Seleção de equipes/formações com aplicação de atributos, tática avançada, multiplayer e testes de compilação/dispositivo continuam pendentes.

Para o passo a passo de montagem, leia [UNITY_SETUP.md](UNITY_SETUP.md). Para gerar uma build iOS é necessário o módulo iOS Build Support e um Mac com Xcode.

## Critério de qualidade

Uma tela bonita ou código enviado ao GitHub não significa que o jogo está pronto. O marco só será considerado funcional depois de compilar sem erros, jogar uma partida completa, validar os controles por toque e testar no aparelho-alvo.
