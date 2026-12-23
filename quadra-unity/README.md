# QUADRA

Jogo original de futebol de rua 3D, planejado primeiro para iPhone e desenvolvido em Unity/C#.

## Conceito

Partidas rápidas de futebol de rua com equipes fictícias, arenas compactas, controles por toque e identidade visual própria. A referência é o gênero de futebol arcade/rua — não uma cópia de FIFA/EA. O projeto não utiliza código, marcas, atletas, uniformes, arenas, áudio ou outros ativos proprietários de terceiros.

## Estado atual

**Base de protótipo Unity com gerador de cenas — ainda não é uma build testada ou instalável.**

O repositório já contém:
- movimentação do atleta, joystick virtual e troca do jogador controlado;
- posse, domínio, passe, chute e desarme da bola;
- IA coordenada inicial: um atleta pressiona a bola e os demais procuram linhas de apoio;
- placar, cronômetro, gols e reinício da partida;
- câmera de acompanhamento;
- dados de equipes e formações reutilizáveis, com atributos de velocidade, controle e chute aplicados aos atletas;
- controlador para aplicar a formação aos pontos de posicionamento das equipes;
- botões táteis de passe, chute, desarme, troca de jogador e pausa;
- menu inicial, configurações básicas e fluxo entre cenas;
- ferramenta do Editor que gera uma arena 3v3 provisória e as cenas de menu/partida;
- validador estrutural das cenas geradas.

O gerador cria uma formação-base 1-1-1 e aplica sua versão espelhada à equipe visitante. Também cria duas equipes fictícias com atributos diferentes: velocidade altera a movimentação, controle altera a distância de domínio e chute altera a força de passe/finalização. A seleção de formações por interface e os atributos completos de equipes ainda não estão implementados.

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

1. Gerar as cenas no Unity e corrigir eventuais erros de compilação.
2. Validar movimentação, posse, passe, chute, gols e reinício em uma partida completa.
3. Ajustar controles e interface para telas de iPhone.
4. Substituir os atletas provisórios por modelos, rig e animações próprios.
5. Melhorar a IA para marcação, apoio, ocupação de espaço e tomada de decisão.
6. Compilar e testar em aparelho real.

## O que ainda não está pronto

O repositório contém scripts C#, manifesto de pacotes e uma ferramenta Editor que gera duas cenas de protótipo dentro do Unity. As cenas ainda precisam ser geradas e validadas no Editor; não há cenas .unity pré-geradas, prefabs finais, modelos 3D profissionais, animações ou áudio. Seleção de equipes/formações por interface, progressão, tática avançada, multiplayer e testes de compilação/dispositivo continuam pendentes.

Para o passo a passo de montagem, leia [UNITY_SETUP.md](UNITY_SETUP.md). Para gerar uma build iOS é necessário o módulo iOS Build Support e um Mac com Xcode.

## Critério de qualidade

Uma tela bonita ou código enviado ao GitHub não significa que o jogo está pronto. O marco só será considerado funcional depois de compilar sem erros, jogar uma partida completa, validar os controles por toque e testar no aparelho-alvo.
