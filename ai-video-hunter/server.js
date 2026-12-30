const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const { parseRss } = require('./trend-parser');
const integrations = require('./integrations');

const ROOT = __dirname;
const PORT = Number(process.env.PORT || 8787);
const CACHE_MS = 10 * 60 * 1000;
let trendsCache = { at: 0, geo: '', items: [] };
const types = { '.html':'text/html; charset=utf-8', '.css':'text/css; charset=utf-8', '.js':'text/javascript; charset=utf-8', '.json':'application/json; charset=utf-8', '.md':'text/markdown; charset=utf-8' };

async function trends(geo) {
  if(trendsCache.geo===geo && Date.now()-trendsCache.at<CACHE_MS) {
    return {items:trendsCache.items,updatedAt:new Date(trendsCache.at).toISOString(),stale:false};
  }
  const url='https://trends.google.com/trending/rss?geo='+encodeURIComponent(geo);
  try {
    const response=await fetch(url,{headers:{'user-agent':'AI-Video-Hunter/0.6 (trend discovery; RSS client)','accept':'application/rss+xml, application/xml, text/xml'},signal:AbortSignal.timeout(12000)});
    if(!response.ok) throw new Error('A fonte de tendências respondeu HTTP '+response.status);
    const xml=await response.text();
    const items=parseRss(xml);
    if(!items.length) throw new Error('A fonte respondeu, mas não foi possível interpretar os itens RSS.');
    trendsCache={at:Date.now(),geo,items};
    return {items,updatedAt:new Date(trendsCache.at).toISOString(),stale:false};
  } catch(error) {
    if(trendsCache.geo===geo && trendsCache.items.length) return {items:trendsCache.items,updatedAt:new Date(trendsCache.at).toISOString(),stale:true};
    throw error;
  }
}
function send(res,status,data) {
  res.writeHead(status,{'content-type':'application/json; charset=utf-8','cache-control':'no-store','x-content-type-options':'nosniff'});
  res.end(JSON.stringify(data));
}
const server=http.createServer(async(req,res)=>{
  const url=new URL(req.url,'http://localhost');
  const origin=req.headers.origin;
  if(origin){try{if(new URL(origin).host!==req.headers.host)return send(res,403,{error:'Origem não autorizada para este servidor local.'});}catch{return send(res,403,{error:'Origem inválida.'});}}
  try { const handled=await integrations.handle(req,res,url); if(handled!==false)return; } catch(error) { return send(res,error.statusCode||502,{error:'Falha na integração.',detail:error.message}); }
  if(req.method==='GET' && url.pathname==='/api/health') return send(res,200,{ok:true,service:'AI Video Hunter API',version:'0.10'});
  if(req.method==='GET' && url.pathname==='/api/trends') {
    const geo=(url.searchParams.get('geo')||'BR').toUpperCase();
    if(!/^[A-Z]{2}$/.test(geo)) return send(res,400,{error:'Use um código de país de duas letras, por exemplo BR.'});
    try { const result=await trends(geo); return send(res,200,{geo,source:'Google Trends RSS',updatedAt:result.updatedAt,stale:result.stale,items:result.items}); }
    catch(error) { return send(res,502,{error:'Não foi possível consultar o feed de tendências agora.',detail:error.message}); }
  }
  if(req.method!=='GET' && req.method!=='HEAD') return send(res,405,{error:'Método não permitido.'});
  let pathname=decodeURIComponent(url.pathname==='/'?'/index.html':url.pathname);
  const file=path.resolve(ROOT,'.'+pathname);
  if(!file.startsWith(ROOT+path.sep)) return send(res,403,{error:'Acesso negado.'});
  fs.readFile(file,(error,body)=>{
    if(error) return send(res,404,{error:'Arquivo não encontrado.'});
    res.writeHead(200,{'content-type':types[path.extname(file)]||'application/octet-stream','x-content-type-options':'nosniff'});
    res.end(req.method==='HEAD'?undefined:body);
  });
});
server.listen(PORT,'127.0.0.1',()=>console.log('AI Video Hunter em http://127.0.0.1:'+PORT));
