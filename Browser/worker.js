let busy=false;
async function sync(){
 if(busy)return;
 busy=true;
 try{
  let policy=null,online=false;
  try{
   const response=await fetch("http://127.0.0.1:48371/focus",{headers:{"X-FocusOS":"study"},cache:"no-store",signal:AbortSignal.timeout(3000)});
   const text=await response.text();
   if(response.ok && /^on\n[a-z0-9.\n-]+$/.test(text))policy=text.slice(3).split("\n");
   online=response.ok && (text==="off"||!!policy);
  }catch{}
  const rules=await chrome.declarativeNetRequest.getSessionRules();
  const current=rules[0]?.condition.excludedRequestDomains;
  if(JSON.stringify(current||null)!==JSON.stringify(policy)){
   const addRules=policy?[{id:1,priority:1,action:{type:"block"},condition:{
    regexFilter:"^https?://",resourceTypes:["main_frame"],excludedRequestDomains:policy
   }}]:[];
   await chrome.declarativeNetRequest.updateSessionRules({removeRuleIds:[1],addRules});
  }
  await chrome.storage.local.set({policy,expires:Date.now()+90000});
  await chrome.action.setBadgeText({text:policy?"ON":online?"":"OFF"});
 }finally{busy=false}
}
chrome.alarms.onAlarm.addListener(sync);
chrome.action.onClicked.addListener(sync);
chrome.runtime.onStartup.addListener(sync);
chrome.runtime.onInstalled.addListener(sync);
chrome.alarms.create("refresh",{periodInMinutes:0.5});
sync();

