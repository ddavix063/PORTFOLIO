# AI Video Hunter

Painel local-first para registrar oportunidades de conteúdo, priorizar ideias, estruturar briefings e criar roteiros-base originais.

## O que funciona nesta versão
- Cadastro local de oportunidades com formato, plataforma, gancho e potencial de continuação.
- Índice heurístico de prioridade (não é previsão de viralização).
- Pipeline: Radar → Briefing → Roteiro → Produção → Revisão → Concluído.
- Geração de briefing e esqueleto de roteiro sem depender de API.
- Salvamento no navegador (localStorage), filtro por etapa e exportação JSON.
- Layout responsivo para desktop e celular.

## Como abrir
Abra `index.html` no navegador. Os dados ficam no armazenamento local daquele navegador/dispositivo. Exporte o JSON regularmente para backup.

## Limites explícitos
Esta versão **não** coleta tendências automaticamente, não baixa vídeos, não gera imagens/áudio/vídeo e não publica em redes sociais. A pontuação é uma heurística simples baseada nas informações preenchidas, não usa métricas externas.

## Próximas integrações reais
1. Backend seguro e banco de dados.
2. Fontes de tendências com APIs/feeds autorizados.
3. Adaptadores para provedores de geração de mídia (com limites/custos documentados).
4. YouTube Data API via OAuth.
5. TikTok Content Posting API, sujeito a escopos, consentimento, revisão e regras vigentes.

## Segurança e direitos
Nunca inserir tokens, client secrets ou chaves de API no frontend ou no Git. Usar variáveis de ambiente no backend. Não raspar plataformas nem reutilizar vídeos, músicas, personagens ou roteiros de terceiros sem licença ou autorização. A publicação deve exigir revisão de direitos e conformidade.

## Desenvolvimento
Sem dependências de build: HTML, CSS e JavaScript puro. O MVP foi desenhado para ser leve e abrir em hospedagem estática.