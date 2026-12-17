function allowed(host,domains){
 host=host.toLowerCase().replace(/\.$/,"");
 return domains.some(d=>host===d||host.endsWith("."+d));
}
let shield;
async function update(){
 const {policy,expires}=await chrome.storage.local.get(["policy","expires"]);
 if(!document.documentElement)return;
 if(!policy||Date.now()>expires||allowed(location.hostname,policy)){
  if(shield){shield.close();shield.remove();shield=null;}
  return;
 }
 if(shield?.isConnected)return;
 shield=document.createElement("dialog");
 shield.style.cssText="background:#161928;color:white;width:100vw;height:100vh;max-width:none;max-height:none;border:none;margin:0;padding:0;text-align:center;font:20px system-ui;line-height:90vh";
 shield.textContent="FocusOS • Study mode — "+location.hostname;
 shield.oncancel=e=>e.preventDefault();
 document.documentElement.append(shield);
 shield.showModal();
}
chrome.storage.onChanged.addListener(update);
document.addEventListener("DOMContentLoaded",update);
window.addEventListener("pageshow",update);
update();
