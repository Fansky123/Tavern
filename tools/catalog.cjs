/** Update the existing Chinese catalog using a local HearthstoneJSON cards.json.
 * Add --art for illustrations. Use --art-only to fetch the bundled index's portraits.
 * No game log is read.
 */
const fs=require('node:fs'),path=require('node:path');
const dir=path.join(__dirname,'../desktop'),gallery=path.join(dir,'Art');
const artOnly=process.argv[2]==='--art-only';
if(!process.argv[2])throw Error('Usage: node tools/catalog.cjs --art-only | cards.json [--art]');
const cards=artOnly?[]:JSON.parse(fs.readFileSync(process.argv[2],'utf8'));
const db=Object.fromEntries(cards.map(c=>[c.dbfId,c]));
const index=JSON.parse(fs.readFileSync(path.join(dir,'cards.json'),'utf8'));
const art=new Set(artOnly?require('./portraits.json'):[]);
for (const c of cards) {
 const pool=!!(c.isBattlegroundsPoolMinion||c.isBattlegroundsPoolSpell);
 if(!c.name||(!pool&&!index[c.id])) continue;
 const ref=db[c.battlegroundsNormalDbfId];
 const card=index[c.id]||{Name:c.name,Text:(c.text||'').replace(/<.*?>|\[x\]/g,'').trim(),Golden:false,Type:c.type,Tier:c.techLevel||0,Race:c.race||''};
 card.Golden=!!(ref||c.onlyGoldInGuide||(!pool&&card.Golden&&!c.battlegroundsPremiumDbfId));
 card.Attack=c.attack??null; card.Health=c.health??null;
 card.Cost=c.type==='MINION'?3:c.cost??null;
 card.Races=c.races?.join('/')||c.race||'';
 card.Pool=pool;
 card.Art=ref?.id||c.id.replace(/_SKIN_.+$/,'');
 card.Artist=c.artist||ref?.artist||'';
 const skill=db[c.heroPowerDbfId];
 if(skill)card.Power=skill.name+'  '+(skill.text||'').replace(/<.*?>|\[x\]/g,'').replace(/\s+/g,' ').trim();
 index[c.id]=card;
 if(pool||(c.type==='HERO'&&!c.id.includes('_SKIN_')&&!c.id.endsWith('_PH'))||
     c.battlegroundsTimewarpCard||c.id==='TB_BaconShop_Triples_01'||c.id==='BG36_520t'||c.id==='TB_BaconShop_HERO_PH'||c.id==='TB_BaconShop_HERO_KelThuzad')
   art.add(card.Art);
}
if(!artOnly)fs.writeFileSync(path.join(dir,'cards.json'),JSON.stringify(index));
console.log(Object.keys(index).length,'cards',Object.values(index).filter(x=>x.Pool).length,'pool',art.size,'portraits');
if(!artOnly&&!process.argv.includes('--art'))process.exit(0);
if(!artOnly&&fs.existsSync(path.join(__dirname,'historic-art.json')))
 for(const id of require('./historic-art.json'))if(index[id])art.add(index[id].Art);
if(!artOnly)fs.writeFileSync(path.join(__dirname,'portraits.json'),JSON.stringify([...art].sort())+'\n');
fs.mkdirSync(gallery,{recursive:true});
const missing=[],queue=[...art].filter(x=>/^[A-Za-z0-9_]+$/.test(x)&&!fs.existsSync(path.join(gallery,x+'.jpg')));
async function download(){
 while(queue.length){
  const code=queue.shift();
  try {
   const res=await fetch('https://art.hearthstonejson.com/v1/256x/'+code+'.jpg',{signal:AbortSignal.timeout(12000)});
   if(!res.ok||res.headers.get('content-type')!=='image/jpeg')throw Error(res.statusText);
   const data=Buffer.from(await res.arrayBuffer());
   if(data.length<1024||data.length>1048576||data[0]!==255||data[1]!==216)throw Error('bad image');
   fs.writeFileSync(path.join(gallery,code+'.jpg'),data);
  }catch(e){if(missing.length<3)console.warn(code,e.message,e.cause?.code);missing.push(code);if(missing.length>=10&&queue.length>art.size-20)queue.length=0;}
  await new Promise(resolve=>setTimeout(resolve,100));
 }
}
Promise.all(Array.from({length:5},download)).then(()=>console.log('gallery',fs.readdirSync(gallery).length,'missing',missing.length,missing.slice(0,10)));
