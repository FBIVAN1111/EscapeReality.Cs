'use strict'
const $=id=>document.getElementById(id),bridge=window.chrome.webview
const make=(tag,cls='',text='')=>{const e=document.createElement(tag);e.className=cls;e.textContent=text;return e}
const button=(title,fn,cls='')=>{const b=make('button',cls,title);b.type='button';b.onclick=fn;return b}
const freshId=()=>crypto.randomUUID().replaceAll('-','')
const pending=new Map(), cache=new Map()
let serial=0, runs=[], active=null, busy=false, ready=false,viewing=false,edit=null,head=null
let configuredAuto=false
let bottom=true,chosen=null,ticket=null,epoch=0,serialImage=0,liveFollow=true,selectedPic=null
function call(cmd,data={}){
 return new Promise((resolve,reject)=>{
  const id=String(++serial);pending.set(id,{resolve,reject});bridge.postMessage({id,cmd,...data})
 })
}
const scroll=$('scroll')
function near(){return scroll.scrollHeight-scroll.scrollTop-scroll.clientHeight<38}
function follow(){
 if(bottom)scroll.scrollTop=scroll.scrollHeight
 $('latest').hidden=bottom||near()
}
scroll.onscroll=()=>{bottom=near();$('latest').hidden=bottom}
$('latest').onclick=()=>{bottom=true;follow()}
new ResizeObserver(follow).observe($('feed'))
function grow(){
 $('goal').style.height='auto'
 $('goal').style.height=Math.min($('goal').scrollHeight+2,innerHeight*.24)+'px';follow()
}
const isProbe=goal=>/^(?:please )?(?:check|test|diagnose) (?:my |the )?internet(?: connection| connectivity)?(?: out)?[.!?]*$/i.test(goal.trim())
$('goal').oninput=()=>{grow();controls()}
$('goal').onkeydown=e=>{
 if(e.key==='Enter'&&!e.shiftKey&&!e.isComposing){e.preventDefault();if(!busy)$('composer').requestSubmit()}
}
function timeAgo(value){
 const date=typeof value==='number'?value:Date.parse(value)
 if(!Number.isFinite(date))return 'Saved'
 const sec=Math.max(0,Math.floor((Date.now()-date)/1000))
 return sec<60?'Just now':sec<3600?Math.floor(sec/60)+' min ago':sec<86400?Math.floor(sec/3600)+' h ago':Math.floor(sec/86400)+' d ago'
}
function historyList(){
 $('runs').replaceChildren();$('recent').hidden=!runs.length
 const query=$('search').value.trim().toLowerCase()
 for(const r of runs.filter(x=>x.goal.toLowerCase().includes(query))){
  const b=button('',()=>openRun(r.id),r.outcome+(head===r.id?' active':''))
  b.disabled=busy;b.title=r.goal+' · '+r.outcome
  b.append(make('i'),make('span','',r.goal),make('small','',timeAgo(r.at)+' · '+r.outcome))
  $('runs').append(b)
 }
 if(query&&!$('runs').childElementCount)$('runs').append(make('p','nomatch','No matching runs'))
}
setInterval(historyList,60000)
function controls(){
 for(const id of ['mode','model','screen','workspace','context','temperature','steps','refresh','newThread'])$(id).disabled=busy
 $('goal').disabled=!ready||busy||viewing
 $('runAgent').disabled=busy||!ready||viewing
 $('runAgent').hidden=busy
 $('send').disabled=!busy&&(!ready||viewing||(!$('model').value&&!isProbe($('goal').value)))
 document.body.classList.toggle('working',busy);document.body.classList.toggle('readonly',viewing)
 $('send').classList.toggle('stop',busy)
 $('send').textContent=busy?'■':'↑'
 $('send').setAttribute('aria-label',busy?'Stop':'Send')
 $('composer').hidden=viewing
 $('hint').textContent=viewing?'Read-only run · Edit a goal to create a branch':busy?'Ctrl + Alt + Esc to stop':'Enter to send · Shift + Enter for a new line'
 $('editing').hidden=!edit
 for(const b of document.querySelectorAll('.edit,.retry,#runs button'))b.disabled=busy
 if(!busy){$('focusWait').hidden=true;ticket=null;$('approval').hidden=true;$('grant').hidden=true}
}
function chips(){
 $('max').textContent='Max '+$('steps').value+' steps'
 const full=$('model').value
 $('modelChip').title=full
 if(!full){$('modelChip').textContent='Ollama offline';return}
 const name=full.split('/').pop().replace(/:latest$/,'')
 $('modelChip').textContent=(name.match(/^Qwen[.0-9]+-\d+B(?:-A\d+B)?/i)?.[0]||name)+'  ▾'
}
function message(text){$('feed').append(make('div','message',text));follow()}
async function configure(first){
 try{
  const cfg=await call('config')
  configuredAuto=cfg.autonomy.enabled
  $('mode').onchange()
  const saved=first?cfg.settings:null
  const model=saved?.model||$('model').value,screen=saved?.screen||$('screen').value
  $('model').replaceChildren(...cfg.models.map(m=>new Option(m,m)))
  if(cfg.models.includes(model))$('model').value=model
  $('screen').replaceChildren(...cfg.screens.map((s,i)=>new Option('Display '+(i+1)+(s.primary?' · Primary':'')+' · '+s.width+' × '+s.height+' · ('+s.x+', '+s.y+')',s.name)))
  if(cfg.screens.some(d=>d.name===screen))$('screen').value=screen
  if(first||!$('workspace').value){
   $('workspace').value=saved?.workspace||cfg.workspace
   for(const k of ['steps','context','temperature'])if(saved?.[k]!=null)$(k).value=saved[k]
  }
  $('steps').max=cfg.maxSteps;$('steps').value=Math.min(+$('steps').value,cfg.maxSteps)
  $('mode').options[2].disabled=$('mode').options[1].disabled=cfg.emergency===false
  if(cfg.emergency===false)$('policy').textContent='Emergency shortcut unavailable'
  const errors=cfg.policyFailures
  $('policyCheck').textContent=errors.length?'Policy checks failed · '+errors.join(', '):'✓ Policy self-test passed'
  await new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve)))
  if(errors.length || !await call('policyReady')){
   ready=false;controls();$('state').textContent='Policy blocked';return
  }
  ready=true;chips();controls();$('state').textContent='Ready'
  if(cfg.goal?.trim()&&(cfg.models.length||isProbe(cfg.goal)))await start(cfg.goal.trim())
 }catch(e){ready=false;controls();$('state').textContent='Offline';$('welcome').querySelector('p').textContent=e.message+' · Refresh in Settings';if(!document.body.classList.contains('empty'))message(e.message)}
}
async function stats(){
 try{
  const s=await call('stats');$('gpu').textContent=s.gpu.split('   ')[0]
  const mem=s.gpu.match(/VRAM ([\d.,]+)\/([\d.,]+)/)
  $('usage').style.width=mem?Math.min(100,100*Number(mem[1].replace(',','.'))/Number(mem[2].replace(',','.')))+'%':'0%'
  $('vram').textContent=s.free==null?'VRAM —':s.free+' GiB free'
  $('vram').title=s.gpu+' · '+s.ram
 }catch{$('vram').textContent='VRAM —'}
 setTimeout(stats,1500)
}
function imageOf(key,thumb=false){
 const id=(thumb?'t':'f')+key
 if(!cache.has(id)){
  cache.set(id,call('image',{key,thumb}).then(x=>'data:image/png;base64,'+x).catch(e=>{cache.delete(id);throw e}))
  if(cache.size>20)cache.delete(cache.keys().next().value)
 }
 return cache.get(id)
}
function place(marker,pic){
 const {x,y}=pic.args,w=$('shot').naturalWidth,h=$('shot').naturalHeight
 marker.hidden=!(Number.isFinite(x)&&Number.isFinite(y)&&x>=0&&y>=0&&x<w&&y<h)
 if(!marker.hidden){marker.style.left=x/w*100+'%';marker.style.top=y/h*100+'%'}
}
async function showPicture(pic,selected=pic){
 chosen=selected;selectedPic=pic
 const serial=++serialImage
 $('art').hidden=false;$('shot').removeAttribute('src');$('marker').hidden=true
 $('imageStatus').textContent='Loading capture…';$('stepName').textContent='Step '+pic.number+' · '+pic.label
 $('payload').textContent=JSON.stringify(pic.args,null,2)
 $('compare').hidden=!selected.previous
 $('dimensions').textContent='';$('coords').textContent=''
 try{
  const src=await imageOf(pic.key)
  if(serial!==serialImage)return
  const image=$('shot')
  image.onload=()=>{
   if(serial!==serialImage)return
   $('dimensions').textContent=image.naturalWidth+' × '+image.naturalHeight
   place($('marker'),pic)
   $('coords').textContent=$('marker').hidden?'':'X '+pic.args.x+'   Y '+pic.args.y
   $('imageStatus').textContent='Select the image to view at full size.'
  }
  image.src=src
 }catch(e){if(serial===serialImage)$('imageStatus').textContent='Capture unavailable. '+e.message}
}
$('zoom').onclick=()=>{
 if(!$('shot').naturalWidth)return
 $('full').src=$('shot').src;place($('pin'),selectedPic);$('viewer').showModal()
}
$('dismiss').onclick=()=>$('viewer').close()
$('before').onclick=()=>showPicture(chosen.previous,chosen)
$('after').onclick=()=>showPicture(chosen)
function hidePicture(){serialImage++;$('art').hidden=true;chosen=null;selectedPic=null;$('shot').removeAttribute('src')}
$('close').onclick=()=>{liveFollow=false;hidePicture()}
function similar(a,b){
 if(!a||!b)return false
 const [ha,la]=a.split('-'),[hb,lb]=b.split('-')
 if(Math.abs(Number(la)-Number(lb))>8)return false
 let n=BigInt('0x'+ha)^BigInt('0x'+hb),distance=0
 while(n){n&=n-1n;distance++}
 return distance<=4
}
const thumbs=new IntersectionObserver(entries=>{
 for(const {isIntersecting,target} of entries)if(isIntersecting){
  thumbs.unobserve(target)
  imageOf(target.dataset.key,true).then(src=>{target.src=src}).catch(()=>{target.alt='Capture unavailable'})
 }
})
function artifact(turn,v){
 const pic=turn.items.get(v.id);if(!pic)return
 Object.assign(pic,v)
 const thumb=button('',()=>{liveFollow=false;showPicture(pic)},'thumb')
 thumb.title='Open capture in Artifacts'
 const img=make('img');img.alt='Step '+pic.number+' capture';img.dataset.key=v.key
 thumb.append(img);pic.card.append(thumb);thumbs.observe(img)
 const prev=turn.lastPic
 if(prev&&pic.number===prev.number+1&&similar(prev.hash,pic.hash)){
  pic.previous=prev
  let group=prev.card.closest('.group')
  if(!group){
   group=make('details','group');group.open=true
   prev.card.before(group);group.append(make('summary'),prev.card)
  }
  group.append(pic.card)
  group.firstChild.textContent=(group.childElementCount-1)+' steps · no visual change'
 }
 turn.lastPic=pic
 if(turn===active&&busy&&liveFollow)showPicture(pic)
 follow()
}
function retry(turn){return turn.archive?make('span'):button('Retry',()=>beginEdit(turn,true),'retry')}
function failure(turn,text){
 const card=make('div','card bad');card.append(make('div','head','Run error'),make('div','prose',text),retry(turn));turn.box.append(card)
}
function settle(turn,asTool=false){
 const p=turn.partial;if(!p)return
 p.classList.remove('streaming')
 if(asTool||!p.textContent)p.remove()
 turn.partial=null
}
function event(turn,channel,v){
 if(!turn)return
 const box=turn.box
 switch(channel){
 case 'generating':
  settle(turn);turn.raw='';turn.partial=make('div','prose streaming');box.append(turn.partial);break
 case 'token':
  if(!turn.partial){turn.partial=make('div','prose streaming');box.append(turn.partial)}
  turn.raw+=v;turn.partial.append(v);break
 case 'answer':
  if(!turn.partial&&v){turn.partial=make('div','prose',v);box.append(turn.partial);turn.raw=v}
  turn.partial?.classList.remove('streaming');break
 case 'tool':{
  settle(turn,true)
  const args=v.args||{},label=v.name==='desktop_action'?args.type:v.name==='done'?'Completed':v.name
  const card=make('article','card'+(v.name==='done'?' complete':''));card.tabIndex=0
  const top=make('div','head',label),status=make('small','','Running')
  if(Number.isFinite(args.x)&&Number.isFinite(args.y))top.append(make('code','',args.x+', '+args.y))
  top.append(status);card.append(top)
  if(v.name!=='done')card.append(make('pre','',JSON.stringify(args,null,2)))
  if(turn.raw)card.append(make('pre','raw',turn.raw))
  box.append(card)
  turn.items.set(v.id,{card,status,label,args,name:v.name,number:turn.items.size+1})
  if(turn===active)$('current').textContent='Step '+turn.items.size
  break
 }
 case 'result':{
  const t=turn.items.get(v.id);if(!t)break
  t.status.textContent=v.status==='ok'?'✓':v.status
  if(v.evidence){
   const facts=v.evidence,change=facts.delta?.change||facts.change
   let label=facts.deliveryOnly?'Dispatched · outcome unverified':facts.details?(facts.verified?'Verified':'Check failed'):facts.verified?'Contents verified · '+change:change||
     (facts.baseline?'Baseline captured':facts.exitCode!=null?'Exit '+facts.exitCode:
       facts.directoryExists?'Directory confirmed':'Observed result')
   const info=make('details','evidence')
   info.append(make('summary','',label),make('pre','',JSON.stringify(facts,null,2)))
   t.card.append(info)
  }
  if(v.status!=='ok'){
   t.card.classList.add('bad');t.card.append(make('div','prose',v.result),retry(turn))
  }else if(t.name==='done')t.card.append(make('div','prose',v.result))
  else{
   const d=make('details');d.append(make('summary','','Result'),make('pre','',v.result));t.card.append(d)
  }
  break
 }
 case 'artifact':artifact(turn,v);break
 case 'live':{const l=$('live');if(l){l.src='data:image/png;base64,'+v;$('liveView').hidden=false;}break}
 case 'error':settle(turn);failure(turn,v);break
 case 'note':box.append(make('div','message',v));break
 }
 follow()
}
function turnFor(run,container,archive=false){
 const box=make('div','turn'),turn={run,box,archive,items:new Map(),partial:null,raw:''}
 if(run.earlier&&!archive){
  const branch=make('details','branch')
  branch.append(make('summary','','Show 1 earlier branch'))
  branch.ontoggle=async()=>{
   branch.firstChild.textContent=branch.open?'Hide 1 earlier branch':'Show 1 earlier branch'
   if(!branch.open||branch.dataset.loaded)return
   branch.dataset.loaded='yes'
   try{
    const rows=await call('transcript',{run:run.earlier})
    const offset=run.parent?rows.findIndex(row=>row.run.id===run.parent)+1:0
    for(const row of rows.slice(offset))renderRow(row,branch,true)
   }catch(e){branch.append(make('p','',e.message))}
  }
  box.append(branch)
 }
 const user=make('div','user',run.goal)
 if(!archive)user.append(button('Edit',()=>beginEdit(turn,false),'edit'))
 box.append(user);container.append(box);return turn
}
function finalize(turn,outcome){
 settle(turn)
 for(const t of turn.items.values())if(t.status.textContent==='Running')t.status.textContent='Interrupted'
 if(['step limit','corner stop'].includes(outcome))failure(turn,outcome)
 if(outcome==='stopped')turn.box.append(make('div','message','Stopped'))
}
function renderRow(row,container,archive=false){
 const turn=turnFor(row.run,container,archive)
 for(const e of row.events)event(turn,e.channel,e.value)
 finalize(turn,row.run.outcome);return turn
}
function reset(){
 epoch++;head=null;edit=null;active=null;viewing=false;bottom=true;liveFollow=true
 thumbs.disconnect();hidePicture();$('feed').replaceChildren();$('latest').hidden=true
 $('goal').value='';$('title').textContent='New run';$('current').textContent='Step 0'
 $('state').textContent=ready?'Ready':'Offline'
 document.body.classList.add('empty');chips();controls();historyList();grow()
}
async function openRun(id){
 if(busy)return
 reset();viewing=true;head=id;controls();historyList()
 document.body.classList.remove('empty')
 const version=epoch
 try{
  const rows=await call('transcript',{run:id})
  if(epoch!==version)return
  for(const row of rows)active=renderRow(row,$('feed'))
  if(!active)throw Error('This run is unavailable.')
  $('title').textContent=active.run.goal;$('current').textContent='Step '+active.items.size;$('max').textContent='Max '+active.run.limit+' steps'
  $('state').textContent='History';controls();follow()
 }catch(e){message(e.message)}
}
function beginEdit(turn,immediate){
 if(busy)return
 edit={turn,earlier:head||turn.run.id,previousView:viewing}
 viewing=false;controls();$('goal').value=turn.run.goal;grow();$('goal').focus()
 if(immediate)start(turn.run.goal,turn.run.engine==='codex')
}
$('cancelEdit').onclick=()=>{viewing=edit.previousView;edit=null;controls();$('goal').value='';grow()}
$('newThread').onclick=()=>{reset();$('goal').focus()}
function prefs(){if(!$('prefs').open)$('prefs').showModal()}
$('settings').onclick=$('max').onclick=$('modelChip').onclick=prefs
$('search').oninput=historyList
$('toggleRail').onclick=()=>document.body.classList.toggle('collapsed')
document.addEventListener('keydown',e=>{
 if(!e.ctrlKey||$('prefs').open||$('viewer').open)return
 if(e.key.toLowerCase()==='k'){e.preventDefault();document.body.classList.remove('collapsed');$('search').focus()}
 if(e.key.toLowerCase()==='n'&&!busy){e.preventDefault();$('newThread').click()}
})
for(const item of $('starters').children)item.onclick=()=>{$('goal').value=item.dataset.prompt;controls();grow();$('goal').focus();$('goal').setSelectionRange($('goal').value.length,$('goal').value.length)}
$('prefs').onclose=()=>{chips();grow()}
$('refresh').onclick=()=>configure(false)
$('mode').onchange=()=>{
 const auto=$('mode').value!=='ask'
 $('mode').classList.toggle('auto',auto)
 $('policy').textContent=auto||configuredAuto?'Run grant required':'Review writes & shell'
}
$('runAgent').onclick=()=>{
 const goal=$('goal').value.trim()
 if(!goal){$('goal').focus();return}
 start(goal,false)
}
async function start(goal,agent=false){
 if(busy||viewing||!ready||!goal.trim())return
 for(const key of ['workspace','steps','context','temperature'])if(!$(key).checkValidity()){prefs();$(key).reportValidity();return}
 if(!agent&&!isProbe(goal)&&!$('model').value){$('state').textContent='Ollama offline';return}
 const run={id:freshId(),engine:agent?'codex':'ollama',goal,parent:edit?edit.turn.run.parent:head,earlier:edit?.earlier||null}
 if(edit){
  const cut=edit.turn.box
  while(cut.nextSibling)cut.nextSibling.remove()
  cut.remove();edit=null
 }
 const settings={goal,agent,thread:run.id,parent:run.parent,earlier:run.earlier,model:$('model').value,screen:$('screen').value,
  workspace:$('workspace').value.trim(),steps:+$('steps').value,context:+$('context').value,temperature:+$('temperature').value,mode:$('mode').value}
 epoch++;chips();liveFollow=true;hidePicture();document.body.classList.remove('empty')
 head=run.id;busy=true;active=turnFor(run,$('feed'))
 const now=active
 if(agent){$('max').textContent='Max '+(configuredAuto||settings.mode!=='ask'?settings.steps:Math.min(settings.steps,6))+' steps';$('modelChip').textContent='Codex · cloud'}
 $('goal').value='';$('title').textContent=goal;$('current').textContent='Step 0';$('state').textContent='Running'
 controls();grow();follow()
 try{finalize(now,await call('start',settings))}
 catch(e){settle(now);failure(now,e.message);head=run.parent}
 finally{
  busy=false;controls();chips();$('state').textContent='Idle';follow()
  if(!viewing&&!$('prefs').open&&!$('viewer').open&&[document.body,$('send')].includes(document.activeElement))$('goal').focus({preventScroll:true})
  try{runs=await call('runs');historyList()}catch(e){message(e.message)}
 }
}
$('composer').onsubmit=async e=>{
 e.preventDefault()
 if(busy){
  $('state').textContent='Stopping'
  try{await call('stop')}catch(e){message(e.message)}
 }else start($('goal').value.trim())
}
for(const id of ['allow','deny','grantRun','askInstead'])$(id).onclick=async()=>{
 if(!ticket)return
 const current=ticket
 ticket=null
 $('approval').hidden=true;$('grant').hidden=true;$('state').textContent='Running'
 try{await call('decision',{ticket:current,allow:id==='allow'||id==='grantRun'})}catch(e){message(e.message)}
}
bridge.addEventListener('message',ev=>{
 const m=typeof ev.data==='string'?JSON.parse(ev.data):ev.data
 if(m.type==='reply'){
  const f=pending.get(m.id);pending.delete(m.id)
  if(f)m.ok?f.resolve(m.payload):f.reject(Error(m.error))
  return
 }
 if(m.type!=='emit')return
 if(m.channel==='focusWait'){
  $('focusWait').hidden=!m.value;$('focusWait').textContent=m.value||''
  $('state').textContent=m.value?'Waiting for window':'Running'
  return
 }
 if(m.channel==='approval'){
  const v=m.value
  if(v.kind==='grant'){
   ticket=v.ticket
   $('approval').hidden=true
   $('grantLimits').textContent=v.engine+' · '+v.actions+' actions · '+v.minutes+' min · '+v.replans+' replans · '+v.failures+' consecutive failures'
   $('grantScope').textContent=v.workspace+' · '+v.screen+'\nReads, writes, patches and desktop control · Shell: '+v.shell+' · Destructive actions: '+(v.destructive?'allowed':'ask first')
   const broad=v.destructive&&v.shell==='Permissive'
   $('grantHeading').textContent=broad?'Allow all tools, including destructive PowerShell?':'Allow control for this run?'
   $('grantRun').textContent=broad?'Allow all tools once':'Allow this run'
   $('grant').hidden=false;$('state').textContent='Run permission'
   return
  }
  $('grant').hidden=true
  const cloud=m.value.description.startsWith('Use Codex for this run')
  $('reviewTitle').textContent=cloud?'Cloud consent · this run only':'Review tool request'
  $('allow').textContent=cloud?'Allow this run':'Allow once'
  ticket=m.value.ticket;$('request').textContent=$('workspace').value+'\n'+m.value.description
  $('approval').hidden=false;$('state').textContent='Review';return
 }
 if(m.channel==='state'){$('state').textContent=m.value==='running'?'Running':'Idle';return}
 event(active,m.channel,m.value)
})
async function init(){
 controls();stats()
 try{runs=await call('runs');historyList()}catch(e){message(e.message)}
 await configure(true);$('goal').focus()
}
init()
