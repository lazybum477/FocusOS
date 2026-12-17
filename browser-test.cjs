const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const event={addListener(){}};
let rules=[],policy,body="on\ninstructure.com\ncanvas.school.edu";
const ctx=vm.createContext({AbortSignal,fetch:async()=>({ok:true,text:async()=>body}),chrome:{
 alarms:{onAlarm:event,create(){}},action:{onClicked:event,setBadgeText(){}},
 runtime:{onStartup:event,onInstalled:event},
 storage:{onChanged:event,local:{get:async()=>({}),set(v){policy=v.policy}}},
 declarativeNetRequest:{getSessionRules:async()=>rules,updateSessionRules:async r=>rules=r.addRules}
},document:{addEventListener(){}},window:{addEventListener(){}}});
vm.runInContext(fs.readFileSync('Browser/shield.js','utf8'),ctx);
vm.runInContext(fs.readFileSync('Browser/worker.js','utf8'),ctx);
setImmediate(async()=>{
 assert.equal(rules.length,1);
 for(const url of ['https://school.instructure.com/courses/7','https://school.instructure.com/quizzes/88?x=123','https://canvas.school.edu/login','https://lti.canvas.school.edu/']){
 assert(ctx.allowed(new URL(url).hostname,policy));}
 for(const name of ['fakeinstructure.com','school.instructure.com.fake.org','example.com'])assert(!ctx.allowed(name,policy));
 body='off';await ctx.sync();assert.equal(rules.length,0);assert.equal(policy,null);
 body='on\ncanvas.school.edu';await ctx.sync();assert.equal(rules.length,1);
 ctx.fetch=async()=>{throw Error()};await ctx.sync();assert.equal(rules.length,0);
 console.log('Canvas host matching, lookalikes, pause, resume and offline checks passed');
});
