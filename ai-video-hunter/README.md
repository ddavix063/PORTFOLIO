# AI Video Hunter

Painel local-first para descobrir assuntos em alta, priorizar oportunidades, estruturar briefings e criar roteiros-base originais. Versão atual: **0.6.0**.

## Funcionalidades
- Radar de tendências com consulta ao feed público Google Trends RSS (Brasil), pelo backend local.
- Cadastro manual de oportunidades e importação de uma tendência para o radar.
- Índice heurístico de prioridade (não é previsão de viralização).
- Pipeline: Radar → Briefing → Roteiro → Produção → Revisão → Concluído.
- Geração local de briefing e esqueleto de roteiro.
- Salvamento no navegador, filtro por etapa, exportação e importação validada de backup JSON.
- Parser RSS isolado e coberto por testes automatizados nativos do Node.js.\n- Laboratório de ângulos: categoriza tendências e sugere abordagens originais de curiosidade, história, debate e explicação visual.\n- Fallback do radar: quando a fonte externa falha, o backend pode servir o último cache e sinaliza dados desatualizados.\n- Layout responsivo, sem dependências npm de terceiros.

## Executar no Windows
1. Instale Node.js 18 ou superior.
2. Baixe/clique em **Code → Download ZIP** no GitHub e extraia a pasta.
3. Abra o Prompt de Comando dentro da pasta `ai-video-hunter`.
4. Execute `npm start`.
5. Abra `http://127.0.0.1:8787` no navegador.
6. No Radar, clique em **Buscar tendências do Brasil**.

Também é possível executar `node server.js` sem npm. Para validar o projeto, execute `npm run check` e `npm test` na pasta. Não abra apenas o arquivo HTML por duplo clique se quiser usar a busca de tendências: o navegador precisa acessar a API local servida pelo Node.

## Backup e restauração
- Use **Exportar backup** para salvar uma cópia JSON no computador.
- Use **Importar backup** para restaurar um arquivo exportado pelo painel. A importação substitui a lista atual; faça backup antes.
- Os dados continuam locais ao navegador. O backend não armazena projetos em nuvem.

## API local
- `GET /api/health` — estado do serviço.
- `GET /api/trends?geo=BR` — tendências RSS do país indicado por código ISO de duas letras.
- Cache de 10 minutos para reduzir chamadas ao feed, preservando o horário real da última atualização.\n- Se o feed ficar indisponível, o servidor pode entregar o último cache disponível e sinaliza que os dados estão desatualizados.\n- Parser ignora itens sem título ou URL HTTP(S) válida e limita a resposta a 25 itens.

## Limites explícitos
O feed mostra pesquisas em alta, não garante que um formato de vídeo viralizará. A integração ainda não coleta tendências do TikTok ou Pinterest, não baixa vídeos, não gera imagens/áudio/vídeo e não publica em redes sociais. O feed externo pode ficar indisponível ou alterar seu formato.

## Próximas integrações reais
1. Fontes adicionais de tendências por APIs/feeds autorizados.
2. Análise de sinais e agrupamento por nicho/formato.
3. Adaptadores para provedores de geração de mídia (com limites/custos documentados).
4. YouTube Data API via OAuth.
5. TikTok Content Posting API, sujeita a escopos, consentimento, revisão e regras vigentes.

## Segurança e direitos
Nunca inserir tokens, client secrets ou chaves de API no frontend ou no Git. Usar variáveis de ambiente no backend. Não raspar plataformas nem reutilizar vídeos, músicas, personagens ou roteiros de terceiros sem licença ou autorização. A publicação deve exigir revisão de direitos e conformidade.

## Dados
As oportunidades ficam no armazenamento local do navegador. Exporte o JSON regularmente para backup. Limpar os dados do navegador pode apagar o projeto local.
