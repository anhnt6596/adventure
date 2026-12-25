// Writes the picture that ship-model.js paints (paintPropsAtlas) to Unity's Art/Textures/PropsAtlas.png, by headless Chrome.
// node Tools/Mockup/props_atlas.mjs, after changing a cell; then the troop page's build.mjs.
import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';
import {join,dirname} from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
import {tmpdir} from 'node:os';
import {execFileSync} from 'node:child_process';
const root=join(dirname(fileURLToPath(import.meta.url)),'../..'),temp=mkdtempSync(join(tmpdir(),'atlas-'));
const js=readFileSync(join(root,'Docs/ui-mockups/ship-model.js'),'utf8').replace(/\r\n/g,'\n');
const colours=js.match(/const Wood=[\s\S]*?;\n/)[0],from=js.indexOf('const AtlasCells'),to=js.indexOf('let propsAtlas');
writeFileSync(join(temp,'a.html'),`<body><script>${colours}${js.slice(from,to)}document.body.textContent=paintPropsAtlas().toDataURL('image/png')</script>`);
const chrome=process.env.CHROME||'C:/Program Files/Google/Chrome/Application/chrome.exe';
const dom=execFileSync(chrome,['--headless=new',`--user-data-dir=${join(temp,'c')}`,'--dump-dom',pathToFileURL(join(temp,'a.html')).href],{encoding:'utf8',timeout:60000,stdio:['ignore','pipe','ignore']});
writeFileSync(join(root,'Assets/_Project/Art/Textures/PropsAtlas.png'),Buffer.from(dom.match(/base64,([\w+/=]+)/)[1],'base64'));
rmSync(temp,{recursive:true,force:true,maxRetries:5});
