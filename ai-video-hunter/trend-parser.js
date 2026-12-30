function decodeXml(value='') {
  return String(value)
    .replace(/<!\[CDATA\[([\s\S]*?)\]\]>/g, '$1')
    .replace(/&amp;/g,'&').replace(/&quot;/g,'"').replace(/&#39;|&apos;/g,"'")
    .replace(/&lt;/g,'<').replace(/&gt;/g,'>')
    .replace(/&#(\d+);/g,(_,n)=>{const code=Number(n);return code>0&&code<=0x10ffff&&!(code>=0xd800&&code<=0xdfff)?String.fromCodePoint(code):'�';})
    .replace(/&#x([\da-f]+);/gi,(_,n)=>{const code=parseInt(n,16);return code>0&&code<=0x10ffff&&!(code>=0xd800&&code<=0xdfff)?String.fromCodePoint(code):'�';});
}
function tag(xml,name) {
  const safeName=name.replace(/[^a-z0-9_-]/gi,'');
  const match=xml.match(new RegExp('<(?:[\\w-]+:)?'+safeName+'(?:\\s[^>]*)?>([\\s\\S]*?)<\\/(?:[\\w-]+:)?'+safeName+'\\s*>','i'));
  return match?decodeXml(match[1].trim()):'';
}
function parseRss(xml) {
  if(typeof xml!=='string'||!xml.trim()) return [];
  return [...xml.matchAll(/<(?:[\w-]+:)?item(?:\s[^>]*)?>([\s\S]*?)<\/(?:[\w-]+:)?item\s*>/gi)].map((m,index)=>{
    const item=m[1],link=tag(item,'link');
    return {id:tag(item,'guid')||link||String(index),title:tag(item,'title'),link,publishedAt:tag(item,'pubDate'),traffic:tag(item,'approx_traffic'),source:'Google Trends RSS'};
  }).filter(x=>x.title&&/^https?:\/\//i.test(x.link)).slice(0,25);
}
module.exports={decodeXml,parseRss};
