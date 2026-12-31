const fs=require('fs'), path=require('path'),{chromium}=require('playwright');
(async()=>{
const browser=await chromium.launch({channel:'chrome',headless:true});
try{
const page=await browser.newPage();
if(process.argv.includes('--icon')){
const sizes=[16,24,32,48,64,128,256], header=Buffer.alloc(6+16*sizes.length), images=[];
header.writeUInt16LE(1,2);header.writeUInt16LE(sizes.length,4);
let off=header.length;
for(const [i,size] of sizes.entries()){
await page.setViewportSize({width:size,height:size});
await page.setContent('<style>*{margin:0}svg{width:100%;height:100%}</style>'+fs.readFileSync('site/icon.svg','utf8'));
const img=await page.screenshot({omitBackground:true});
let pos=6+i*16;header[pos]=header[pos+1]=size%256;
header.writeUInt16LE(1,pos+4);header.writeUInt16LE(32,pos+6);header.writeUInt32LE(img.length,pos+8);header.writeUInt32LE(off,pos+12);
off+=img.length;images.push(img);
}
fs.writeFileSync('QuickBrightness.ico',Buffer.concat([header,...images]));
}else{
await page.goto(require('url').pathToFileURL(path.resolve('site/index.html')).href);
for(const [width,height] of [[1440,960],[390,844],[768,1024],[1024,768]]){
await page.setViewportSize({width,height});
await page.waitForTimeout(200);
if(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth))throw Error('overflow '+width);
await page.screenshot({path:'release/preview-'+width+'.png',fullPage:true});
await page.locator('.gear').click();
await page.locator('.startup').click();
if(await page.locator('.startup').getAttribute('aria-checked')!=='true')throw Error('switch');
await page.locator('.demo').screenshot({path:'release/startup-'+width+'.png'});
await page.locator('.startup').click();
await page.locator('.close-demo').click();
if(!await page.locator('#light').isVisible())throw Error('Close failed');
await page.evaluate(()=>window.scrollTo({top:0,behavior:'instant'}));
}
await page.locator('input').press('ArrowLeft');
if(await page.locator('output').textContent()!=='71%')throw Error('slider');
await page.locator('summary').first().click();
const [download]=await Promise.all([page.waitForEvent('download'),page.locator('.cta').click()]);
if((await download.failure())||!fs.readFileSync(await download.path()).equals(fs.readFileSync('site/QuickBrightness.exe')))throw Error('download');
console.log('Responsive layouts, slider, FAQ and executable download passed.');
}
}finally{await browser.close()}
})();


