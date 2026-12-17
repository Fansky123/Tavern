const $=q=>document.querySelector(q),all=q=>[...document.querySelectorAll(q)];
const nav={
 home:['运营概览','运营','M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z'],
 users:['用户管理','运营','M2 21v-2a6 6 0 0 1 6-6h2a6 6 0 0 1 6 6v2 M9 3a4 4 0 1 1 0 8a4 4 0 1 1 0-8 M16 4a4 4 0 0 1 0 7 M18 14q4 1 4 7'],
 orders:['会员订单','运营','M5 3h14v18l-3-2-4 2-4-2-3 2z M9 8h6 M9 12h5'],
 ai:['AI 设置','服务设置','M12 3l2.5 7.5L22 13l-7.5 2.5L12 23l-2.5-7.5L2 13l7.5-2.5z M4 2v5M1.5 4.5h5M20 2v5M17.5 4.5h5'],
 payment:['支付设置','服务设置','M3 6h18v14H3z M3 11h18 M7 16h3 M5 6V4h14v2'],
 usage:['调用记录','记录','M3 4v16h18 M7 16v-5M12 16V5M17 16V8'],
 log:['操作日志','记录','M3 10a9 9 0 1 1 2 8 M3 4v6h6 M12 7v5l4 2']
};
const esc=x=>String(x??'').replace(/[&<>"']/g,k=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[k]));
const tiers={free:'免费用户',standard:'普通会员',premium:'高级会员'},date=v=>v?new Date(v*1000).toLocaleString('sv-SE',{timeZone:'Asia/Shanghai'}).slice(0,16):'—';
const yuan=x=>'¥'+(x/100).toFixed(2);
const pill=(s,c='')=>'<span class="pill '+c+'">'+esc(s)+'</span>';
const tier=t=>pill(tiers[t]||'未知',t==='premium'?'gold':t==='standard'?'green':'');
const image=id=>'<img src="'+id+'.png" alt="">';
const button=(text,action,style='')=>'<button type="button" class="'+style+'" data-act="'+action+'">'+text+'</button>';
const check=(id,name,on)=>'<label class="check"><input type="checkbox" name="'+id+'" '+(on?'checked':'')+'>'+name+'</label>';
const field=(name,label,value='',opts='')=>'<label>'+label+'<input name="'+name+'" value="'+esc(value)+'" '+opts+'></label>';
const password=(name,label)=>field(name,label,'','type="password" required minlength="10" maxlength="72" autocomplete="new-password"');
const options=(values,current)=>Object.entries(values).map(([id,label])=>'<option value="'+id+'" '+(id===current?'selected':'')+'>'+esc(label)+'</option>').join('');
const dialog=$('#modal'),main=$('#content');
let page='home',query={},version=0,items=[],flash,loaded=false;
function toast(text){
 const el=$('#toast');el.hidden=false;el.textContent=text;clearTimeout(flash);flash=setTimeout(()=>el.hidden=true,3800);
}
function signOut(){
 loaded=false;version++;dialog.close();$('#signin').hidden=false;$('#app').hidden=true;main.innerHTML='';$('#login').elements.password.value='';$('#login').elements.password.focus();
}
async function api(path,body,method=body?'POST':'GET'){
 const res=await fetch('/api/admin/'+path,{method,headers:{'X-Tavern':'admin','Content-Type':'application/json'},body:body?JSON.stringify(body):undefined,cache:'no-store'});
 const data=await res.json().catch(()=>({}));
 if(!res.ok){if(res.status===401&&path!=='login')signOut();throw Error(data.error||'请求未完成，请稍后重试')}
 return data;
}
function init(){
 $('#nav').innerHTML=Object.entries(nav).map(([id,[title,group,d]],i)=>((i===3||i===5)?'<span class="group">'+group+'</span>':'')+'<a href="#'+id+'"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="'+d+'"/></svg>'+title+'</a>').join('');
}
async function auth(){
 try{
  const who=await api('session');if(!who.SignedIn){signOut();return}
  $('#operator').textContent=who.Name;loaded=true;$('#signin').hidden=true;$('#app').hidden=false;await go();
 }catch{signOut()}
}
$('#login').onsubmit=async e=>{
 e.preventDefault();const f=e.target,btn=f.querySelector('button'),error=f.querySelector('.error');
 error.textContent='';btn.disabled=true;
 try{await api('login',{Name:f.elements.name.value,Password:f.elements.password.value});f.reset();await auth()}catch(e){error.textContent=e.message}
 finally{btn.disabled=false}
};
function overview(s){
 const cards=[['用户总数',s.Users,'停用 '+s.Blocked+' 人'],['有效会员',s.Standard+s.Premium,'普通 '+s.Standard+' 人　高级 '+s.Premium+' 人'],['今日调用',s.Requests,'失败 '+s.Failed+' 次'],['今日实收',yuan(s.Gross),'已支付 '+s.Paid+' 笔']];
 return '<div class="banner"><h2>酒馆运营台</h2><p>平台 AI '+(s.AI?'已启用':'未开启')+'　 /　'+(s.Pay?'收款已开启':'收款已关闭')+'</p>'+button('管理用户','to-users')+'</div>'+
 '<div class="metrics">'+cards.map(([label,n,sub])=>'<div><span>'+label+'</span><strong>'+n+'</strong><small>'+sub+'</small></div>').join('')+'</div>'+
 '<div class="twocol"><div class="panel"><div class="title-row"><h2>会员模型</h2>'+button('AI 设置 ›','to-ai','link')+'</div>'+
 ['Standard','Premium'].map((k,i)=>'<div class="row"><div class="details">'+image(i?'tier':'compass')+'<div><b>'+tiers[k.toLowerCase()]+'</b><code>'+esc(s[k+'Model'])+'</code></div></div><small>'+s[k]+' 人</small></div>').join('')+'</div>'+
 '<div class="panel"><div class="title-row"><h2>服务状态</h2>'+button('支付设置 ›','to-payment','link')+'</div>'+
 '<div class="row"><div class="details">'+image('compass')+'<div><b>平台 AI</b><small>会员专属教练</small></div></div>'+pill(s.AI?'已启用':'已关闭',s.AI?'green':'')+'</div>'+
 '<div class="row"><div class="details">'+image('coin')+'<div><b>易支付</b><small>支付宝与微信支付</small></div></div>'+pill(s.Pay?'收款中':'未开启',s.Pay?'green':'')+'</div></div></div>';
}
const headers={users:['用户','会员等级','到期时间','最近登录','账号状态','操作'],orders:['订单编号 / 用户','会员套餐','实付金额','渠道','状态','下单时间','支付流水号'],usage:['时间','用户','等级','模型','耗时','结果'],log:['时间','操作人','操作','详情']};
function list(d){
 items=d.Items;
 const users=page==='users',orders=page==='orders';
 const filter=users?'<select name="tier" aria-label="等级">'+options({'':'全部用户',...tiers,blocked:'已停用'},query.tier)+'</select>':orders?'<select name="status" aria-label="状态">'+options({'':'全部订单',paid:'已支付',pending:'待支付'},query.status)+'</select>':'';
 const table=items.map((x,i)=>{
 let row=[];
 if(users)row=[esc(x.Name)+'<small>#'+x.ID+'　注册于 '+date(x.Created)+'</small>',tier(x.Tier),date(x.Until)+(x.Premium&&x.Standard>x.Premium&&x.Tier==='premium'?'<small>普通续至 '+date(x.Standard)+'</small>':''),date(x.LastLogin),x.Blocked?pill('已停用','red'):pill('正常','green'),button('管理','user-'+i)];
 if(orders)row=['<code>'+esc(x.ID)+'</code><small>'+esc(x.Name)+'</small>',tiers[x.Tier]+' · '+x.Days+' 天',yuan(x.Amount),x.Method==='alipay'?'支付宝':'微信',x.Paid?pill('已支付','green')+'<small>'+date(x.Paid)+'</small>':pill('待支付','gold'),date(x.Created),esc(x.Reference||'—')];
 if(page==='usage')row=[date(x.Created),esc(x.Name),tier(x.Tier),'<code>'+esc(x.Model)+'</code>',(x.Elapsed/1000).toFixed(2)+' 秒',x.Status===200?pill('成功','green'):x.Status===0?pill('未完成'):pill('失败 '+x.Status,'red')];
 if(page==='log')row=[date(x.Created),esc(x.Name),esc(x.Action),esc(x.Detail)||'—'];
 return '<tr>'+row.map((v,k)=>'<td data-label="'+headers[page][k]+'">'+v+'</td>').join('')+'</tr>';
 }).join('');
 const n=Number(query.page||1),pages=Math.max(1,Math.ceil(d.Total/20));
 return '<div class="bar"><form class="pair" id="search"><input aria-label="搜索" name="q" type="search" maxlength="60" placeholder="'+(orders?'账号、订单号或流水号':'搜索账号或编号')+'" value="'+esc(query.q)+'">'+filter+'<button>查询</button>'+button('重置','reset','link')+'</form>'+(users?button('＋ 新建用户','create','primary'):'<small>北京时间</small>')+'</div>'+
 '<div class="table"><table><thead><tr>'+headers[page].map(v=>'<th>'+v+'</th>').join('')+'</tr></thead><tbody>'+(table||'<tr><td class="empty" colspan="'+headers[page].length+'">'+(users?'暂无匹配用户，可创建账号或等待客户端注册。':'暂无匹配记录')+'</td></tr>')+
 '</tbody></table></div><div class="pages"><span>共 '+d.Total+' 条</span><div class="pair"><button data-act="prev" '+(n===1?'disabled':'')+'>上一页</button>'+n+' / '+pages+'<button data-act="next" '+(n>=pages?'disabled':'')+'>下一页</button></div></div>';
}
function keyFields(d){
 return '<div class="fields">'+field('Key',page==='ai'?'API 密钥':'商户密钥','','autocomplete="new-password" type="password" maxlength="4096" placeholder="'+(d.HasKey?'已加密保存，留空保留原值':'尚未配置')+'"')+
 '<div><small>密钥不会回显，变更服务地址或商户号需重填。</small>'+(d.HasKey?check('ClearKey','清除已保存的密钥',false):'')+'</div></div>';
}
function aiForm(d){
 const a=d.Value;
 return '<div class="panel"><div class="top"><div><h2>平台模型接口</h2><p class="help">由后台统一发起请求，客户端不接触平台密钥。</p></div>'+check('Enabled','启用 AI',a.Enabled)+'</div>'+
 '<div class="fields">'+field('Endpoint','服务地址',a.Endpoint,'required type="url"')+'<label>接口协议<select name="Protocol">'+options({responses:'Responses',chat:'Chat Completions'},a.Protocol)+'</select></label></div>'+keyFields(d)+'</div>'+
 '<div class="twocol">'+['Standard','Premium'].map((k,i)=>'<div class="panel"><div class="tierhead">'+image(i?'tier':'compass')+'<h2>'+tiers[k.toLowerCase()]+'</h2>'+button('测试连接','probe-'+k.toLowerCase())+'</div><div class="stack">'+field(k+'Model','模型 ID',a[k+'Model'],'required maxlength="128" spellcheck="false"')+
 field(k+'Limit','每日成功调用上限',a[k+'Limit'],'type="number" min="0" max="100000" required')+'</div><p class="help">按北京时间零点重置。填 0 不限次数。</p><p class="test-result" id="res-'+k.toLowerCase()+'"></p></div>').join('')+'</div><p class="sub">测试连接会使用已保存的配置发送一次模拟局面，可能产生模型费用。</p>';
}
function paymentForm(d){
 const p=d.Value;
 return '<div class="panel"><div class="top"><div><h2>易支付收银台</h2><p class="help">暂停后停止新订单，已创建订单仍会核验回调。</p></div>'+check('Enabled','开启收款',p.Enabled)+'</div>'+
 '<div class="fields">'+field('Gateway','易支付网关',p.Gateway,'type="url" placeholder="https://pay.example.com"')+field('Merchant','商户号 PID',p.Merchant,'inputmode="numeric" maxlength="24"')+'</div>'+keyFields(d)+
 '<div class="row"><div class="pair">'+check('Alipay','支付宝',p.Alipay)+check('Wxpay','微信支付',p.Wxpay)+'</div></div></div>'+
 '<div class="panel"><div class="top"><div><h2>会员定价</h2><p class="help">两档价格为空时不接受新订单。金额单位为人民币元。</p></div></div><div class="fields">'+['Standard','Premium'].map(k=>field(k+'Price',tiers[k.toLowerCase()]+'（元）',p[k+'Price']?(p[k+'Price']/100).toFixed(2):'','inputmode="decimal" placeholder="待定价"')).join('')+'</div><div class="fields">'+field('Days','每期天数',p.Days,'type="number" min="1" max="3650" required')+
 '<p class="help">同档购买自动续期。升级高级会员时保留剩余普通会员时间，高级到期后继续使用。</p></div></div>'+
 '<div class="notice">'+(d.Public?'请在商户侧核对该通知地址。':'当前仅本机可用。开通收款前，需要配置公网 HTTPS 回调地址。')+'<code>'+esc(d.Callback)+'</code></div>';
}
function setting(d){
 return '<form class="stack" id="settings" data-revision="'+d.Revision+'">'+(page==='ai'?aiForm(d):paymentForm(d))+
 '<div class="actions form-actions"><span class="error" role="alert"></span>'+button('放弃更改','refresh')+'<button type="submit" class="primary">保存设置</button></div></form>';
}
function modal(title,html,submit,confirm='确认'){
 dialog.innerHTML='<form class="stack"><h2>'+esc(title)+'</h2>'+html+'<div class="error" role="alert"></div><div class="actions">'+button('取消','cancel')+'<button class="primary" type="submit">'+confirm+'</button></div></form>';
 dialog.querySelector('form').onsubmit=async e=>{
  e.preventDefault();const f=e.target,b=f.querySelector('[type=submit]');b.disabled=true;
  try{await submit(Object.fromEntries(new FormData(f)));dialog.close()}catch(e){f.querySelector('.error').textContent=e.message}finally{b.disabled=false}
 };
 dialog.showModal();
}
function userActions(x){
 modal('管理 '+x.Name,'<div class="pair">'+tier(x.Tier)+(x.Blocked?pill('已停用','red'):pill('正常','green'))+'</div><small>当前有效期至 '+date(x.Until)+'</small>'+
 '<label>操作<select name="Action">'+options({grant:'开通或续期会员',[x.Blocked?'unblock':'block']:x.Blocked?'恢复账号':'停用账号',revoke:'撤销全部会员时间',logout:'撤销所有登录',reset:'重置密码'},'grant')+'</select></label><div id="extra" class="stack"></div>',
 async v=>{
  await api('users/'+x.ID,{...v,Revision:x.Revision,Days:Number(v.Days||0)},'PATCH');toast('账号已更新');await render()
 },'确认操作');
 const show=()=>{
  const op=dialog.querySelector('select').value;
  $('#extra').innerHTML=op==='grant'?'<div class="fields"><label>会员等级<select name="Tier">'+options({standard:'普通会员',premium:'高级会员'},x.Tier)+'</select></label>'+field('Days','增加天数',30,'type="number" min="1" max="3650" required')+'</div><p class="help">高级优先使用。未使用的普通会员天数会保留。</p>':op==='reset'?password('Password','新密码')+'<p class="help">修改后该账号需要重新登录。</p>':'<p class="notice">'+({revoke:'将立即清空两档会员的剩余时间，此操作不会发起退款。',block:'该账号将被强制退出，并停止使用平台 AI。',unblock:'允许此账号重新登录。',logout:'该用户需要在所有客户端重新登录。'}[op])+'</p>';
 };
 dialog.querySelector('select').onchange=show;show();
}
function amount(v){
 if(v.trim()==='')return 0;
 if(!/^\d{1,5}(\.\d{1,2})?$/.test(v)||Number(v)<=0||Number(v)>10000)throw Error('请输入大于零且不超过一万元的金额，最多两位小数。');
 return Math.round(Number(v)*100);
}
async function save(e){
 e.preventDefault();const form=e.target,submit=form.querySelector('[type=submit]'),err=form.querySelector('.error');err.textContent='';
 const val=Object.fromEntries(new FormData(form));const clear=!!val.ClearKey;delete val.ClearKey;
 const kind=page;
 for(const el of form.querySelectorAll('input[type=checkbox]'))if(el.name!=='ClearKey')val[el.name]=el.checked;
 try{
  if(kind==='ai'){val.StandardLimit=Number(val.StandardLimit);val.PremiumLimit=Number(val.PremiumLimit)}
  else{val.StandardPrice=amount(val.StandardPrice);val.PremiumPrice=amount(val.PremiumPrice);val.Days=Number(val.Days)}
  const change=async()=>{
   await api(kind,{Revision:Number(form.dataset.revision),Value:val,ClearKey:clear},'PUT');toast('设置已保存');await render()
  };
  if(kind==='payment'&&val.Enabled||clear)modal('确认变更','<p>'+(clear?'清除密钥后需重新填写才能恢复服务。':'将按当前价格接受真实订单，请确认商户和回调地址已正确配置。')+'</p>',change,'确认保存');
  else{submit.disabled=true;await change()}
 }catch(ex){err.textContent=ex.message}finally{submit.disabled=false}
}
async function render(){
 const tick=++version;if(!loaded)return;
 const listing=Object.hasOwn(headers,page);
 const path=page==='home'?'summary':listing?page+'?'+new URLSearchParams(query):page;
 try{
  const result=await api(path);
  if(tick!==version)return;
  main.innerHTML=page==='home'?overview(result):listing?list(result):setting(result);
  if(listing){
   $('#search').onsubmit=e=>{e.preventDefault();query=Object.fromEntries(new FormData(e.target));render()};
   if($('#search select'))$('#search select').onchange=()=>$('#search').requestSubmit()
  }else if(page!=='home')$('#settings').onsubmit=save;
 }catch(err){if(tick===version)main.innerHTML='<p class="notice">'+esc(err.message)+'</p>'}
}
async function go(){
 query={};page=location.hash.slice(1);if(!Object.hasOwn(nav,page))page='home';
 document.title=nav[page][0]+' · 酒馆手记';$('#title').textContent=nav[page][0];$('#category').textContent='酒馆手记  /  '+nav[page][1];
 for(const a of all('nav a'))a.classList.toggle('active',a.hash==='#'+page);
 dialog.close();main.innerHTML='<p class="sub">正在读取…</p>';await render()
}
window.onhashchange=go;
document.addEventListener('click',async e=>{
 const el=e.target.closest('[data-act]');if(!el)return;const act=el.dataset.act;
 try{
  if(act==='cancel')dialog.close();
  if(act==='logout'){await api('logout',{});signOut()}
  if(act==='refresh')await render();
  if(act==='reset'){query={};await render()}
  if(act==='prev'||act==='next'){query.page=String(Math.max(1,Number(query.page||1)+(act==='next'?1:-1)));await render()}
  if(act.startsWith('to-'))location.hash=act.slice(3);
  if(act.startsWith('user-'))userActions(items[Number(act.slice(5))]);
  if(act==='create')modal('创建用户',field('Name','用户账号','','required minlength="3" maxlength="60" autocomplete="off"')+password('Password','初始密码')+'<small>密码至少 10 位。创建后可在用户管理中开通会员。</small>',async values=>{
   await api('users',values);query={};toast('用户已创建');await render()
  },'创建用户');
  if(act==='password')modal('修改管理员密码',field('Old','原密码','','type="password" autocomplete="current-password" required')+password('New','新密码')+'<small>所有后台登录将失效，首次登录凭据文件会自动移除。</small>',async values=>{
   await api('password',values);signOut();toast('请使用新密码登录')
  });
  if(act.startsWith('probe-')){
   const t=act.slice(6),res=$('#res-'+t);el.disabled=true;res.textContent='正在请求已保存的模型…';
   try{const d=await api('ai/test',{Tier:t});res.textContent=d.Model+' · '+(d.Elapsed/1000).toFixed(1)+' 秒　'+d.Answer}
   catch(ex){res.textContent=ex.message}finally{el.disabled=false}
  }
 }catch(ex){toast(ex.message)}
});
init();auth();
