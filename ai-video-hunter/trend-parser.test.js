const test=require('node:test');
const assert=require('node:assert/strict');
const {decodeXml,parseRss}=require('./trend-parser');

test('decodes XML entities, numeric entities and CDATA',()=>{
  assert.equal(decodeXml('<![CDATA[Rock & Roll]]> &amp; &#233; &#x1F600;'),'Rock & Roll & é 😀');
});
test('does not crash on invalid numeric entities',()=>{
  assert.equal(decodeXml('&#999999999; &#xD800;'),'� �');
});
test('parses namespaced RSS items and preserves metadata',()=>{
  const xml='<rss><channel><item><title><![CDATA[Vídeo & criatividade]]></title><link>https://example.com/trend</link><guid>trend-1</guid><pubDate>Tue, 30 Dec 2026 10:00:00 GMT</pubDate><ht:approx_traffic>20K+</ht:approx_traffic></item></channel></rss>';
  const items=parseRss(xml);
  assert.equal(items.length,1);
  assert.equal(items[0].title,'Vídeo & criatividade');
  assert.equal(items[0].id,'trend-1');
  assert.equal(items[0].traffic,'20K+');
});
test('ignores incomplete and unsafe-link entries',()=>{
  const xml='<rss><item><title>Sem link</title></item><item><title>Link inválido</title><link>javascript:alert(1)</link></item><item><title>Válido</title><link>https://example.com</link></item></rss>';
  assert.deepEqual(parseRss(xml).map(x=>x.title),['Válido']);
});
test('returns at most 25 records and handles empty input',()=>{
  assert.deepEqual(parseRss(''),[]);
  const xml='<rss>'+Array.from({length:30},(_,i)=>'<item><title>T'+i+'</title><link>https://example.com/'+i+'</link></item>').join('')+'</rss>';
  assert.equal(parseRss(xml).length,25);
});
