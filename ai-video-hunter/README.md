# AI Video Hunter

Studio local-first de descoberta, planejamento, produção e distribuição de vídeos. Versão atual: **0.10.0**.

## O que está implementado

### 1. Radar e inteligência editorial
- Google Trends RSS Brasil via backend local, cache de 10 minutos e fallback com indicação de dados antigos.
- Categorias e ângulos editoriais locais para transformar uma tendência em hipótese de conteúdo.
- Pipeline, índice heurístico, briefing, roteiros-base e backup JSON.

### Motor editorial isolado e testado
- `angle-engine.js` é compartilhado entre navegador e Node e testado separadamente.
- Classificação ampliada em português e quatro ângulos editoriais por assunto.
- Pontuação heurística explicável, sem prometer viralização.

### 2. Roteiro com IA
- Endpoint `POST /api/ai/script` compatível com APIs de chat no formato OpenAI Chat Completions.
- Retorno estruturado em JSON: conceito, público, duração, cenas, narração, prompts visuais, legenda e hashtags.
- A chave fica somente no backend, em `.env`.

### 3. Geração e montagem de mídia
- Adaptador `POST /api/media/generate` para provedores genéricos e integração nativa com Cloudflare Workers AI (`@cf/black-forest-labs/flux-1-schnell`). Na integração Cloudflare, imagens são salvas em `assets/generated/`; esse provedor não gera vídeos.
- Montagem vertical 1080x1920 em MP4 via FFmpeg, com cenas locais e narração opcional.
- O adaptador de mídia é um contrato genérico; APIs proprietárias podem exigir um adaptador específico. A resposta do gerador é exibida para que o usuário baixe/organize os arquivos gerados antes da montagem.

### 4. YouTube
- Upload via YouTube Data API v3 com sessão resumable.
- Privacidade padrão **privado**; o usuário escolhe privado, não listado ou público.
- Requer token OAuth válido com escopo `youtube.upload`.

### 5. TikTok
- Envio de vídeo como **rascunho para a caixa de entrada** via Content Posting API.
- Não tenta publicar diretamente no perfil sem as permissões e o fluxo de Direct Post aprovados.
- Requer app TikTok for Developers configurado e token OAuth com escopo `video.upload`.

## Instalação local (Windows)
1. Instale Node.js LTS (18 ou superior) em https://nodejs.org/ e marque a opção de adicionar ao PATH.
2. Baixe o ZIP da branch `ai-video-hunter-mvp` e extraia.
3. Abra a pasta `ai-video-hunter`.
4. Dê duplo clique em `INICIAR-WINDOWS.bat`. Na primeira execução ele cria `.env` a partir de `.env.example`, inicia o servidor e abre o painel.
5. Para verificar o ambiente e executar os testes, clique com o botão direito em `VERIFICAR-AMBIENTE.ps1` e escolha executar com PowerShell. Se a política do Windows bloquear o script, use no PowerShell: `powershell -ExecutionPolicy Bypass -File .\\VERIFICAR-AMBIENTE.ps1`.
6. O painel abre em `http://127.0.0.1:8787`. Para desligar, volte à janela preta e pressione Ctrl+C.

O FFmpeg é opcional para abrir o painel, mas obrigatório para montar MP4. Instale uma distribuição confiável de FFmpeg e adicione a pasta `bin` ao PATH. O painel indicará se ele foi detectado.

Para validar: `npm run check` e `npm test`. A CI valida sintaxe, parser RSS, motor editorial e contratos básicos das integrações.

## Configuração dos provedores

Abra o arquivo `.env` com o Bloco de Notas. Nunca envie esse arquivo, nem publique seus tokens no GitHub ou em conversas. Preencha apenas as variáveis do serviço que você realmente configurou.

### IA
Preencha:
- `AI_BASE_URL`: base URL do provedor compatível com Chat Completions (sem a rota final).
- `AI_API_KEY`: chave privada.
- `AI_MODEL`: identificador do modelo.

O servidor chama `{AI_BASE_URL}/chat/completions`.

### Geração de imagens com Cloudflare Workers AI (opção recomendada)
Defina no `.env` local:
- `MEDIA_PROVIDER=cloudflare-workers-ai`
- `CLOUDFLARE_ACCOUNT_ID`: Account ID da sua conta Cloudflare.
- `CLOUDFLARE_API_TOKEN`: token criado no painel Workers AI com permissões Workers AI Read e Workers AI Edit.
- `MEDIA_MODEL=@cf/black-forest-labs/flux-1-schnell` (modelo padrão).

O Hunter chama a REST API oficial do Workers AI e salva o PNG/JPEG retornado em `assets/generated/`. A resposta mostra o caminho relativo do arquivo. O modelo FLUX.1 Schnell é somente texto-para-imagem; ao solicitar vídeo, o app retorna uma mensagem clara de que outro provedor é necessário. A franquia gratuita documentada é de 10.000 Neurons por dia; limites e disponibilidade por modelo podem mudar. Consulte https://developers.cloudflare.com/workers-ai/platform/pricing/.

Para obter Account ID e token: abra https://dash.cloudflare.com/, entre em Workers AI, escolha Use REST API, crie um Workers AI API Token e copie também o Account ID. Nunca cole o token em conversas ou no GitHub; coloque-o apenas no `.env` local.

### Provedor genérico alternativo
Se usar outro serviço compatível, deixe `MEDIA_PROVIDER` diferente de `cloudflare-workers-ai` e preencha `MEDIA_API_URL`, `MEDIA_API_KEY` e, opcionalmente, `MEDIA_MODEL`. O contrato genérico espera `/images/generations` ou `/videos/generations`, Bearer token e JSON `{prompt, model}`.

### YouTube
1. Crie um projeto no Google Cloud e ative YouTube Data API v3.
2. Configure OAuth 2.0 e autorize a conta do canal com o escopo `https://www.googleapis.com/auth/youtube.upload`.
3. Coloque o access token válido em `YOUTUBE_ACCESS_TOKEN` no `.env`.
4. O upload inicia como privado por padrão. Access tokens expiram; atualize o token antes de usar novamente.

Documentação oficial: https://developers.google.com/youtube/data/guides/using_resumable_upload_protocol

### TikTok
1. Registre um app no TikTok for Developers e adicione Content Posting API.
2. Configure Login Kit e obtenha autorização do titular com o escopo `video.upload`.
3. Coloque o access token válido em `TIKTOK_ACCESS_TOKEN` no `.env`.
4. O envio implementado é para rascunho na caixa de entrada, para finalizar no TikTok.

A disponibilidade depende da aprovação do app, dos escopos e das regras da plataforma. A API pode exigir auditoria e limites por conta.

Documentação oficial: https://developers.tiktok.com/docs/en/content-posting-api-overview

## APIs locais
- `GET /api/health`
- `GET /api/trends?geo=BR`
- `GET /api/integrations/status` — informa apenas se cada variável está configurada; nunca revela segredos.
- `POST /api/ai/script`
- `POST /api/media/generate` — JSON: `{ "kind":"image|video", "prompt":"..." }`
- `POST /api/render` — JSON: `{ "scenes":[{"file":"assets/scene.mp4","duration_seconds":5}], "voiceover":"assets/voice.mp3" }`
- `POST /api/publish/youtube` — requer `{ "confirm":true, "file":"renders/final.mp4", "title":"..." }`.
- `POST /api/publish/tiktok-draft` — requer `{ "confirm":true, "file":"renders/final.mp4" }`.

O servidor aceita requisições de navegador apenas da própria origem local. Todos os caminhos de arquivo são restritos à pasta do projeto, inclusive após resolver links simbólicos. As entradas JSON têm limite de tamanho e validação básica. Ações de publicação exigem confirmação explícita no painel.

## Limites importantes
- Não há credenciais de terceiros incluídas. Sem configurar provedores e tokens, os indicadores permanecem pendentes e as chamadas retornam erro de configuração.
- O adaptador genérico de mídia não é compatível automaticamente com todos os fornecedores.
- Não há fluxo OAuth interativo dentro do painel: os tokens precisam ser obtidos no console oficial e configurados localmente. Tokens expiram e precisam ser renovados.
- A geração de mídia pode consumir créditos pagos. Este projeto não torna serviços pagos gratuitos.
- A renderização exige FFmpeg instalado.
- O upload para TikTok é rascunho; não é publicação automática.
- O feed do Google Trends não representa tendências específicas de vídeos nem prevê viralização.
- Os projetos permanecem no armazenamento local do navegador; exporte backups regularmente.

## Segurança e direitos
Nunca commite `.env`, tokens, arquivos OAuth ou mídia gerada. Não use conteúdo de terceiros sem licença. Revise roteiro, fatos, direitos de imagem, trilha e metadados antes de publicar. Não habilite publicação pública automática sem revisar a peça.
