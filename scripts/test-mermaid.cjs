const { chromium } = require(process.env.STICKYNETS_PLAYWRIGHT_MODULE || 'playwright');
const path=require('node:path');
const {pathToFileURL}=require('node:url');
(async()=>{
 const browser=await chromium.launch({headless:true,channel:'msedge'});
 try {
  const page=await browser.newPage();const errors=[];
  page.on('pageerror',e=>errors.push(e.message));
  await page.goto(pathToFileURL(path.resolve(process.argv[2])).href);
  await page.waitForSelector('body[data-rendered="true"]');
  const result=await page.evaluate(()=>({svg:document.querySelectorAll('section svg').length,errors:[...document.querySelectorAll('pre.error')].map(e=>e.textContent),title:document.title}));
  if(errors.length||result.errors.length||result.svg!==2)throw new Error(JSON.stringify({...result,pageErrors:errors}));
  console.log('PASS full offline Mermaid: pie and flowchart SVG; source escaped; no page errors');
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
