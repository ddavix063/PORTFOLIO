const fs=require('node:fs');
const path=require('node:path');
const crypto=require('node:crypto');
const {spawn,spawnSync}=require('node:child_process');
const ROOT=__dirname;
function loadEnv(){const p=path.join(ROOT,'.env');if(!fs.existsSync(p))return;for(const line of fs.readFileSync(p,'utf8').split(/\r?\n/)){const m=line.match(/^\s*([A-Z0-9_]+)\s*=\s*(.*)\s*$/);if(m&&!process.env[m[1]])process.env[m[1]]=m[2].replace(/^["']|["']$/g,'');}}
loadEnv();
function json(res,status,data){res.writeHead(status,{'content-type':'application/json; charset=utf-8','cache-control':'no-store'});res.end(JSON.stringify(data));}
async function body(req,limit=2*1024*1024){let raw='';for await(const chunk of req){raw+=chunk;if(Buffer.byteLength(raw)>limit){const e=new Error('Corpo da solicitação excede o limite.');e.statusCode=413;throw e;}}try{return raw?JSON.parse(raw):{};}catch{const e=new Error('JSON inválido no corpo da solicitação.');e.statusCode=400;throw e;}}
function requireEnv(keys){const missing=keys.filter(k=>!process.env[k]);if(missing.length){const e=new Error('Configure no arquivo .env: '+missing.join(', '));e.statusCode=503;throw e;}}
function projectFile(relative){if(typeof relative!=='string'||!relative.trim())throw new Error('Informe um caminho de arquivo válido.');const full=path.resolve(ROOT,relative);if(!full.startsWith(ROOT+path.sep))throw new Error('Caminho fora da pasta do projeto.');const real=fs.realpathSync(full);if(!real.startsWith(fs.realpathSync(ROOT)+path.sep))throw new Error('O arquivo aponta para fora da pasta do projeto.');return real;}
function ffmpegAvailable(){const bin=process.env.FFMPEG_PATH||'ffmpeg';const result=spawnSync(bin,['-version'],{stdio:'ignore',timeout:3000});return !result.error&&result.status===0;}
async function aiGenerate(input){
 requireEnv(['AI_BASE_URL','AI_API_KEY','AI_MODEL']);
 const base=process.env.AI_BASE_URL.replace(/\/+$/,'');
 const response=await fetch(base+'/chat/completions',{method:'POST',headers:{authorization:'Bearer '+process.env.AI_API_KEY,'content-type':'application/json'},body:JSON.stringify({model:process.env.AI_MODEL,temperature:0.8,response_format:{type:'json_object'},messages:[{role:'system',content:'Você é diretor criativo e roteirista. Gere conteúdo original, não copie referências, não invente fatos verificáveis. Retorne JSON válido com title, logline, audience, duration_seconds, scenes (array com duration_seconds, visual, narration, image_prompt), caption, hashtags e fact_check_notes.'},{role:'user',content:JSON.stringify(input)}]}),signal:AbortSignal.timeout(90000)});
 const data=await response.json();if(!response.ok)throw new Error(data.error?.message||'Falha no provedor de IA: HTTP '+response.status);
 const content=data.choices?.[0]?.message?.content;if(!content)throw new Error('O provedor não retornou conteúdo.');
 return JSON.parse(content);
}
async function cloudflareImage(prompt){
 requireEnv(['CLOUDFLARE_ACCOUNT_ID','CLOUDFLARE_API_TOKEN']);
 const model=process.env.MEDIA_MODEL||'@cf/black-forest-labs/flux-1-schnell';
 const endpoint='https://api.cloudflare.com/client/v4/accounts/'+encodeURIComponent(process.env.CLOUDFLARE_ACCOUNT_ID)+'/ai/run/'+encodeURIComponent(model).replace(/%2F/g,'/');
 const response=await fetch(endpoint,{method:'POST',headers:{authorization:'Bearer '+process.env.CLOUDFLARE_API_TOKEN,'content-type':'application/json'},body:JSON.stringify({prompt,steps:4}),signal:AbortSignal.timeout(120000)});
 if(!response.ok){const detail=(await response.text()).slice(0,1000);throw new Error('Cloudflare Workers AI respondeu HTTP '+response.status+': '+detail);}
 const contentType=response.headers.get('content-type')||'';
 let bytes;
 if(contentType.includes('application/json')){
  const data=await response.json();
  const encoded=data.result?.image||data.image;
  if(typeof encoded!=='string')throw new Error('Cloudflare não retornou uma imagem reconhecível.');
  bytes=Buffer.from(encoded.replace(/^data:image\/[^;]+;base64,/i,''),'base64');
 }else bytes=Buffer.from(await response.arrayBuffer());
 if(!bytes.length||bytes.length>15*1024*1024)throw new Error('A imagem retornada está vazia ou excede 15 MB.');
 const isPng=bytes.length>8&&bytes.subarray(0,8).equals(Buffer.from([137,80,78,71,13,10,26,10]));
 const isJpeg=bytes.length>3&&bytes[0]===0xff&&bytes[1]===0xd8&&bytes[2]===0xff;
 if(!isPng&&!isJpeg)throw new Error('A resposta da Cloudflare não parece ser PNG ou JPEG válido.');
 const dir=path.join(ROOT,'assets','generated');
 fs.mkdirSync(dir,{recursive:true});
 if(fs.lstatSync(dir).isSymbolicLink())throw new Error('A pasta assets/generated não pode ser um link simbólico.');
 const filename='cloudflare-'+Date.now()+'-'+crypto.randomUUID()+(isPng?'.png':'.jpg');
 const absolute=path.join(dir,filename);
 fs.writeFileSync(absolute,bytes,{flag:'wx'});
 return {provider:'Cloudflare Workers AI',model,file:path.relative(ROOT,absolute).replace(/\\/g,'/'),bytes:bytes.length,mimeType:isPng?'image/png':'image/jpeg'};
}
async function mediaGenerate(kind,prompt){
 if(process.env.MEDIA_PROVIDER==='cloudflare-workers-ai'){
  if(kind==='video'){const e=new Error('Cloudflare Workers AI está configurado para gerar imagens, não vídeos. A geração de vídeo precisa de outro provedor.');e.statusCode=501;throw e;}
  return cloudflareImage(prompt);
 }
 requireEnv(['MEDIA_API_URL','MEDIA_API_KEY']);
 const endpoint=process.env.MEDIA_API_URL.replace(/\/+$/,'')+'/'+(kind==='video'?'videos/generations':'images/generations');
 const response=await fetch(endpoint,{method:'POST',headers:{authorization:'Bearer '+process.env.MEDIA_API_KEY,'content-type':'application/json'},body:JSON.stringify({prompt,model:process.env.MEDIA_MODEL||undefined}),signal:AbortSignal.timeout(90000)});
 const data=await response.json();if(!response.ok)throw new Error(data.error?.message||'Falha no provedor de mídia: HTTP '+response.status);
 return data;
}
function runFfmpeg(args){return new Promise((resolve,reject)=>{const child=spawn(process.env.FFMPEG_PATH||'ffmpeg',args,{stdio:['ignore','ignore','pipe']});let err='';child.stderr.on('data',d=>err+=d);child.on('error',reject);child.on('close',code=>code===0?resolve():reject(new Error('FFmpeg falhou: '+err.slice(-1200))));});}
async function renderVideo({scenes,output='renders/avh-render.mp4',voiceover}){
 if(!Array.isArray(scenes)||!scenes.length||scenes.length>30)throw new Error('Informe de 1 a 30 cenas.');
 const renders=path.join(ROOT,'renders');if(fs.existsSync(renders)&&fs.lstatSync(renders).isSymbolicLink())throw new Error('A pasta renders não pode ser um link simbólico.');
 fs.mkdirSync(renders,{recursive:true});const realRenders=fs.realpathSync(renders);
 const out=path.resolve(ROOT,output);if(!out.startsWith(renders+path.sep)||!path.dirname(out).startsWith(renders))throw new Error('Destino de renderização inválido.');
 const list=path.join(realRenders,'concat-'+Date.now()+'.txt');
 const lines=[];
 for(const scene of scenes){let p;try{p=projectFile(scene.file);}catch{throw new Error('Arquivo de cena não encontrado ou fora do projeto: '+scene.file);}const duration=Math.max(1,Math.min(30,Number(scene.duration_seconds)||5));if(/[\\r\\n]/.test(p))throw new Error('Caminho de cena inválido.');const escaped=p.replace(/\\/g,'/').replace(/'/g,"'\\''");lines.push("file '"+escaped+"'","duration "+duration);}
 lines.push(lines[lines.length-2]);fs.writeFileSync(list,lines.join('\n'));
 try{const args=['-y','-f','concat','-safe','0','-i',list];if(voiceover){let v;try{v=projectFile(voiceover);}catch{throw new Error('Narração não encontrada ou fora do projeto.');}args.push('-i',v,'-map','0:v:0','-map','1:a:0','-shortest');}args.push('-vf','scale=1080:1920:force_original_aspect_ratio=decrease,pad=1080:1920:(ow-iw)/2:(oh-ih)/2,format=yuv420p','-r','30','-c:v','libx264','-preset','veryfast','-crf','23','-movflags','+faststart',out);await runFfmpeg(args);return {file:path.relative(ROOT,out),bytes:fs.statSync(out).size};}finally{fs.rmSync(list,{force:true});}
}
async function youtubeUpload({file,title,description='',privacy='private'}){
 requireEnv(['YOUTUBE_ACCESS_TOKEN']);
 const p=projectFile(file);
 const size=fs.statSync(p).size;const meta={snippet:{title:String(title||'Vídeo novo').slice(0,100),description:String(description).slice(0,5000),categoryId:'22'},status:{privacyStatus:['private','unlisted','public'].includes(privacy)?privacy:'private'}};
 const init=await fetch('https://www.googleapis.com/upload/youtube/v3/videos?uploadType=resumable&part=snippet,status',{method:'POST',headers:{authorization:'Bearer '+process.env.YOUTUBE_ACCESS_TOKEN,'content-type':'application/json; charset=UTF-8','x-upload-content-length':String(size),'x-upload-content-type':'video/mp4'},body:JSON.stringify(meta)});
 if(!init.ok)throw new Error('YouTube não iniciou o upload: HTTP '+init.status+' '+(await init.text()).slice(0,500));
 const location=init.headers.get('location');if(!location||!location.startsWith('https://www.googleapis.com/'))throw new Error('YouTube não retornou uma URL de upload válida.');
 const upload=await fetch(location,{method:'PUT',headers:{authorization:'Bearer '+process.env.YOUTUBE_ACCESS_TOKEN,'content-type':'video/mp4','content-length':String(size)},body:fs.readFileSync(p)});
 const data=await upload.json();if(!upload.ok)throw new Error('Upload YouTube falhou: '+JSON.stringify(data).slice(0,700));return {platform:'youtube',videoId:data.id,url:'https://youtube.com/watch?v='+data.id,privacy};
}
async function tiktokDraft({file}){
 requireEnv(['TIKTOK_ACCESS_TOKEN']);
 const p=projectFile(file);
 const size=fs.statSync(p).size,chunk=Math.min(size,10*1024*1024),count=Math.ceil(size/chunk);
 const init=await fetch('https://open.tiktokapis.com/v2/post/publish/inbox/video/init/',{method:'POST',headers:{authorization:'Bearer '+process.env.TIKTOK_ACCESS_TOKEN,'content-type':'application/json; charset=UTF-8'},body:JSON.stringify({source_info:{source:'FILE_UPLOAD',video_size:size,chunk_size:chunk,total_chunk_count:count}})});
 const data=await init.json();if(!init.ok||data.error?.code!=='ok')throw new Error('TikTok não iniciou o envio: '+JSON.stringify(data.error||data).slice(0,700));
 const uploadUrl=data.data?.upload_url;if(!uploadUrl||!uploadUrl.startsWith('https://'))throw new Error('TikTok não retornou uma URL HTTPS de envio válida.');
 const fd=fs.openSync(p,'r');try{for(let i=0;i<count;i++){const length=Math.min(chunk,size-i*chunk),buffer=Buffer.alloc(length);fs.readSync(fd,buffer,0,length,i*chunk);const response=await fetch(uploadUrl,{method:'PUT',headers:{'content-type':'video/mp4','content-length':String(length),'content-range':'bytes '+(i*chunk)+'-'+(i*chunk+length-1)+'/'+size},body:buffer});if(!response.ok)throw new Error('Falha no envio do bloco '+(i+1)+': HTTP '+response.status);}}finally{fs.closeSync(fd);}
 return {platform:'tiktok',publishId:data.data?.publish_id,status:'uploaded_to_inbox',message:'Enviado como rascunho para finalizar no TikTok.'};
}
async function handle(req,res,url){
 const cloudflareConfigured=!!(process.env.CLOUDFLARE_ACCOUNT_ID&&process.env.CLOUDFLARE_API_TOKEN);
 const mediaConfigured=process.env.MEDIA_PROVIDER==='cloudflare-workers-ai'?cloudflareConfigured:!!(process.env.MEDIA_API_URL&&process.env.MEDIA_API_KEY);
 if(req.method==='GET'&&url.pathname==='/api/integrations/status')return json(res,200,{ai:!!(process.env.AI_BASE_URL&&process.env.AI_API_KEY&&process.env.AI_MODEL),media:mediaConfigured,mediaProvider:process.env.MEDIA_PROVIDER==='cloudflare-workers-ai'?'cloudflare-workers-ai':(process.env.MEDIA_API_URL?'generic':'none'),youtube:!!process.env.YOUTUBE_ACCESS_TOKEN,tiktok:!!process.env.TIKTOK_ACCESS_TOKEN,ffmpeg:ffmpegAvailable()});
 if(req.method==='POST'&&url.pathname==='/api/ai/script'){const input=await body(req);if(!input||typeof input!=='object'||Array.isArray(input))return json(res,400,{error:'Envie um objeto JSON.'});if(typeof input.topic!=='string'||!input.topic.trim()||input.topic.length>300)return json(res,400,{error:'Informe um tema com até 300 caracteres.'});return json(res,200,{ok:true,script:await aiGenerate(input)});}
 if(req.method==='POST'&&url.pathname==='/api/media/generate'){const input=await body(req);if(!['image','video'].includes(input.kind))return json(res,400,{error:'kind deve ser image ou video'});if(typeof input.prompt!=='string'||!input.prompt.trim()||input.prompt.length>6000)return json(res,400,{error:'Prompt obrigatório, com até 6000 caracteres.'});return json(res,200,{ok:true,result:await mediaGenerate(input.kind,input.prompt.trim())});}
 if(req.method==='POST'&&url.pathname==='/api/render'){const input=await body(req);return json(res,200,{ok:true,...await renderVideo(input)});}
 if(req.method==='POST'&&url.pathname==='/api/publish/youtube'){const input=await body(req);if(!input.confirm)return json(res,400,{error:'Confirme explicitamente o envio.'});return json(res,200,{ok:true,...await youtubeUpload(input)});}
 if(req.method==='POST'&&url.pathname==='/api/publish/tiktok-draft'){const input=await body(req);if(!input.confirm)return json(res,400,{error:'Confirme explicitamente o envio.'});return json(res,200,{ok:true,...await tiktokDraft(input)});}
 return false;
}
module.exports={handle};
