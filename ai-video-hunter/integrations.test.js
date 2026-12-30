const test=require('node:test');
const assert=require('node:assert/strict');
const {handle}=require('./integrations');
function response(){return {status:0,headers:{},body:'',writeHead(status,headers){this.status=status;this.headers=headers;},end(body){this.body=body||'';}};}
test('integration status never exposes credentials',async()=>{const res=response();const handled=await handle({method:'GET'},res,new URL('http://localhost/api/integrations/status'));assert.equal(res.status,200);assert.equal(res.status,200);const data=JSON.parse(res.body);assert.ok(['ai','media','youtube','tiktok','ffmpeg'].every(k=>typeof data[k]==='boolean'));assert.equal(JSON.stringify(data).includes('TOKEN'),false);});
test('unknown integration routes are not intercepted',async()=>{const res=response();assert.equal(await handle({method:'GET'},res,new URL('http://localhost/api/unknown')),false);});
