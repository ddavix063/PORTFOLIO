const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');

const ROOT = __dirname;
const PORT = Number(process.env.PORT || 8787);
const CACHE_MS = 10 * 60 * 1000;
let trendsCache = { at: 0, geo: '', items: [] };
const types = { '.html':'text/html; charset=utf-8', '.css':'text/css; charset=utf-8', '.js':'text/javascript; charset=utf-8', '.json':'application/json; charset=utf-8', '.md':'text/markdown; charset=utf-8' };

function decodeXml(value='') {
  return value.replace(/<!\[CDATA\[([\s\S]*?)\]\]>/g, '$1')
    .replace(/&amp;/g,'&').replace(/&quot;/g,'"').replace(/&#39;|&apos;/g,"'")
    .replace(/&lt;/g,'<').replace(/&gt;/g,'>').replace(/&#(\d+);/g,(_,n)=>String.fromCodePoint(Number(n)));
}
function tag(xml, name) {
  const match = xml.match(new RegExp('<(?:[\\w-]+:)?'+name+'(?:\\s[^>]*)?>([\\s\\S]*?)<\\/(?:[\\w-]+:)?'+name+'\\s*>','i'));
  return match ? decodeXml(match[1].trim()) : '';
}
function parseRss(xml) {
  return [...xml.matchAll(/<item(?:\s[^>]*)?>([\s\S]*?)<\/item>/gi)].map((m,index)=>{
    const item=m[1];
    return { id: tag(item,'guid') || tag(item,'link') || String(index), title: tag(item,'title'), link: tag(item,'link'), publishedAt: tag(item,'pubDate'), traffic: tag(item,'approx_traffic'), source:'Google Trends RSS' };
  }).filter(x=>x.title && x.link).slice(0,25);
}
async function trends(geo) {
  if (trendsCache.geo===geo && Date.now()-trendsCache.at<CACHE_MS) return trendsCache.items;
  const url='https://trends.google.com/trending/rss?geo='+encodeURIComponent(geo);
  const response=await fetch(url,{headers:{'user-agent':'AI-Video-Hunter/0.3 (trend discovery; RSS client)','accept':'application/rss+xml, application/xml, text/xml'} ,signal:AbortSignal.timeout(12000)});
  if(!response.ok) throw new Error('A fonte de tendências respondeu HTTP '+response.status);
  const xml=await response.text();
  const items=parseRss(xml);
  if(!items.length) throw new Error('A fonte respondeu, mas não foi possível interpretar os itens RSS.');
  trendsCache={at:Date.now(),geo,items};
  return items;
}
function send(res,status,data) {
  res.writeHead(status,{'content-type':'application/json; charset=utf-8','cache-control':'no-store','x-content-type-options':'nosniff'});
  res.end(JSON.stringify(data));
}
const server=http.createServer(async(req,res)=>{
  const url=new URL(req.url,'http://localhost');
  if(req.method==='GET' && url.pathname==='/api/health') return send(res,200,{ok:true,service:'AI Video Hunter API',version:'0.3'});
  if(req.method==='GET' && url.pathname==='/api/trends') {
    const geo=(url.searchParams.get('geo')||'BR').toUpperCase();
    if(!/^[A-Z]{2}$/.test(geo)) return send(res,400,{error:'Use um código de país de duas letras, por exemplo BR.'});
    try { return send(res,200,{geo,source:'Google Trends RSS',updatedAt:new Date().toISOString(),items:await trends(geo)}); }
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
