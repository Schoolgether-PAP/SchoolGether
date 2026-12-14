import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
const source = await readFile(new URL('../../src/Clients/SchoolGether.Web/wwwroot/chat.js',import.meta.url),'utf8');
const {watchConversationList}=await import('data:text/javascript;base64,'+Buffer.from(source).toString('base64'));

test('a hidden mobile list never requests another conversation page',async()=>{
 globalThis.IntersectionObserver=class{observe(){}disconnect(){}};
 globalThis.requestAnimationFrame=()=>{};
 let calls=0;
 const root={getBoundingClientRect:()=>({top:0,bottom:0,width:0,height:0}),getClientRects:()=>[]};
 const sentinel={isConnected:true,dataset:{more:'true',generation:'1',revision:'2'},closest:()=>root,getBoundingClientRect:()=>({top:0,bottom:0,width:0,height:0}),getClientRects:()=>[]};
 const watcher=watchConversationList(sentinel,{invokeMethodAsync:async()=>{calls++;}});
 watcher.check();await Promise.resolve();watcher.dispose();assert.equal(calls,0);
});
test('visible sentinel requests one page at a time and disposal stops callbacks',async()=>{
 globalThis.IntersectionObserver=class{observe(){}disconnect(){}};globalThis.requestAnimationFrame=()=>{};
 let calls=0,release;
 const root={getBoundingClientRect:()=>({top:0,bottom:500,width:300,height:500}),getClientRects:()=>[{}]};
 const sentinel={isConnected:true,dataset:{more:'true',generation:'1',revision:'2'},closest:()=>root,getBoundingClientRect:()=>({top:450,bottom:451,width:300,height:1}),getClientRects:()=>[{}]};
 const watcher=watchConversationList(sentinel,{invokeMethodAsync:()=>{calls++;return new Promise(resolve=>release=resolve);}});
 watcher.check();watcher.check();assert.equal(calls,1);watcher.dispose();release();await Promise.resolve();watcher.check();assert.equal(calls,1);
});
